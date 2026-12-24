using System.Collections;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'écran du choix du pseudo, mis en page (spec UX §4.1).</summary>
    public class EcranDuPseudoTests : TestsDeRendu
    {
        // La part de l'écran du Nothing Phone que couvre son clavier, barre de navigation comprise (PR
        // #208, mesure du 24 décembre 2026).
        const float Clavier = PanneauDeRendu.Hauteur * 788f / 2400f;

        EcranDuPseudo _ecran;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_ecran = new EcranDuPseudo(Textes.Fr));

        VisualElement Saisie => _ecran.Champ.Saisie;

        VisualElement Message => _ecran.Q(className: "champ__message");

        Texte Titre => _ecran.Q<Texte>(className: Texte.Titre);

        Bouton Continuer => _ecran.Q<Bouton>(className: "bouton--action");

        Bouton Reessayer => _ecran.Q<Bouton>(className: "bouton--secondaire");

        [UnityTest]
        public IEnumerator Le_titre_est_a_la_hauteur_de_la_marque_et_continuer_en_bas()
        {
            _ecran.Afficher(Textes.Fr["attenteServeurInjoignable"], IconeDeMessage.Avertissement, peutReessayer: true);
            yield return MiseEnPage();
            var sousTitre = _ecran.Q<Texte>(className: Texte.Corps).worldBound;
            Assert.That(Titre.worldBound.min, Is.EqualTo(new Vector2(16f, 104f)));
            Assert.That(sousTitre.yMin, Is.EqualTo(Titre.worldBound.yMax + 8f));
            Assert.That(Saisie.worldBound, Is.EqualTo(new Rect(16f, sousTitre.yMax + 24f, 328f, 56f)));
            Assert.That(Message.worldBound.yMin, Is.EqualTo(Saisie.worldBound.yMax + 8f));
            Assert.That(Reessayer.worldBound, Is.EqualTo(new Rect(16f, Message.worldBound.yMax + 12f, 328f, 48f)));
            Assert.That(Continuer.worldBound, Is.EqualTo(new Rect(16f, 728f, 328f, 56f)));
        }

        [UnityTest]
        public IEnumerator Le_relief_part_du_titre_et_son_sommet_sort_par_le_haut_quand_la_place_manque([Values(0f, 48f)] float barreDEtat)
        {
            var relief = _ecran.Q(className: "pseudo__relief");
            var (courbes, sommet) = (_ecran.Q(className: "pseudo__courbes"), _ecran.Q(className: "pseudo__sommet"));
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 0f, 360f, 800f - barreDEtat));
            Assert.That(courbes.worldBound, Is.EqualTo(new Rect(216f, barreDEtat, 128f, 128f)));
            Assert.That(sommet.worldBound, Is.EqualTo(new Rect(264f, barreDEtat + 44f, 26f, 30f)));
            foreach (var trace in new[] { courbes, sommet })
                Assert.That(trace.resolvedStyle.backgroundImage.vectorImage, Is.Not.Null);

            yield return OuvrirLeClavier(police: 2f);
            // Le cadre du relief coupe ce qui en sort (overflow, Pseudo.uss) : rien sous la barre d'état.
            Assert.That(relief.worldBound.yMin, Is.EqualTo(barreDEtat));
            Assert.That(sommet.worldBound.yMax, Is.LessThan(relief.worldBound.yMin));
        }

        // L'aide derrière son icône, hors ligne et le texte mal formé, est le message le plus haut.
        [UnityTest]
        public IEnumerator Clavier_ouvert_le_champ_son_message_et_les_actions_se_voient_ensemble([Values(1f, 2f)] float police, [Values] bool injoignable)
        {
            _ecran.Afficher(Textes.Fr[injoignable ? "attenteServeurInjoignable" : "pseudoAide"], IconeDeMessage.Avertissement, peutReessayer: injoignable);
            yield return OuvrirLeClavier(police);
            Assert.That(Continuer.worldBound.yMax, Is.EqualTo(PanneauDeRendu.Hauteur - Clavier - 16f).Within(0.5f));
            foreach (var element in new[] { Saisie, Message }.Concat(injoignable ? new[] { Reessayer } : new VisualElement[0]))
                VerifierVisible(element);
        }

        [UnityTest]
        public IEnumerator Le_joueur_defile_jusqu_au_titre_sans_etre_ramene_au_champ_avant_la_prochaine_mise_en_page()
        {
            yield return OuvrirLeClavier(police: 2f);
            var defilement = _ecran.Q<ScrollView>();
            Assert.That(defilement.scrollOffset.y, Is.GreaterThan(0f));

            defilement.scrollOffset = Vector2.zero;
            yield return MiseEnPage();
            Assert.That(defilement.scrollOffset.y, Is.Zero);
            VerifierVisible(Titre);
        }

        // Le focus perdu fermerait le clavier, et le bouton descendrait de sous le doigt.
        [UnityTest]
        public IEnumerator Toucher_une_action_garde_le_focus_au_champ_et_l_appui()
        {
            var appuis = 0;
            _ecran.ContinuerDemande += () => appuis++;
            _ecran.ReessayerDemande += () => appuis++;
            _ecran.Afficher("message", peutContinuer: true, peutReessayer: true);
            _ecran.Champ.PrendreLeFocus();
            yield return MiseEnPage();
            foreach (var bouton in new[] { Continuer, Reessayer })
            {
                var place = bouton.worldBound.center;
                Envoyer(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = place }));
                Assert.That(AuChamp, Is.True);
                Envoyer(PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = place }));
            }
            Assert.That(appuis, Is.EqualTo(2));

            // Ailleurs, le toucher ferme le clavier.
            Envoyer(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = new Vector2(180f, 600f) }));
            Assert.That(AuChamp, Is.False);
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_l_ecran_de_haut_en_bas_et_reessayer_seulement_affiche()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            _ecran.Champ.Saisie.value = "Alex";
            _ecran.Afficher("Alex est disponible.", peutContinuer: true);
            yield return MiseEnPage();
            var titre = Textes.Fr["pseudoTitre"];
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { titre, Textes.Fr["pseudoSousTitre"], titre, "Alex est disponible.", "4 / 16", "Continuer" }));
            Assert.That(hierarchie.rootNodes[2].value, Is.EqualTo("Alex"));

            _ecran.Afficher("message", peutReessayer: true);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie).Skip(3), Is.EqualTo(new[] { "message", "4 / 16", "Réessayer", "Continuer" }));
        }

        // Un autre compte peut arriver sur l'écran : le pseudo tapé avant lui n'y est plus.
        [UnityTest]
        public IEnumerator Repose_l_ecran_fait_lire_le_champ_remis_a_vide()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            _ecran.Champ.Saisie.value = "Alex";
            yield return MiseEnPage();
            _ecran.RemoveFromHierarchy();
            yield return MiseEnPage();

            Calques[Calque.Ecran].Add(_ecran);
            _ecran.Champ.Valeur = "";
            yield return MiseEnPage();
            Assert.That(hierarchie.rootNodes[2].value, Is.Empty);
        }

        bool AuChamp => Calques.panel.focusController.focusedElement == Saisie;

        IEnumerator OuvrirLeClavier(float police)
        {
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.HauteurDuClavier) = (police, Clavier));
            yield return SuiviDuClavier();
        }

        void Envoyer(EventBase evenement)
        {
            using (evenement)
                Calques.panel.visualTree.SendEvent(evenement);
        }

        void VerifierVisible(VisualElement element)
        {
            var (cadre, fenetre) = (element.worldBound, _ecran.Q<ScrollView>().contentViewport.worldBound);
            Assert.That(cadre.yMin >= fenetre.yMin - 0.5f && cadre.yMax <= fenetre.yMax + 0.5f, Is.True, $"{element}, {cadre}, sort de {fenetre}");
        }
    }
}
