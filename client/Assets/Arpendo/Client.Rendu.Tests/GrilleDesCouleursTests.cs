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
    /// <summary>Les dix couleurs et leurs états, sur leur page (spec UX §5.3, §13.2).</summary>
    public class GrilleDesCouleursTests : TestsDeRendu
    {
        static readonly int[] Aucune = Array.Empty<int>();

        readonly List<int> _touchees = new List<int>();
        GrilleDesCouleurs _grille;

        [SetUp]
        public void Poser()
        {
            _touchees.Clear();
            Calques[Calque.Ecran].Add(new EcranDeLaCouleur(Textes.Fr));
            _grille = Calques.Q<GrilleDesCouleurs>();
            _grille.CouleurTouchee += _touchees.Add;
        }

        // Les cotes de la spec, au plus étroit, à la taille du mainteneur et au-delà ; deux hexagones voisins sont écartés le
        // long de la ligne de leurs centres.
        [TestCase(320f, 48f, 8f)]
        [TestCase(360f, 48f, 8f)]
        [TestCase(411f, 0.129f * 411f, 9.7f)]
        [TestCase(461f, 0.129f * 461f, 11.367f)]
        [TestCase(480f, 0.129f * 480f, 12f)]
        [TestCase(600f, 62f, 12f)]
        public void Les_hexagones_ont_la_largeur_et_l_ecart_de_la_spec_sur_les_trois_axes(float ecran, float largeur, float ecart)
        {
            var places = GrilleDesCouleurs.Places(ecran);
            Assert.That(places.Select(place => place.width), Is.All.EqualTo(largeur).Within(0.001f));
            var ecarts = places.SelectMany((place, rang) => places.Skip(rang + 1).Select(autre => Vector2.Distance(place.center, autre.center) - largeur)).ToArray();
            // Quatre voisins par rangée, neuf d'une rangée à l'autre.
            Assert.That(ecarts.OrderBy(vide => vide).Take(17), Is.All.EqualTo(ecart).Within(0.001f));
            Assert.That(ecarts.OrderBy(vide => vide).Skip(17), Is.All.GreaterThan(ecart + 1f));
            if (ecran == 360f)
                Assert.That(places.Max(place => place.xMax), Is.EqualTo(300f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator Les_dix_couleurs_sont_en_quinconce_au_milieu_et_disent_celle_qu_on_touche_sauf_prise([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            Redimensionner(taille);
            yield return Regler(_ => { });
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "");
            yield return SurditePassee();
            var cadres = Pastilles.Select(pastille => pastille.worldBound).ToArray();
            var places = GrilleDesCouleurs.Places(taille.x);
            var coin = new Vector2((taille.x - places[^1].xMax) / 2f, cadres[0].y);
            for (var rang = 0; rang < 10; rang++)
                Assert.That(Vector2.Distance(cadres[rang].min, coin + places[rang].min), Is.LessThan(2f * Pixel), $"couleur {rang + 1}");
            Assert.That(cadres.Min(cadre => Mathf.Min(cadre.width, cadre.height)), Is.GreaterThanOrEqualTo(48f));

            foreach (var cadre in cadres)
                Doigt.Toucher(Calques.panel, cadre.center);
            Assert.That(_touchees, Is.EqualTo(new[] { 1, 2, 4, 5, 6, 7, 8, 9, 10 }));
        }

        // La cible est l'hexagone (spec UX §1.4) : aux coins de son rectangle, il n'y a rien, ou une voisine.
        [UnityTest]
        public IEnumerator Le_coin_du_rectangle_d_une_couleur_n_est_pas_a_elle()
        {
            yield return MiseEnPage();
            foreach (var pastille in Pastilles)
            {
                var cadre = pastille.worldBound;
                foreach (var coin in new[] { new Vector2(2f, 2f), new Vector2(cadre.width - 2f, 2f), new Vector2(2f, cadre.height - 2f), cadre.size - 2f * Vector2.one })
                    Assert.That(Calques.panel.Pick(cadre.min + coin), Is.Not.SameAs(pastille));
                foreach (var bord in new[] { new Vector2(cadre.width / 2f, 2f), new Vector2(2f, cadre.height / 2f), new Vector2(cadre.width / 2f, cadre.height - 2f) })
                    Assert.That(Calques.panel.Pick(cadre.min + bord), Is.SameAs(pastille));
            }
        }

        [UnityTest]
        public IEnumerator Une_couleur_prise_se_raye_en_motion_fast_et_la_choisie_a_sa_coche_et_son_contour()
        {
            yield return MiseEnPage();
            _grille.Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "");
            yield return null;
            Assert.That(Opacite(3, "rayee"), Is.InRange(0f, 1f).And.Not.EqualTo(1f), "en motion-fast");
            yield return FinDeTransition();

            Assert.That(Etat(3), Is.EqualTo((0f, 1f, Visibility.Hidden, Visibility.Hidden, false)));
            Assert.That(Etat(7), Is.EqualTo((1f, 0f, Visibility.Visible, Visibility.Visible, true)));
            Assert.That(Etat(1), Is.EqualTo((1f, 0f, Visibility.Hidden, Visibility.Hidden, true)));
        }

        // 3:1, le contraste d'un dessin (WCAG 2, 1.4.11).
        [UnityTest]
        public IEnumerator La_coche_se_lit_sur_chacune_des_dix_couleurs([Values] bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            for (var colorId = 1; colorId <= 10; colorId++)
            {
                var coche = Pastille(colorId).Q<Icone>();
                // Les quatre plus claires (§1.5).
                Assert.That(Couleur(coche), Is.EqualTo(new[] { 1, 4, 6, 8 }.Contains(colorId) ? "1A1D18" : "FDFBF6"), $"couleur {colorId}");
                Assert.That(ColorUtility.TryParseHtmlString(PaletteDesJoueurs.Hexadecimale(colorId), out var fond), Is.True);
                Assert.That(Contraste(fond, coche.resolvedStyle.color), Is.GreaterThan(3f), $"couleur {colorId}");
            }
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_chaque_couleur_et_son_etat()
        {
            var hierarchie = new AccessibilityHierarchy();
            Calques.Q<EcranDeLaCouleur>().AjouterA(hierarchie);
            Calques.Q<EcranDeLaCouleur>().Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, "Message");
            yield return MiseEnPage();
            var noeuds = hierarchie.rootNodes.Where(noeud => noeud.isActive).ToArray();
            Assert.That(noeuds.Select(noeud => noeud.label), Is.EqualTo(new[]
            {
                "Choisis ta couleur", "rouge clair", "brique", "ocre, prise", "vert pomme", "émeraude", "cyan", "bleu", "lilas", "prune", "magenta", "Message", "Suivant",
            }));
            Assert.That((noeuds[2].state, noeuds[3].state, noeuds[7].state), Is.EqualTo((AccessibilityState.None, AccessibilityState.Disabled, AccessibilityState.Selected)));
        }

        [UnityTest]
        public IEnumerator Une_lecture_laisse_les_couleurs_600_ms_puis_montre_l_indicateur()
        {
            yield return MiseEnPage();
            var place = _grille.worldBound;
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            yield return new WaitForSecondsRealtime(0.3f);
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            Assert.That(Montre, Is.EqualTo("couleurs__grille"));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(Montre, Is.EqualTo("indicateur"));
            Assert.That(_grille.worldBound, Is.EqualTo(place));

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
        public IEnumerator Un_echec_prend_la_place_des_couleurs_et_reessayer_montre_aussitot_l_indicateur()
        {
            yield return MiseEnPage();
            var (place, essais) = (_grille.worldBound, 0);
            _grille.ReessayerDemande += () => essais++;
            _grille.Afficher(EtatDeLaGrille.Erreur, Aucune, null, Textes.Fr["couleursErreur"]);
            yield return SurditePassee();
            Assert.That((Montre, _grille.worldBound.center), Is.EqualTo(("couleurs__echec", place.center)), "sur deux lignes, il déborde un peu des deux côtés");
            var (message, bouton) = (_grille.Q<LigneDeMessage>(), _grille.Q<Bouton>());
            Assert.That((message.Message, message.Q<Icone>().text), Is.EqualTo((Textes.Fr["couleursErreur"], Icone.Avertissement)));
            Assert.That((bouton.worldBound.x, bouton.worldBound.width, bouton.worldBound.y - message.worldBound.yMax), Is.EqualTo((20f, 320f, 12f)));

            Doigt.Toucher(Calques.panel, bouton.worldBound.center);
            Assert.That(essais, Is.EqualTo(1));
            _grille.Afficher(EtatDeLaGrille.Lecture, Aucune, null, "");
            yield return MiseEnPage();
            Assert.That(Montre, Is.EqualTo("indicateur"));
        }

        VisualElement[] Pastilles => _grille.Query(className: "pastille").ToList().ToArray();

        VisualElement Pastille(int colorId) => Pastilles[colorId - 1];

        float Opacite(int colorId, string dessin) => Pastille(colorId).Q(className: "pastille__" + dessin).resolvedStyle.opacity;

        (float Pleine, float Rayee, Visibility Contour, Visibility Coche, bool Tappable) Etat(int colorId) =>
            (Opacite(colorId, "pleine"), Opacite(colorId, "rayee"), Pastille(colorId).Q(className: "pastille__contour").resolvedStyle.visibility,
                Pastille(colorId).Q<Icone>().resolvedStyle.visibility, Pastille(colorId).enabledSelf);

        // Ce qu'elle porte d'affiché, un seul à la fois.
        string Montre => _grille.Children().Single(enfant => enfant.resolvedStyle.display == DisplayStyle.Flex).GetClasses().First();

        static float Contraste(Color une, Color autre)
        {
            var (haute, basse) = (Mathf.Max(Luminance(une), Luminance(autre)), Mathf.Min(Luminance(une), Luminance(autre)));
            return (haute + 0.05f) / (basse + 0.05f);
        }

        static float Luminance(Color couleur) => 0.2126f * couleur.linear.r + 0.7152f * couleur.linear.g + 0.0722f * couleur.linear.b;
    }
}
