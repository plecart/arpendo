using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les barres du système, visibles sur chaque page et masquées sur l'écran Jeu, la teinte de leur heure et de
    /// leurs boutons, et la place qu'elles prennent aux pages (spec UX §2.3, §6, §7.1).</summary>
    public class BarresDuSystemeTests : TestsDeRendu
    {
        const string LEcranJeu = "écran Jeu", LeveLaTete = "« Lève la tête »";

        static readonly Dictionary<string, Func<Page>> Pages = new Dictionary<string, Func<Page>>
        {
            ["attente"] = () => new EcranDAttente(Textes.Fr),
            ["connexion"] = () => new EcranDeConnexion(Textes.Fr, "", ""),
            ["pseudo"] = () => new EcranDuPseudo(Textes.Fr),
            ["accueil"] = () => new EcranDAccueil(Textes.Fr),
            ["couleur"] = () => new EcranDeLaCouleur(Textes.Fr),
            [LeveLaTete] = () => new EcranLeveLaTete(Textes.Fr, ""),
            ["mise à jour"] = () => new EcranDeMiseAJour(Textes.Fr),
        };

        // Leur bas est surface (EcranDuSigne) ; les autres sont vertes jusqu'en bas.
        static readonly string[] AuBasPale = { "pseudo", "accueil", "couleur" };

        static IEnumerable<string> NomsDesPages => Pages.Keys;

        static IEnumerable<string> NomsDesEcrans => Pages.Keys.Append(LEcranJeu);

        (bool Visibles, bool HeureFoncee, bool BoutonsFonces) Barres => Reglages.Barres.LastOrDefault();

        [Test]
        public void Chaque_page_les_montre_et_l_ecran_Jeu_les_masque([ValueSource(nameof(NomsDesEcrans))] string ecran, [Values] bool sombre)
        {
            Reglages.ModeSombre = sombre;
            Reglages.Appliquer();
            Poser(ecran);
            // De jour, le ciel de « Lève la tête » est pâle ; ailleurs, le haut de la page est vert dans les deux modes.
            (bool, bool, bool) Attendues(bool deNuit) => (ecran != LEcranJeu, ecran == LeveLaTete && !deNuit, AuBasPale.Contains(ecran) && !deNuit);
            Assert.That(Barres, Is.EqualTo(Attendues(sombre)));

            // Unity masque les barres quand la fenêtre reprend le focus.
            Reglages.PoserLesBarres(visibles: false, heureFoncee: false, boutonsFonces: false);
            RendreLeFocusALApplication();
            Assert.That(Barres, Is.EqualTo(Attendues(sombre)), "au retour au premier plan");

            Reglages.ModeSombre = !sombre;
            Reglages.Appliquer();
            Assert.That(Barres, Is.EqualTo(Attendues(!sombre)), "au changement de mode");
        }

        [Test]
        public void D_une_page_a_l_autre_elles_ne_se_masquent_pas_un_instant()
        {
            Poser("attente");
            Reglages.Barres.Clear();
            foreach (var page in NomsDesPages)
                Poser(page);
            Assert.That(Reglages.Barres.Count, Is.GreaterThanOrEqualTo(Pages.Count));
            Assert.That(Reglages.Barres.Select(barres => barres.Visibles), Is.All.True);
        }

        [Test]
        public void La_mise_a_jour_les_montre_par_dessus_l_ecran_Jeu()
        {
            Poser(LEcranJeu);
            Calques[Calque.Bloquant].Add(new EcranDeMiseAJour(Textes.Fr));
            Calques.Offrir(Calque.Bloquant, new AccessibilityHierarchy());
            Assert.That(Barres, Is.EqualTo((true, false, false)));
        }

        // La zone sûre change avec elles, et rien d'autre ne le dit à qui la suit.
        [Test]
        public void Quand_elles_paraissent_ou_se_masquent_toute_l_interface_relit_le_systeme()
        {
            var lues = new List<bool>();
            Systeme.Suivre(Calques, () => lues.Add(Barres.Visibles));
            Poser("attente");
            Assert.That(lues.Last(), Is.True);
            Poser(LEcranJeu);
            Assert.That(lues.Last(), Is.False);
        }

        // Une barre d'état de 24 à 48 dp ; en bas, celle des gestes, de 24 dp, ou celle des trois boutons, de 48.
        [UnityTest]
        public IEnumerator Le_fond_passe_sous_elles_et_ce_qui_se_lit_ou_se_touche_reste_entre_elles(
            [ValueSource(nameof(NomsDesPages))] string page, [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(24f, 48f)] float haut, [Values(24f, 48f)] float bas)
        {
            // L'Accueil anime sa marge du bas.
            Reglages.EchelleDesAnimations = 0f;
            Poser(page);
            yield return Montrer(taille);
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, bas, taille.x, taille.y - haut - bas));
            yield return MiseEnPage();
            var vue = Calques[Calque.Ecran].Children().Single();
            Assert.That(vue.worldBound, Is.EqualTo(new Rect(0f, 0f, taille.x, taille.y)));
            foreach (var element in vue.Query().Where(element => (element is Texte || element is Bouton) && element.resolvedStyle.visibility == Visibility.Visible && element.worldBound.height > 0f).ToList())
            {
                Assert.That(element.worldBound.yMin, Is.GreaterThanOrEqualTo(haut - Pixel), $"{element}, en haut");
                Assert.That(element.worldBound.yMax, Is.LessThanOrEqualTo(taille.y - bas + Pixel), $"{element}, en bas");
            }
        }

        // La plus haute barre d'état fait descendre le signe et le champ ; le clavier couvre la barre du bas.
        [UnityTest]
        public IEnumerator Le_clavier_laisse_voir_la_saisie_et_son_action_sous_la_plus_haute_barre_d_etat([Values("pseudo", "accueil")] string page, [ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            Reglages.EchelleDesAnimations = 0f;
            Poser(page);
            yield return Montrer(taille);
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, taille.x, taille.y - 48f - 24f));
            var saisie = Calques.Q<TextField>();
            saisie.Focus();
            Reglages.HauteurDuClavier = Clavier(taille);
            yield return SuiviDuClavier();
            yield return MiseEnPage();
            VerifierVisible(saisie);
            VerifierVisible(Calques.Q<Bouton>(className: page == "pseudo" ? "bouton--action" : "champ__fleche"));
        }

        void Poser(string ecran)
        {
            Calques[Calque.Ecran].Clear();
            if (ecran == LEcranJeu)
            {
                var cadre = new CadreDuBas();
                Calques[Calque.Cadre].Add(cadre);
                new HabillageDeLaCarte(Calques, Textes.Fr, cadre).Ouvrir(CameraDEssai.Creer(), logo: null);
                return;
            }
            Calques[Calque.Ecran].Add(Pages[ecran]());
            Calques.Offrir(Calque.Ecran, new AccessibilityHierarchy());
        }
    }
}
