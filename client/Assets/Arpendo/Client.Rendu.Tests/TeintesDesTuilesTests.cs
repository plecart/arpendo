using System.Collections;
using System.Linq;
using Arpendo.Client.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les valeurs globales de la couche des tuiles (spec UX §3.3) : chaque couleur à son rang.</summary>
    public class TeintesDesTuilesTests : TestsDeRendu
    {
        // Le bleu #3B6DF4, au rang 7, et la couleur manquante, au 0 ; les aplats : sol, rue, toit, mur.
        [UnityTest]
        public IEnumerator Les_teintes_d_un_joueur_sont_a_leur_rang_et_suivent_le_mode_a_chaud()
        {
            TeintesDesTuiles.Suivre(Calques);
            Assert.That(Aplats(7), Is.EqualTo(new[] { "6289F4", "7E9EF5", "3B6DF4", "3155B2" }));
            Assert.That(Aplats(0)[2], Is.EqualTo("C7C3B5"));
            Assert.That(Shader.GetGlobalVectorArray("_PaleursDesTuiles")[7].w, Is.EqualTo(0.55f));

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(Aplats(7), Is.EqualTo(new[] { "3057BB", "4365BF", "3B6DF4", "284590" }));
            Assert.That(Aplats(0)[2], Is.EqualTo("3A403A"));
            Assert.That(Shader.GetGlobalVectorArray("_PaleursDesTuiles")[7].w, Is.EqualTo(0.14f));
        }

        static string[] Aplats(int joueur) => Shader.GetGlobalVectorArray("_AplatsDesTuiles")
            .Where((_, rang) => rang % 11 == joueur).Select(couleur => ColorUtility.ToHtmlStringRGB(couleur)).ToArray();
    }
}
