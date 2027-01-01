using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.Text;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les <see cref="FontAsset"/> de l'interface, tels qu'ils sont commités : ce que
    /// <see cref="PolicesDInterface.Produire"/> écrit.
    /// </summary>
    public class PolicesDInterfaceTests
    {
        // Ce que la spec UX §1.2 nomme de la couverture française : œ, Œ, Æ, les guillemets et les
        // capitales accentuées ; avec l'apostrophe courbe, les points de suspension et l'insécable.
        const string Francais = "œŒæÆ«»“”’…ÀÂÄÇÈÉÊËÎÏÔÙÛÜŸàâäçèéêëîïôùûüÿ\u00A0";

        static IEnumerable<string> Polices => PolicesDInterface.Polices.Select(police => police.Police);

        // L'interligne de chaque FontAsset, ceux des variantes compris.
        static readonly Dictionary<string, float> Interlignes = PolicesDInterface.Polices.Select(police => (Nom: police.Police, police.Interligne))
            .Concat(PolicesDInterface.Variantes.Select(variante => (Nom: Nom(variante), variante.Interligne)))
            .ToDictionary(police => police.Nom, police => police.Interligne);

        static IEnumerable<string> Toutes => Interlignes.Keys;

        // Celles qui composent les textes du jeu.
        static IEnumerable<string> DuTexte => Toutes.Where(police => police.StartsWith("Lato-") || police.StartsWith("Roboto-"));

        static IEnumerable<string> DeLato => Toutes.Where(police => police.StartsWith("Lato-"));

        static string Nom((string Police, string Jeton, float Interligne) variante) => $"{variante.Police}-{variante.Jeton}";

        static FontAsset Charger(string police) => AssetDatabase.LoadAssetAtPath<FontAsset>(PolicesDInterface.Dossier + police + ".asset");

        // Dynamique, il se remplirait dans l'asset du projet, qu'un Play Mode salirait.
        [TestCaseSource(nameof(Toutes))]
        public void Est_statique_son_atlas_dessine(string police)
        {
            var asset = Charger(police);
            Assert.That(asset.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(asset.glyphTable, Is.Not.Empty);
            Assert.That(AssetDatabase.IsSubAsset(asset.atlasTexture), Is.True);
        }

        [Test]
        public void Une_variante_ne_copie_ni_l_atlas_ni_le_materiau_de_sa_police()
        {
            foreach (var variante in PolicesDInterface.Variantes)
            {
                var (asset, principal) = (Charger(Nom(variante)), Charger(variante.Police));
                Assert.That((asset.atlasTexture, asset.material), Is.EqualTo((principal.atlasTexture, principal.material)), asset.name);
                Assert.That(asset.glyphTable.Select(glyphe => glyphe.index), Is.EqualTo(principal.glyphTable.Select(glyphe => glyphe.index)));
                Assert.That(AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)), Is.EqualTo(new[] { asset }), "aucun sous-asset");
            }
        }

        // Le trait d'union conditionnel (U+00AD) n'est pas un dessin : TextCore montre un « - » là où il coupe le mot.
        [TestCaseSource(nameof(DuTexte))]
        public void Couvre_le_francais_et_tous_les_textes_du_jeu(string police)
        {
            var caracteres = Francais + string.Concat(Textes.Fr.Values).Replace("\u00AD", "");
            Assert.That(caracteres.Distinct().Where(caractere => !Charger(police).HasCharacter(caractere)), Is.Empty);
        }

        // UI Toolkit n'applique pas tnum : un score ne danse pas, parce que les chiffres de Lato ont tous la même
        // avance (spec UX §1.2, « Chiffres tabulaires »).
        [TestCaseSource(nameof(DeLato))]
        public void Les_dix_chiffres_ont_la_meme_avance(string police)
        {
            var avances = "0123456789".Select(chiffre => Charger(police).characterLookupTable[chiffre].glyph.metrics.horizontalAdvance);
            Assert.That(avances.Distinct().Count(), Is.EqualTo(1));
        }

        [Test]
        public void La_police_du_code_porte_tout_son_alphabet()
        {
            Assert.That(CodeDePartie.Alphabet.Where(caractere => !Charger("RobotoMono-Medium").HasCharacter(caractere)), Is.Empty);
        }

        [Test]
        public void Phosphor_porte_chaque_icone_de_l_interface()
        {
            Assert.That(Icone.Glyphes.Where(glyphe => !Charger("Phosphor").HasCharacter(glyphe)), Is.Empty);
        }

        [TestCaseSource(nameof(Toutes))]
        public void Porte_l_interligne_de_la_spec(string police)
        {
            var metriques = Charger(police).faceInfo;
            var attendu = Interlignes[police] * metriques.pointSize;
            Assert.That(metriques.lineHeight, Is.EqualTo(attendu).Within(0.2).Percent);
            Assert.That(metriques.ascentLine - metriques.descentLine, Is.EqualTo(attendu).Within(0.2).Percent);
        }
    }
}
