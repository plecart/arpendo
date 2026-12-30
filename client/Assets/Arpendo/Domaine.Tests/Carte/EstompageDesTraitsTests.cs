using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// L'estompage des traits en dézoom (spec UX §3.3). Ce fichier tourne par <c>dotnet test</c> et en EditMode : il
    /// s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EstompageDesTraitsTests
    {
        // Attendus calculés le 30 décembre 2026, côté moyen de h3-py 4.5.1, par :
        // uv run --no-project --with h3==4.5.1 python -I -c "import h3; from math import *; [print(min(1,
        // h3.average_hexagon_edge_length(10, 'm') * sqrt(3) / 2 / cos(radians(la)) / (4 * 2 * pi * 6378137 / 2**z
        // * tan(radians(30)) / h) / 24)) for la, z, h in [(48.86745, 18, 800), (48.86745, 15, 800), (48.86745, 14, 800),
        // (48.86745, 14, 1024), (48.86745, 6, 800), (0, 15, 800), (-33.85678, 14, 800)]]"
        [TestCase(48.86745, 18, 800, 1)]
        [TestCase(48.86745, 15, 800, 1, Description = "une demi-tuile de 28 dp")]
        [TestCase(48.86745, 14, 800, 0.58938)]
        [TestCase(48.86745, 14, 1024, 0.75441, Description = "sur un écran plus haut")]
        [TestCase(48.86745, 6, 800, 0.0023023)]
        [TestCase(0, 15, 800, 0.77539, Description = "à l'équateur, une demi-tuile de 19 dp")]
        [TestCase(-33.85678, 14, 800, 0.46686)]
        public void Les_traits_maigrissent_sous_une_demi_tuile_de_24_dp(double latitude, double zoom, double hauteur, double attendue)
        {
            var vue = new VueDeCarte(new PointDeCarte(latitude, 2.3635), zoom, 30);

            Assert.That(EstompageDesTraits.Part(vue, hauteur), Is.EqualTo(attendue).Within(0.0001 * attendue));
        }
    }
}
