using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'Accueil, mis en page, au repos et clavier ouvert (spec UX §5).</summary>
    public class EcranDAccueilTests : TestsDeRendu
    {
        // Une barre d'état de 36 dp, une barre de gestes de 24 dp.
        static readonly Rect EntreLesBarres = new Rect(0f, 24f, PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur - 60f);

        EcranDAccueil _ecran;

        [SetUp]
        public void Poser()
        {
            _ecran = new EcranDAccueil(Textes.Fr) { Fin = "fin le 14 septembre, 18 h 42" };
            Afficher();
            Calques[Calque.Ecran].Add(_ecran);
        }

        TextField Saisie => _ecran.Champ.Saisie;

        Bouton Rejoindre => _ecran.Query<Bouton>().AtIndex(0);

        Bouton Creer => _ecran.Query<Bouton>().AtIndex(1);

        ScrollView Defilement => _ecran.Q<ScrollView>();

        Rect Marque => _ecran.Q<BlocDeMarque>().worldBound;

        [UnityTest]
        public IEnumerator Au_repos_tout_tient_sans_defiler_dans_l_ordre_de_la_spec_et_creer_en_bas([Values(24f, 48f)] float barre)
        {
            // Les bornes de §2.2, en haut comme en bas.
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, barre, PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur - 2f * barre));
            yield return FinDeTransition();
            Assert.That(Defilement.verticalScroller.highValue, Is.LessThanOrEqualTo(0f));
            var hauts = new[] { Marque, Saisie.worldBound, Rejoindre.worldBound, _ecran.Q(className: "accueil__ou").worldBound, _ecran.Q<CurseurDeDuree>().worldBound, Creer.worldBound };
            Assert.That(hauts.Select(cadre => cadre.y), Is.Ordered);
            Assert.That(Marque.yMin, Is.GreaterThanOrEqualTo(barre + 8f));
            Assert.That(Creer.worldBound, Is.EqualTo(new Rect(16f, 800f - barre - 16f - 58f, 328f, 58f)));
            Assert.That((Rejoindre.worldBound.size, Saisie.worldBound.size), Is.EqualTo((new Vector2(328f, 58f), new Vector2(328f, 56f))));
        }

        // Une frappe n'y touche pas : ni le premier caractère, ni un code complet.
        [UnityTest]
        public IEnumerator La_frappe_ne_deplace_rien()
        {
            yield return MiseEnPage();
            var places = (Saisie.worldBound, Rejoindre.worldBound);
            foreach (var code in new[] { "K", "K7MP2Q" })
            {
                Saisie.value = code;
                Afficher(peutRejoindre: code.Length == 6);
                yield return MiseEnPage();
                Assert.That((Saisie.worldBound, Rejoindre.worldBound), Is.EqualTo(places), code);
            }
        }

        [UnityTest]
        public IEnumerator Clavier_ouvert_le_champ_son_message_et_rejoindre_se_voient_ensemble_et_la_marque_sort(
            [Values(1f, 2f)] float police, [Values("codePartieComplete", "codeHorsLigne")] string message)
        {
            Afficher(Textes.Fr[message], IconeDeMessage.Erreur);
            yield return OuvrirLeClavier(police);
            foreach (var element in new[] { Saisie, _ecran.Q(className: "champ__message"), Rejoindre })
                VerifierVisible(element);
            Assert.That(Marque.yMax, Is.LessThanOrEqualTo(36f + 0.5f));
        }

        // Un écran plus haut laisse plus de place au-dessus du clavier : la marque sort quand même.
        [UnityTest]
        public IEnumerator Un_clavier_bas_ne_laisse_pas_la_marque_a_demi_sortie()
        {
            Saisie.value = "K7M";
            Afficher();
            yield return OuvrirLeClavier(clavier: 180f);
            Assert.That(Marque.yMax, Is.LessThanOrEqualTo(36f + 0.5f));
        }

        // « Créer la partie » reste sous « Rejoindre », là où il était, et s'atteint en défilant. À 150 %, il est
        // sous le clavier.
        [UnityTest]
        public IEnumerator Clavier_ouvert_creer_garde_sa_place_dans_la_colonne_et_le_joueur_y_defile_sans_etre_ramene()
        {
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (1.5f, EntreLesBarres));
            yield return FinDeTransition();
            var ecart = Creer.worldBound.y - Rejoindre.worldBound.y;
            yield return OuvrirLeClavier(police: 1.5f);
            Assert.That(Creer.worldBound.y - Rejoindre.worldBound.y, Is.EqualTo(ecart));
            Assert.That(Creer.worldBound.yMax, Is.GreaterThan(HautDuClavier));

            var depart = _ecran.Q(className: "accueil__ou").worldBound.center;
            Doigt.Glisser(Calques.panel, depart, depart + 30f * Vector2.down, depart + 200f * Vector2.down);
            yield return null;
            Doigt.Lever(Calques.panel, depart + 200f * Vector2.down);
            yield return FinDeTransition();
            Assert.That(AuChamp, Is.True, "le clavier reste ouvert");
            VerifierVisible(Creer);
        }

        // Le focus perdu fermerait le clavier, et le bouton descendrait de sous le doigt.
        [UnityTest]
        public IEnumerator Toucher_une_action_clavier_ouvert_garde_le_focus_au_champ_et_l_appui()
        {
            var appuis = new List<string>();
            _ecran.RejoindreDemande += () => appuis.Add("rejoindre");
            _ecran.CreerDemande += () => appuis.Add("creer");
            Afficher(peutRejoindre: true);
            yield return OuvrirLeClavier();
            foreach (var bouton in new[] { Rejoindre, Creer })
            {
                Defilement.ScrollTo(bouton);
                yield return MiseEnPage();
                Doigt.Poser(Calques.panel, bouton.worldBound.center);
                Assert.That(AuChamp, Is.True);
                Doigt.Lever(Calques.panel, bouton.worldBound.center);
            }
            Assert.That(appuis, Is.EqualTo(new[] { "rejoindre", "creer" }));
        }

        [UnityTest]
        public IEnumerator Le_clavier_ferme_la_colonne_revient_au_repos_sans_saut()
        {
            yield return Regler(systeme => systeme.ZoneSure = EntreLesBarres);
            yield return FinDeTransition();
            var repos = Rejoindre.worldBound;
            yield return OuvrirLeClavier();
            var ouvert = Rejoindre.worldBound.y;
            Assert.That(repos.y - ouvert, Is.GreaterThan(100f));

            Reglages.HauteurDuClavier = 0f;
            var places = new List<float> { ouvert };
            for (var fin = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < fin;)
            {
                yield return null;
                places.Add(Rejoindre.worldBound.y);
            }
            Assert.That(Rejoindre.worldBound, Is.EqualTo(repos));
            Assert.That(places, Is.Ordered);
            Assert.That(places.Count(place => place > ouvert + 1f && place < repos.y - 1f), Is.GreaterThan(2), "des places entre les deux");
        }

        // Le défilement ne suit que le champ : un clavier d'ailleurs, ou une mise en page au repos, n'y touche pas.
        [UnityTest]
        public IEnumerator Sans_le_focus_au_champ_rien_ne_defile()
        {
            Reglages.HauteurDuClavier = PanneauDeRendu.Clavier;
            yield return SuiviDuClavier();
            yield return FinDeTransition();
            Assert.That(Defilement.scrollOffset.y, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Un_echec_de_creer_vient_en_vue()
        {
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (2f, EntreLesBarres));
            yield return FinDeTransition();
            Afficher(messageDeCreer: Textes.Fr["creerHorsLigne"]);
            yield return MiseEnPage();
            yield return MiseEnPage();
            VerifierVisible(_ecran.Q(className: "action__message"));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_l_ecran_de_haut_en_bas()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            Afficher(messageDeCreer: "Échec");
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[]
            {
                "Arpendo", "prends du terrain",
                "Rejoindre une partie", "Rejoindre une partie", "Rejoindre",
                "ou",
                "Créer ta partie", "Durée de la partie", _ecran.Fin, "Créer la partie", "Échec",
            }));

            // Vide, le champ n'affiche rien : son indication le dit (décision 8 de #251). Son message se lit dès qu'il paraît.
            Assert.That(hierarchie.rootNodes.Single(noeud => noeud.role == AccessibilityRole.TextField).hint, Is.EqualTo("Saisis le code à 6 caractères."));
            Afficher("Refus", IconeDeMessage.Erreur);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Does.Contain("Refus"));
        }

        bool AuChamp => Calques.panel.focusController.focusedElement == Saisie;

        static float HautDuClavier => PanneauDeRendu.Hauteur - PanneauDeRendu.Clavier;

        void Afficher(string messageDeRejoindre = "", IconeDeMessage icone = IconeDeMessage.Aucune, bool peutRejoindre = false, string messageDeCreer = "") =>
            _ecran.Afficher(DureeDePartie.Preselection, messageDeRejoindre, icone, peutRejoindre, messageDeCreer: messageDeCreer);

        IEnumerator OuvrirLeClavier(float police = 1f, float clavier = PanneauDeRendu.Clavier)
        {
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure, systeme.HauteurDuClavier) = (police, EntreLesBarres, clavier));
            Saisie.Focus();
            yield return FinDeTransition();
            yield return MiseEnPage();
        }

        // Entre la barre d'état et la barre de gestes, ou le clavier.
        void VerifierVisible(VisualElement element)
        {
            var (cadre, haut, bas) = (element.worldBound, 36f, PanneauDeRendu.Hauteur - Mathf.Max(24f, Reglages.HauteurDuClavier));
            Assert.That(cadre.yMin >= haut - 0.5f && cadre.yMax <= bas + 0.5f, Is.True, $"{element}, {cadre}, sort de {haut} à {bas}");
        }
    }
}
