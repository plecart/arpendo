using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'icône Paramètres de l'Accueil et la feuille qu'elle ouvre (spec UX §5 et §8), rendues.</summary>
    public class ParametresTests : TestsDeRendu
    {
        static readonly float[] Echelles = { 1f, 2f };

        EcranDAccueil _accueil;
        PiloteDesParametres _pilote;

        [SetUp]
        public void Poser()
        {
            _accueil = new EcranDAccueil(Textes.Fr) { Fin = "fin demain, 18 h 42" };
            _accueil.Afficher(DureeDePartie.Preselection);
            Calques[Calque.Ecran].Add(_accueil);
            _pilote = new PiloteDesParametres(Calques, Textes.Fr, new Configuration(), new RelaisAvecAdresse(new FauxRelais()), _ => { }, () => { }, (_, _) => false, _ => { });
            _accueil.ParametresDemandes += () => _pilote.Ouvrir("Théo");
        }

        VisualElement IconeDeLAccueil => _accueil.Q(className: "accueil__parametres");

        FeuilleModale Feuille => Calques.Q<FeuilleModale>();

        List<Bouton> Lignes => Feuille.Query<Bouton>().ToList();

        // À toute échelle : le nom grandit, et l'icône garde sa place.
        [UnityTest]
        public IEnumerator L_icone_est_en_haut_a_droite_sur_48_dp_a_cote_du_nom([ValueSource(nameof(Tailles))] Vector2Int taille, [ValueSource(nameof(Echelles))] float echelle)
        {
            yield return Montrer(taille, echelle);
            var cadre = IconeDeLAccueil.worldBound;
            Assert.That((cadre.width, cadre.height, cadre.xMax, cadre.y), Is.EqualTo((48f, 48f, taille.x - 16f, BarreDEtat + 4f)));
            foreach (var texte in _accueil.Query(className: "tete--marque").Last().Query<Texte>().ToList())
                Assert.That(texte.worldBound.Overlaps(cadre), Is.False, texte.text);
            Assert.That(Calques.panel.Pick(cadre.center), Is.SameAs(IconeDeLAccueil));
        }

        [UnityTest]
        public IEnumerator Un_double_appui_sur_l_icone_laisse_la_feuille_ouverte()
        {
            yield return Montrer(Tailles[2]);
            var place = IconeDeLAccueil.worldBound.center;
            Doigt.Toucher(Calques.panel, place);
            yield return MiseEnPage();
            Doigt.Toucher(Calques.panel, place);
            yield return FinDeTransition();
            Assert.That(Feuille?.ClassListContains("ouvert"), Is.True);

            yield return SurditePassee();
            Doigt.Toucher(Calques.panel, place);
            yield return FinDeTransition();
            Assert.That(Feuille, Is.Null, "un appui sur le voile");
        }

        // « Annuler » peut paraître sous le doigt.
        [UnityTest]
        public IEnumerator Un_double_appui_sur_la_suppression_laisse_sa_confirmation_ouverte()
        {
            _pilote.Ouvrir("Théo");
            yield return Montrer(Tailles[0]);
            yield return SurditePassee();
            var suppression = Lignes.Last();
            Feuille.Q<ScrollView>().ScrollTo(suppression);
            yield return MiseEnPage();
            Doigt.Toucher(Calques.panel, suppression.worldBound.center);
            yield return MiseEnPage();
            var annuler = Calques.Q<Modale>().Query<Bouton>().Last();
            Doigt.Toucher(Calques.panel, annuler.worldBound.center);
            Assert.That(Calques.Q<Modale>().ClassListContains("ouvert"), Is.True);

            yield return SurditePassee();
            Doigt.Toucher(Calques.panel, annuler.worldBound.center);
            yield return FinDeTransition();
            Assert.That(Calques.Q<Modale>(), Is.Null);
        }

        // 56 ou 62 dp, d'un bord à l'autre, et toutes s'atteignent en défilant.
        [UnityTest]
        public IEnumerator Chaque_ligne_se_touche_en_entier([ValueSource(nameof(Tailles))] Vector2Int taille, [Values] bool sombre)
        {
            Reglages.ModeSombre = sombre;
            _pilote.Ouvrir("Théo");
            yield return Montrer(taille);
            yield return FinDeTransition();
            yield return SurditePassee();
            foreach (var ligne in Lignes)
            {
                ligne.GetFirstAncestorOfType<ScrollView>().ScrollTo(ligne);
                yield return MiseEnPage();
                var cadre = ligne.worldBound;
                Assert.That((cadre.x, cadre.width, cadre.height), Is.EqualTo((0f, (float)taille.x, taille.x < 410 ? 56f : 62f)), ligne.Libelle);
                foreach (var x in new[] { 1f, taille.x - 1f })
                    Assert.That(Calques.panel.Pick(new Vector2(x, cadre.center.y)), Is.SameAs(ligne), ligne.Libelle);
                VerifierVisible(ligne);
            }
        }

        [UnityTest]
        public IEnumerator La_suppression_est_a_48_dp_de_la_deconnexion_en_danger()
        {
            _pilote.Ouvrir("Théo");
            yield return Montrer(Tailles[2]);
            yield return FinDeTransition();
            var (deconnexion, suppression) = (Lignes[^2], Lignes[^1]);
            Assert.That(suppression.worldBound.yMin - deconnexion.worldBound.yMax, Is.EqualTo(48f).Within(Pixel));
            Assert.That((Couleur(deconnexion.Q<Texte>()), Couleur(suppression.Q<Texte>())), Is.EqualTo(("1A1D18", "B3261E")));
        }

        // Le message paraît sous sa ligne, et ce qui défile l'amène en vue.
        [UnityTest]
        public IEnumerator Un_message_paru_se_voit_en_entier([ValueSource(nameof(Tailles))] Vector2Int taille, [ValueSource(nameof(Echelles))] float echelle)
        {
            _pilote.Ouvrir("Théo");
            yield return Montrer(taille, echelle);
            yield return FinDeTransition();
            var signaler = Lignes.Single(ligne => ligne.Libelle == Textes.Fr["parametresSignaler"]);
            signaler.Appuyer();
            yield return FinDeTransition();
            var message = Feuille.Query<LigneDeMessage>().First();
            Assert.That(message.worldBound.yMin, Is.GreaterThanOrEqualTo(signaler.worldBound.yMax - Pixel));
            VerifierVisible(message);
        }
    }
}
