using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Le mode et les animations, lus du système (spec UX §1.5, §1.6).</summary>
    public class ApparenceTests
    {
        // Les bits 0x0F du uiMode disent le type d'appareil, ceux de 0x30 la nuit : non définie, non, oui.
        [TestCase(0x01, false)]
        [TestCase(0x11, false)]
        [TestCase(0x21, true)]
        [TestCase(0x20, true)]
        [TestCase(0x30, false)]
        public void Le_mode_se_lit_aux_bits_de_nuit(int uiMode, bool sombre)
        {
            Assert.That(Apparence.EstSombre(uiMode), Is.EqualTo(sombre));
        }

        [Test]
        public void La_racine_suit_le_systeme_a_chaud()
        {
            using var systeme = new FauxSysteme { UiMode = FauxSysteme.DeNuit, EchelleDesAnimations = 0f };
            systeme.Appliquer();
            var racine = new VisualElement();
            using var panneau = new PanneauDeTest(racine);
            Apparence.Suivre(racine);
            Assert.That(racine.GetClasses(), Is.EquivalentTo(new[] { Apparence.ClasseSombre, Apparence.ClasseSansAnimation }));

            (systeme.UiMode, systeme.EchelleDesAnimations) = (FauxSysteme.Jour, 0.5f);
            systeme.Appliquer();
            Assert.That(racine.GetClasses(), Is.Empty);
        }
    }
}
