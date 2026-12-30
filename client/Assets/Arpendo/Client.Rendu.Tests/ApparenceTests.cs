using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le thème appliqué à un panneau : le mode, les durées et l'échelle de police.</summary>
    public class ApparenceTests : TestsDeRendu
    {
        // Le texte d'un champ lit --on-surface par Champs.uss : #1A1D18 en clair, #EDEAE0 en sombre
        // (spec UX §1.5).
        [UnityTest]
        public IEnumerator Le_mode_suit_le_systeme_sans_recreer_la_vue()
        {
            var saisie = new TextField();
            saisie.AddToClassList("champ__saisie");
            Calques[Calque.Ecran].Add(saisie);
            var texte = saisie.Q(className: TextField.inputUssClassName);
            yield return null;
            Assert.That(ColorUtility.ToHtmlStringRGB(texte.resolvedStyle.color), Is.EqualTo("1A1D18"));

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(ColorUtility.ToHtmlStringRGB(texte.resolvedStyle.color), Is.EqualTo("EDEAE0"));
        }

        // La spec UX §1.2 : taille et interligne, sous 410 dp de large, puis à partir de 410.
        static readonly (string Jeton, (float Taille, float Interligne) Petit, (float Taille, float Interligne) Grand)[] Jetons =
        {
            (Texte.Titre, (25f, 29f), (30f, 34f)),
            (Texte.Intertitre, (21f, 25f), (24f, 29f)),
            (Texte.Corps, (17f, 24f), (19f, 27f)),
            (Texte.CorpsGras, (17f, 24f), (19f, 27f)),
            (Texte.Etiquette, (14f, 18f), (16f, 20f)),
            (Texte.Legende, (12f, 16f), (13f, 17f)),
        };

        [UnityTest]
        public IEnumerator Une_ligne_a_la_taille_et_l_interligne_de_son_jeton_et_double_a_200_pour_cent(
            [ValueSource(nameof(Jetons))] (string Jeton, (float Taille, float Interligne) Petit, (float Taille, float Interligne) Grand) cas,
            [Values(409, 410)] int largeur)
        {
            var (taille, interligne) = largeur < 410 ? cas.Petit : cas.Grand;
            var texte = Poser(cas.Jeton, "Réessayer");
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(_ => { });
            Assert.That((texte.resolvedStyle.fontSize, texte.HauteurDeLigne), Is.EqualTo((taille, interligne)));

            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            Assert.That((texte.resolvedStyle.fontSize, texte.HauteurDeLigne), Is.EqualTo((2f * taille, 2f * interligne)));
        }

        [UnityTest]
        public IEnumerator Un_texte_suit_le_palier_et_l_echelle_a_chaud_dans_les_deux_ordres([Values] bool palierDAbord)
        {
            var texte = Poser(Texte.Corps, "Réessayer");
            var (petit, grand) = (new Vector2Int(409, 800), new Vector2Int(410, 800));
            Redimensionner(petit);
            yield return Regler(_ => { });
            Assert.That(texte.resolvedStyle.fontSize, Is.EqualTo(17f));

            if (palierDAbord)
                Redimensionner(grand);
            yield return Regler(systeme => systeme.EchelleDePolice = palierDAbord ? 1f : 1.5f);
            Assert.That(texte.resolvedStyle.fontSize, Is.EqualTo(palierDAbord ? 19f : 25.5f));

            Redimensionner(grand);
            yield return Regler(systeme => systeme.EchelleDePolice = 1.5f);
            Assert.That(texte.resolvedStyle.fontSize, Is.EqualTo(28.5f));

            Redimensionner(petit);
            yield return Regler(systeme => systeme.EchelleDePolice = 1f);
            Assert.That(texte.resolvedStyle.fontSize, Is.EqualTo(17f));
        }

        [UnityTest]
        public IEnumerator Un_texte_qui_change_de_jeton_en_prend_la_taille_a_l_echelle()
        {
            var texte = Poser(Texte.Corps, "Réessayer");
            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            texte.RemoveFromClassList(Texte.Corps);
            texte.AddToClassList(Texte.Legende);
            yield return MiseEnPage();
            Assert.That(texte.resolvedStyle.fontSize, Is.EqualTo(24f));
        }

        // Un « fi » lié serait plus étroit que ses deux lettres (spec UX §1.2, « Lettres liées coupées »).
        [UnityTest]
        public IEnumerator Aucune_lettre_ne_se_lie([Values(Texte.Corps, Texte.CorpsGras)] string jeton, [Values("ff", "fi", "fl", "ffi", "ffl")] string lettres)
        {
            const int Fois = 20;
            var texte = Poser(jeton, "");
            yield return MiseEnPage();
            float Largeur(string contenu) => texte.MeasureTextSize(contenu, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;

            var separees = lettres.Sum(lettre => Largeur(new string(lettre, Fois)));
            Assert.That(Largeur(string.Concat(Enumerable.Repeat(lettres, Fois))), Is.EqualTo(separees).Within(lettres.Length));
        }

        Texte Poser(string jeton, string contenu)
        {
            var texte = new Texte(jeton, contenu);
            Calques[Calque.Ecran].Add(texte);
            return texte;
        }
    }
}
