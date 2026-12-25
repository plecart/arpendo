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
        static readonly string[] Clair = { "E9E7E1", "DCE2E8", "E3E0D7", "D9D5CA", "FFFFFF" };
        static readonly string[] Sombre = { "191D1A", "10161C", "232722", "2E332D", "3C403C" };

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
