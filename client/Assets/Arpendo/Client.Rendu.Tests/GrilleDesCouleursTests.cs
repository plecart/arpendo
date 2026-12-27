using System;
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
    /// <summary>La grille des couleurs et ses états, dans la feuille (spec UX §5.3, §13.2).</summary>
    public class GrilleDesCouleursTests : TestsDeRendu
    {
        static readonly int[] Aucune = Array.Empty<int>();

        readonly List<int> _touchees = new List<int>();
        FeuilleModale _feuille;
        GrilleDesCouleurs _grille;

        /// <summary>La feuille du choix de la couleur : l'aperçu, la grille et « Entrer dans la partie ».</summary>
        public static (FeuilleModale Feuille, ApercuDeLaCouleur Apercu, GrilleDesCouleurs Grille) Feuille(IReadOnlyDictionary<string, string> textes)
        {
            var (apercu, grille, entrer) = (new ApercuDeLaCouleur(), new GrilleDesCouleurs(textes), Bouton.DAction(textes["couleurAction"]));
            var corps = new VisualElement();
            corps.Add(apercu);
            corps.Add(grille);
            grille.style.marginTop = 16f;
            var contenu = new ContenuDeFeuille(textes["couleurTitre"], corps, entrer, hierarchie =>
            {
                grille.AjouterA(hierarchie);
                entrer.AjouterA(hierarchie);
            });
            return (new FeuilleModale(contenu), apercu, grille);
        }

        [SetUp]
        public void Poser()
        {
            _touchees.Clear();
            (_feuille, _, _grille) = Feuille(Textes.Fr);
            _grille.CouleurTouchee += _touchees.Add;
            _feuille.Ouvrir(Calques);
        }

        [UnityTest]
        public IEnumerator Les_dix_pastilles_font_deux_rangees_de_cinq_et_disent_la_couleur_touchee_sauf_prise()
        {
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "");
            yield return FinDeTransition();
            var cadres = Pastilles.Select(pastille => pastille.worldBound).ToArray();
            for (var rang = 0; rang < 10; rang++)
                Assert.That(cadres[rang], Is.EqualTo(new Rect(24f + rang % 5 * 64f, cadres[0].y + rang / 5 * 64f, 56f, 56f)));

            foreach (var cadre in cadres)
                Doigt.Toucher(Calques.panel, cadre.center);
            Assert.That(_touchees, Is.EqualTo(new[] { 1, 2, 4, 5, 6, 7, 8, 9, 10 }));
        }

        [UnityTest]
        public IEnumerator Une_pastille_prise_s_estompe_barree_et_la_choisie_a_sa_coche_et_son_contour()
        {
            yield return FinDeTransition();
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "");
            yield return null;
            Assert.That(Disque(3).resolvedStyle.opacity, Is.InRange(0.3f, 1f).And.Not.EqualTo(0.3f), "en motion-fast");
            yield return FinDeTransition();

            Assert.That((Disque(3).resolvedStyle.opacity, Barre(3), Coche(3), Contour(3)), Is.EqualTo((0.3f, 1f, Visibility.Hidden, 1f)));
            Assert.That((Disque(7).resolvedStyle.opacity, Barre(7), Coche(7), Contour(7)), Is.EqualTo((1f, 0f, Visibility.Visible, 3f)));
            Assert.That((Disque(1).resolvedStyle.opacity, Barre(1), Coche(1), Contour(1)), Is.EqualTo((1f, 0f, Visibility.Hidden, 1f)));
        }

        // La feuille est pleine sans lui, et sa hauteur est fixe.
        [UnityTest]
        public IEnumerator Le_message_sous_la_grille_vient_en_vue_quand_il_parait()
        {
            yield return FinDeTransition();
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, null, Textes.Fr["couleurVientDEtrePrise"]);
            yield return MiseEnPage();
            yield return MiseEnPage();
            var (message, fenetre) = (_grille.Q<Label>(className: "couleurs__message").worldBound, _feuille.Q<ScrollView>().contentViewport.worldBound);
            Assert.That(message.height, Is.GreaterThan(24f));
            Assert.That(message.yMax, Is.LessThanOrEqualTo(fenetre.yMax + 0.5f));
        }

        // 3:1, le contraste d'un dessin (WCAG 2, 1.4.11).
        [UnityTest]
        public IEnumerator La_coche_se_lit_sur_chacune_des_dix_couleurs([Values] bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            for (var colorId = 1; colorId <= 10; colorId++)
                Assert.That(Contraste(Disque(colorId).resolvedStyle.backgroundColor, Pastille(colorId).Q<Icone>().resolvedStyle.color), Is.GreaterThan(3f), $"couleur {colorId}");
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_chaque_couleur_et_son_etat()
        {
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "Message");
            yield return FinDeTransition();
            var noeuds = AssistiveSupport.activeHierarchy.rootNodes.Where(noeud => noeud.isActive).ToArray();
            Assert.That(noeuds.Select(noeud => noeud.label), Is.EqualTo(new[]
            {
                "Choisis ta couleur", "rouge clair", "brique", "ocre, prise", "vert pomme", "émeraude", "cyan", "bleu", "lilas", "prune", "magenta", "Message", "Entrer dans la partie",
            }));
            Assert.That((noeuds[2].state, noeuds[3].state, noeuds[7].state), Is.EqualTo((AccessibilityState.None, AccessibilityState.Disabled, AccessibilityState.Selected)));
        }

        [UnityTest]
        public IEnumerator Une_lecture_laisse_les_couleurs_600_ms_puis_montre_l_indicateur()
        {
            yield return FinDeTransition();
            var panneau = _feuille.Q(className: "feuille__panneau").worldBound;
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            yield return new WaitForSecondsRealtime(0.3f);
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            Assert.That(Montre, Is.EqualTo("couleurs__grille"));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(Montre, Is.EqualTo("indicateur"));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Choisis ta couleur", "Entrer dans la partie" }));
            Assert.That(_feuille.Q(className: "feuille__panneau").worldBound, Is.EqualTo(panneau));

            _grille.Afficher(EtatDeLaGrille.Prete, Aucune, null, "");
            yield return MiseEnPage();
            Assert.That(Montre, Is.EqualTo("couleurs__grille"));
        }

        [UnityTest]
        public IEnumerator Une_lecture_finie_avant_600_ms_ne_montre_jamais_l_indicateur()
        {
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            yield return null;
            _grille.Afficher(EtatDeLaGrille.Prete, Aucune, null, "");
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.That(Montre, Is.EqualTo("couleurs__grille"));
        }

        [UnityTest]
        public IEnumerator Un_echec_prend_la_place_de_la_grille_et_reessayer_montre_aussitot_l_indicateur()
        {
            yield return FinDeTransition();
            var cadre = _grille.worldBound;
            var essais = 0;
            _grille.ReessayerDemande += () => essais++;
            _grille.Afficher(EtatDeLaGrille.Erreur, Aucune, null, Textes.Fr["couleursErreur"]);
            yield return MiseEnPage();
            Assert.That(Montre, Is.EqualTo("couleurs__echec"));
            Assert.That(_grille.worldBound, Is.EqualTo(cadre));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Choisis ta couleur", Textes.Fr["couleursErreur"], "Réessayer", "Entrer dans la partie" }));

            Doigt.Toucher(Calques.panel, _grille.Q<Bouton>().worldBound.center);
            Assert.That(essais, Is.EqualTo(1));
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            yield return MiseEnPage();
            Assert.That(Montre, Is.EqualTo("indicateur"));
        }

        VisualElement[] Pastilles => _grille.Query(className: "pastille").ToList().ToArray();

        VisualElement Pastille(int colorId) => Pastilles[colorId - 1];

        VisualElement Disque(int colorId) => Pastille(colorId).Q(className: "pastille__disque");

        float Barre(int colorId) => Pastille(colorId).Q(className: "pastille__barre").resolvedStyle.opacity;

        Visibility Coche(int colorId) => Pastille(colorId).Q<Icone>().resolvedStyle.visibility;

        float Contour(int colorId) => Pastille(colorId).Q(className: "pastille__contour").resolvedStyle.borderTopWidth;

        // Le seul enfant affiché du cadre.
        string Montre => _grille.Q(className: "couleurs__cadre").Children().Single(enfant => enfant.resolvedStyle.display == DisplayStyle.Flex).GetClasses().First();

        static float Contraste(Color une, Color autre)
        {
            var (haute, basse) = (Mathf.Max(Luminance(une), Luminance(autre)), Mathf.Min(Luminance(une), Luminance(autre)));
            return (haute + 0.05f) / (basse + 0.05f);
        }

        static float Luminance(Color couleur) => 0.2126f * couleur.linear.r + 0.7152f * couleur.linear.g + 0.0722f * couleur.linear.b;
    }
}
