using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le signe vu de près, mis en page aux trois tailles d'écran du projet (spec UX §4, « La place du signe »).</summary>
    public class SigneDePresTests : TestsDeRendu
    {
        // Mesures arrondies au pixel de chaque côté.
        const float Pixel = 1f;

        // Une barre d'état ordinaire d'Android.
        const float Barre = 24f;

        static readonly Vector2Int[] Tailles = { new Vector2Int(360, 800), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

        SigneDePres _signe;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_signe = new SigneDePres(Textes.Fr));

        [UnityTest]
        public IEnumerator A_100_pour_cent_il_est_aux_reperes_de_la_spec_et_la_trame_dans_son_carre([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille, 1f, Barre);
            // Un point du tracé de signe-arpendo.svg, dans l'écran.
            Vector2 Place(float x, float y) => Carre.position + new Vector2(x - 24.3f, y - 22.3f) / 62f * Carre.width;
            Assert.That(Carre.width, Is.EqualTo(62f * 0.022f * taille.y).Within(Pixel));
            Assert.That(Vector2.Distance(Place(54f, 51f), new Vector2(0.42f * taille.x, -0.12f * taille.y)), Is.LessThan(Pixel), "le centre de l'hexagone");
            Assert.That(Place(54f, 66f).y, Is.EqualTo(0.21f * taille.y).Within(Pixel), "sa pointe basse");
            // La spec arrondit au centième de la hauteur.
            Assert.That(Place(54f, 51f + 19f + 1.5f).y, Is.EqualTo(0.33f * taille.y).Within(0.005f * taille.y), "le bas de l'anneau");
            Assert.That(Place(56.04f, 81.86f + 1.5f).y, Is.EqualTo(0.59f * taille.y).Within(0.005f * taille.y), "le bas de l'œuf");
            Assert.That(_signe.Q<Forme>().worldBound, Is.EqualTo(Carre));
        }

        // L'hexagone se relit ici sur le carré posé, et non sur le calcul qui l'a posé.
        [UnityTest]
        public IEnumerator Il_descend_de_ce_qu_il_faut_pour_porter_les_trois_tetes_et_pas_plus(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.15f, 1.3f, 1.6f, 2f)] float echelle, [Values(Barre, 48f)] float barre)
        {
            yield return Montrer(taille, echelle, barre);
            var textes = _signe.Query<Texte>().ToList();
            Assert.That(textes.Select(texte => texte.text), Is.EquivalentTo(new[] { "Arpendo", "prends du terrain", "Choisis ton pseudo", "Choisis ta couleur" }));
            Assert.That(textes[0].resolvedStyle.fontSize, Is.EqualTo((taille.x < 410 ? 27f : 32f) * echelle), "le nom, hors de l'échelle des jetons");
            var vides = textes.SelectMany(texte => Vides(texte, droite: false).Concat(Vides(texte, droite: true))).ToArray();
            Assert.That(vides, Is.All.GreaterThanOrEqualTo(8f - Pixel), "chaque coin bas de chaque ligne, à 8 dp du bord");

            var descente = Pointe.y - 0.21f * taille.y;
            Assert.That(descente, Is.GreaterThan(-Pixel));
            if (descente > Pixel)
                Assert.That(vides.Min(), Is.EqualTo(8f).Within(Pixel), "rien de plus que ce qui manque");
            if (echelle == 1f && barre == Barre)
                Assert.That(descente, Is.EqualTo(0f).Within(Pixel));
            if (echelle == 2f)
                Assert.That(descente, Is.GreaterThan(30f), "deux lignes ne tiennent pas sans descendre");
        }

        // Une ligne plus large que le double de sa distance à la pointe sort par la droite : aucune des trois têtes ne le
        // fait aujourd'hui.
        [UnityTest]
        public IEnumerator Le_coin_droit_d_une_ligne_compte_comme_le_gauche()
        {
            const string Large = "Choisis un nouveau pseudo !";
            Calques[Calque.Ecran].Clear();
            Calques[Calque.Ecran].Add(_signe = new SigneDePres(new Dictionary<string, string>(Textes.Fr) { ["pseudoTitre"] = Large }));
            yield return Montrer(Tailles[0], 1f, 48f);
            var titre = _signe.Query<Texte>().Where(texte => texte.text == Large).First();
            Assert.That(titre.Lignes().Count(), Is.EqualTo(1));
            Assert.That(Vides(titre, droite: true), Is.All.EqualTo(8f).Within(Pixel));
            Assert.That(Vides(titre, droite: false), Is.All.GreaterThan(8f + Pixel));
        }

        [UnityTest]
        public IEnumerator Ce_qui_est_dessous_descend_du_meme_ecart([Values(1f, 2f)] float echelle)
        {
            var dessous = new VisualElement();
            Calques[Calque.Ecran].Add(dessous);
            _signe.PoserDessous(dessous, 0.5f);
            yield return Montrer(Tailles[0], echelle, Barre);
            var descente = Carre.y - Signe.Carre(new Vector2(0.42f * 360f, -0.12f * 800f), 62f * 0.022f * 800f).y;
            Assert.That(dessous.worldBound.y, Is.EqualTo(400f + descente).Within(Pixel));
        }

        [UnityTest]
        public IEnumerator Il_ne_prend_ni_toucher_ni_lecture()
        {
            yield return Montrer(Tailles[0], 1f, Barre);
            Assert.That(_signe.Query().Where(element => element.pickingMode == PickingMode.Position && !(element is ZoneSure)).ToList(), Is.Empty);
            Assert.That(Calques.panel.Pick(new Vector2(180f, 60f)), Is.Null);
            Assert.That(_signe.Query<Texte>().ToList().Select(texte => texte.resolvedStyle.visibility), Is.All.EqualTo(Visibility.Hidden));
        }

        // Texte.Lignes, dont dépend la descente : le nombre de lignes et la largeur que la mise en page donne.
        [UnityTest]
        public IEnumerator Les_lignes_mesurees_sont_celles_de_la_mise_en_page([Values(1f, 1.3f, 1.6f, 2f)] float echelle)
        {
            var texte = new Texte(Texte.Corps, Textes.Fr["miseAJourCorps"]);
            Calques[Calque.Ecran].Add(texte);
            yield return Montrer(Tailles[0], echelle, Barre);
            var lignes = texte.Lignes().ToArray();
            var pas = 24f / 17f * texte.resolvedStyle.fontSize;
            Assert.That(lignes.Length * pas, Is.EqualTo(texte.layout.height).Within(Pixel));
            Assert.That(lignes.Length, Is.GreaterThan(2));
            // La place du curseur devant chaque lettre dit où Unity l'a mise : une ligne finit à l'espace qui la coupe.
            var curseur = (ITextSelection)texte;
            curseur.isSelectable = true;
            var places = Enumerable.Range(0, texte.text.Length + 1).Select(rang =>
            {
                curseur.cursorIndex = rang;
                return curseur.cursorPosition;
            });
            Assert.That(lignes.Select(ligne => ligne.Largeur), Is.EqualTo(places.GroupBy(place => place.y).Select(ligne => ligne.Max(place => place.x))).Within(2f * Pixel));
            // Le bas des lettres est sous la ligne d'écriture si l'une a un jambage, dans la hauteur de la ligne.
            Assert.That(lignes.Select((ligne, rang) => ligne.Bas - rang * pas), Is.All.InRange(0.7f * pas, pas));
        }

        // La pointe basse de l'hexagone, dans l'écran.
        Vector2 Pointe => Carre.position + new Vector2(54f - 24.3f, 66f - 22.3f) * Carre.width / 62f;

        // Ce que chaque ligne laisse sous son coin bas, à gauche ou à droite, jusqu'au bord de l'hexagone.
        IEnumerable<float> Vides(Texte texte, bool droite)
        {
            var pointe = Pointe;
            return texte.Lignes().Select(ligne => texte.LocalToWorld(new Vector2(droite ? ligne.Largeur : 0f, ligne.Bas)))
                .Select(place => pointe.y - Mathf.Abs(place.x - pointe.x) * 7.5f / 13f - place.y).ToArray();
        }

        Rect Carre => _signe.Q(className: "signe-de-pres__carre").worldBound;

        IEnumerator Montrer(Vector2Int taille, float echelle, float barre)
        {
            Redimensionner(taille);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (echelle, new Rect(0f, 0f, taille.x, taille.y - barre)));
        }
    }
}
