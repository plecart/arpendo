using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les matériaux de <c>ReglagesCarte.asset</c> tels qu'ils sont commités, déjà dans l'état que
    /// l'URP leur donne quand l'éditeur les valide (<c>BaseShaderGUI.SetMaterialKeywords</c>, par
    /// <c>UnlitShader.ValidateMaterial</c>) : un éditeur, fenêtré ou en batch, valide les matériaux
    /// qu'il charge, et réécrit l'asset en se fermant s'ils ont changé.
    /// </summary>
    public class ReglagesCarteTests
    {
        const string CheminDesReglages = "Assets/Carte/Resources/ReglagesCarte.asset";

        // Lus dans le YAML, pas en mémoire : un matériau chargé peut déjà montrer une part de cet
        // état. Mesuré le 13 décembre 2026 : GetColor("_Color") y rendait la couleur de _BaseColor
        // quand le YAML portait encore 0,5.
        [Test]
        public void Chaque_materiau_de_la_carte_est_dans_l_etat_que_l_URP_valide()
        {
            var materiaux = File.ReadAllText(CheminDesReglages)
                .Split(new[] { "--- !u!" }, StringSplitOptions.None)
                .Where(document => document.StartsWith("21 &")) // 21 : l'identifiant de classe de Material
                .ToArray();
            Assert.That(materiaux, Is.Not.Empty);
            Assert.That(materiaux.SelectMany(Ecarts), Is.Empty);
        }

        static IEnumerable<string> Ecarts(string materiau)
        {
            var nom = Valeur(materiau, "m_Name");
            if (!materiau.Contains("stringTagMap:\n    RenderType: Opaque\n"))
                yield return $"{nom} : sans l'étiquette RenderType: Opaque";
            if (!materiau.Contains("disabledShaderPasses:\n  - MOTIONVECTORS\n"))
                yield return $"{nom} : passe des vecteurs de mouvement active";
            if (Valeur(materiau, "- _Color") != Valeur(materiau, "- _BaseColor"))
                yield return $"{nom} : _Color n'est pas _BaseColor";
        }

        // La valeur d'une clé telle qu'Unity l'écrit, « clé: valeur » sur sa propre ligne.
        static string Valeur(string document, string cle) => document.Split('\n')
            .Select(ligne => ligne.Trim())
            .First(ligne => ligne.StartsWith(cle + ": "))
            .Substring(cle.Length + 2);
    }
}
