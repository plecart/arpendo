using System.Collections;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'aperçu de la couleur, dans son panneau (spec UX §5.3).</summary>
    public class ApercuDeLaCouleurTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Il_fait_96_dp_et_se_repeint_quand_la_couleur_ou_le_mode_change()
        {
            var dessins = 0;
            var apercu = new ApercuDeLaCouleur();
            apercu.generateVisualContent += _ => dessins++;
            Calques[Calque.Ecran].Add(apercu);
            yield return MiseEnPage();
            Assert.That((apercu.layout.size, dessins), Is.EqualTo((new Vector2(96f, 96f), 1)));

            apercu.ColorId = 7;
            yield return MiseEnPage();
            Assert.That(dessins, Is.EqualTo(2));

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(dessins, Is.EqualTo(3));
        }
    }
}
