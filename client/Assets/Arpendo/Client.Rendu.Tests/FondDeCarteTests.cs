using System.Collections;
using System.Linq;
using Arpendo.Client.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les couleurs globales du fond de carte (spec UX §3.2).</summary>
    public class FondDeCarteTests : TestsDeRendu
    {
        // Sol, eau, toit libre, mur, route : l'ordre que lisent les shaders.
        static readonly string[] Clair = { "EAE5D8", "CCDCE4", "E3E0D7", "D7D2C5", "FDFBF6" };
        static readonly string[] Sombre = { "1B201B", "142F3D", "2A302A", "171B17", "3C433C" };

        [UnityTest]
        public IEnumerator Les_couleurs_globales_suivent_le_mode_a_chaud()
        {
            FondDeCarte.Suivre(Calques);
            Assert.That(Globales(), Is.EqualTo(Clair));

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(Globales(), Is.EqualTo(Sombre));

            yield return Regler(systeme => systeme.ModeSombre = false);
            Assert.That(Globales(), Is.EqualTo(Clair));
        }

        static string[] Globales() =>
            Shader.GetGlobalVectorArray(FondDeCarte.Couleurs).Select(couleur => ColorUtility.ToHtmlStringRGB(couleur)).ToArray();
    }
}
