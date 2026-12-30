using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// L'animation d'une capture (spec UX §3.3). Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en
    /// tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class AnimationDeCaptureTests
    {
        [Test]
        public void Elle_dure_les_400_ms_de_la_pulsation()
        {
            Assert.That(AnimationDeCapture.DureeMs, Is.EqualTo(400));
        }

        // Calculés à la main : 1 - (2/3)³, 1 - (1/3)³, 1 - (1/2)³.
        [TestCase(-10, 0, 0)]
        [TestCase(0, 0, 0)]
        [TestCase(100, 0.7037, 0.875)]
        [TestCase(200, 0.9630, 1)]
        [TestCase(300, 1, 0.875)]
        [TestCase(400, 1, 0)]
        [TestCase(5000, 1, 0)]
        public void La_couleur_arrive_en_300_ms_et_la_pulsation_culmine_a_200(double ecouleMs, double couleur, double pulsation)
        {
            var (partDeCouleur, partDePulsation) = AnimationDeCapture.A(ecouleMs);

            Assert.That(partDeCouleur, Is.EqualTo(couleur).Within(0.0001));
            Assert.That(partDePulsation, Is.EqualTo(pulsation).Within(0.0001));
        }
    }
}
