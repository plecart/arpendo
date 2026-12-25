using System;
using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les couleurs du fond de carte, recopiées une à une de la table de la spec UX §3.2.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class CouleursDuFondTests
    {
        [TestCase(SurfaceDuFond.Sol, "#E9E7E1", "#191D1A")]
        [TestCase(SurfaceDuFond.Eau, "#DCE2E8", "#10161C")]
        [TestCase(SurfaceDuFond.ToitLibre, "#E3E0D7", "#232722")]
        [TestCase(SurfaceDuFond.Mur, "#D9D5CA", "#2E332D")]
        [TestCase(SurfaceDuFond.Route, "#FFFFFF", "#3C403C")]
        public void Chaque_surface_a_sa_couleur_par_mode(SurfaceDuFond surface, string clair, string sombre)
        {
            Assert.That(CouleursDuFond.Hexadecimale(surface, sombre: false), Is.EqualTo(clair));
            Assert.That(CouleursDuFond.Hexadecimale(surface, sombre: true), Is.EqualTo(sombre));
        }

        // Une surface ajoutée sans sa couleur lève ici.
        [Test]
        public void Aucune_surface_n_est_sans_couleur()
        {
            var surfaces = Enum.GetValues(typeof(SurfaceDuFond)).Cast<SurfaceDuFond>().ToList();

            Assert.That(surfaces.Select(surface => CouleursDuFond.Hexadecimale(surface, sombre: false)), Is.Unique);
            Assert.Throws<ArgumentOutOfRangeException>(() => CouleursDuFond.Hexadecimale((SurfaceDuFond)surfaces.Count, sombre: false));
        }
    }
}
