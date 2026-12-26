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

        static IEnumerable<string> Graisses => Polices.Where(police => police.StartsWith("Roboto-"));

        static FontAsset Charger(string police) => AssetDatabase.LoadAssetAtPath<FontAsset>(PolicesDInterface.Dossier + police + ".asset");

        [Test]
        public void Roboto_a_ses_quatre_graisses()
        {
            Assert.That(Graisses, Is.EquivalentTo(new[] { "Roboto-Regular", "Roboto-Medium", "Roboto-SemiBold", "Roboto-Bold" }));
        }

        // Dynamique, il se remplirait dans l'asset du projet, qu'un Play Mode salirait.
        [TestCaseSource(nameof(Polices))]
        public void Est_statique_son_atlas_dessine(string police)
        {
            var asset = Charger(police);
            Assert.That(asset.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(asset.glyphTable, Is.Not.Empty);
            Assert.That(AssetDatabase.IsSubAsset(asset.atlasTexture), Is.True);
        }

        [TestCaseSource(nameof(Graisses))]
        public void Couvre_le_francais_et_tous_les_textes_du_jeu(string graisse)
        {
            var caracteres = Francais + string.Concat(Textes.Fr.Values);
            Assert.That(caracteres.Distinct().Where(caractere => !Charger(graisse).HasCharacter(caractere)), Is.Empty);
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

        [TestCaseSource(nameof(Polices))]
        public void Porte_l_interligne_de_la_spec(string police)
        {
            var metriques = Charger(police).faceInfo;
            var attendu = PolicesDInterface.Polices.Single(ligne => ligne.Police == police).Interligne * metriques.pointSize;
            Assert.That(metriques.lineHeight, Is.EqualTo(attendu).Within(0.2).Percent);
            Assert.That(metriques.ascentLine - metriques.descentLine, Is.EqualTo(attendu).Within(0.2).Percent);
        }
    }
}
