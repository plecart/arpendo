using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le morceau de carte, dans son panneau (spec UX §5.3).</summary>
    public class MorceauDeCarteTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Il_remplit_le_carre_du_signe_et_se_repeint_quand_la_couleur_ou_le_mode_change()
        {
            var dessins = 0;
            var morceau = new MorceauDeCarte();
            morceau.generateVisualContent += _ => dessins++;
            var carre = new VisualElement { style = { position = Position.Absolute, left = -40f, top = -300f, width = 1000f, height = 1000f } };
            carre.Add(morceau);
            Calques[Calque.Ecran].Add(carre);
            yield return MiseEnPage();
            Assert.That((morceau.worldBound, dessins), Is.EqualTo((carre.worldBound, 1)));
            Assert.That((morceau.pickingMode, morceau.focusable, morceau.childCount), Is.EqualTo((PickingMode.Ignore, false, 0)));

            foreach (var colorId in Enumerable.Range(1, 10))
            {
                morceau.ColorId = colorId;
                yield return MiseEnPage();
                Assert.That(dessins, Is.EqualTo(1 + colorId));
            }

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(dessins, Is.EqualTo(12));

            foreach (var fois in new[] { "libérée", "la même" })
            {
                morceau.ColorId = null;
                yield return MiseEnPage();
                Assert.That(dessins, Is.EqualTo(13), fois);
            }
        }
    }
}
