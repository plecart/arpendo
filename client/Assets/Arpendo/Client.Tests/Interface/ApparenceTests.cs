using System;
using System.Reflection;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using NUnit.Framework;
using UnityEngine.Android;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Le mode et les animations, lus du système (spec UX §1.5, §1.6).</summary>
    public class ApparenceTests
    {
        // Android bascule en nuit, l'application au premier plan : seul le système lève l'événement.
        [Test]
        public void Le_mode_change_application_ouverte()
        {
            using var systeme = new FauxSysteme();
            systeme.Appliquer();
            var racine = new VisualElement();
            using var panneau = new PanneauDeTest(racine);
            Apparence.Suivre(racine);

            systeme.ModeSombre = true;
            var evenement = typeof(AndroidApplication).GetField(nameof(AndroidApplication.onConfigurationChanged), BindingFlags.NonPublic | BindingFlags.Static);
            ((Action<AndroidConfiguration>)evenement.GetValue(null))?.Invoke(null);
            Assert.That(racine.GetClasses(), Is.EquivalentTo(new[] { Apparence.ClasseSombre }));
        }

        [Test]
        public void La_racine_suit_le_systeme_a_chaud()
        {
            using var systeme = new FauxSysteme { ModeSombre = true, EchelleDesAnimations = 0f };
            systeme.Appliquer();
            var racine = new VisualElement();
            using var panneau = new PanneauDeTest(racine);
            Apparence.Suivre(racine);
            Assert.That(racine.GetClasses(), Is.EquivalentTo(new[] { Apparence.ClasseSombre, Apparence.ClasseSansAnimation }));

            (systeme.ModeSombre, systeme.EchelleDesAnimations) = (false, 0.5f);
            systeme.Appliquer();
            Assert.That(racine.GetClasses(), Is.Empty);
        }
    }
}
