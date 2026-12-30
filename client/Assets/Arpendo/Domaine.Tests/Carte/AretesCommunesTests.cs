using System;
using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les côtés partagés de deux tuiles, sommets écrits à quelques nanomètres près (ADR client-10, « Décision »,
    /// point 2). Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5
    /// (ADR client-03, décision 2).
    /// </summary>
    public class AretesCommunesTests
    {
        // En degrés : 5 nm, plus que l'écart relevé le 30 décembre 2026 entre le téléphone et h3-py, 3,2 nm au pire.
        const double Ecart = 5e-9 / 111320;

        // Un côté d'une cinquantaine de mètres, centré sur un point.
        static (PointDeCarte Debut, PointDeCarte Fin) Cote(double latitude, double longitude) => (
            new PointDeCarte(latitude - 2e-4, longitude - 1e-4), new PointDeCarte(latitude + 2e-4, longitude + 1e-4));

        static bool Apparies((PointDeCarte Debut, PointDeCarte Fin) un, (PointDeCarte Debut, PointDeCarte Fin) autre)
        {
            var aretes = new AretesCommunes<string>();
            Assert.That(aretes.Apparier(un.Debut, un.Fin, "un", out _), Is.False);
            return aretes.Apparier(autre.Debut, autre.Fin, "autre", out var trouve) && trouve == "un";
        }

        // 0 est la limite d'une case dans les deux sens : l'écart y met les deux milieux dans des cases différentes.
        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        [TestCase(1, 1)]
        [TestCase(1, -1)]
        [TestCase(-1, 1)]
        [TestCase(-1, -1)]
        public void Un_cote_ecrit_de_part_et_d_autre_d_une_limite_de_case_se_retrouve(int versLeNord, int versLEst)
        {
            var un = Cote(versLeNord * Ecart, versLEst * Ecart);
            var autre = Cote(-versLeNord * Ecart, -versLEst * Ecart);

            Assert.That(Apparies(un, autre), Is.True);
        }

        [TestCase(48.86745, 2.3635)]
        [TestCase(-33.85678, 151.2153)]
        [TestCase(-16.5, -179.99)]
        public void L_ordre_des_bouts_ne_compte_pas(double latitude, double longitude)
        {
            var (debut, fin) = Cote(latitude, longitude);

            Assert.That(Apparies((debut, fin), (fin, debut)), Is.True);
        }

        // Un côté le long de l'antiméridien, et un autre qui le coupe.
        [TestCase(180, 180, -180, -180)]
        [TestCase(180, 180, 180, -180)]
        [TestCase(179.9999, -179.9999, -180.0001, -179.9999)]
        [TestCase(179.9999, -179.9999, 179.9999, 180.0001)]
        [TestCase(179.9999, -179.9998, -179.9998, 179.9999)]
        public void Sur_l_antimeridien_le_signe_de_la_longitude_ne_compte_pas(double debut, double fin, double autreDebut, double autreFin)
        {
            var un = (new PointDeCarte(-16.5, debut), new PointDeCarte(-16.4995, fin));
            var autre = (new PointDeCarte(-16.5, autreDebut), new PointDeCarte(-16.4995, autreFin));

            Assert.That(Apparies(un, autre), Is.True);
        }

        // Décalé de 11 m : bien moins que ce qui sépare deux côtés d'une tuile.
        [TestCase(1e-4, 0)]
        [TestCase(0, 1e-4)]
        [TestCase(-1e-4, 1e-4)]
        public void Deux_cotes_voisins_ne_se_confondent_pas(double versLeNord, double versLEst)
        {
            Assert.That(Apparies(Cote(0, 0), Cote(versLeNord, versLEst)), Is.False);
        }

        [Test]
        public void Un_cote_apparie_n_attend_plus()
        {
            var aretes = new AretesCommunes<int>();
            var (debut, fin) = Cote(43.3, 5.37);

            Assert.That(aretes.Apparier(debut, fin, 1, out _), Is.False);
            Assert.That(aretes.Apparier(fin, debut, 2, out var autre), Is.True);
            Assert.That(autre, Is.EqualTo(1));
            Assert.That(aretes.Apparier(debut, fin, 3, out _), Is.False);
        }

        // Chaque tuile écrit ses sommets avec son propre écart, comme sur le téléphone.
        [TestCaseSource(typeof(LieuxDeTuiles), nameof(LieuxDeTuiles.Tous))]
        public void Les_cotes_apparies_sont_ceux_des_voisines_de_h3(ulong centre)
        {
            var hasard = new Random(215);
            var disque = LieuxDeTuiles.Disque(centre, 15);
            var aretes = new AretesCommunes<ulong>();
            var paires = 0;
            foreach (var tuile in disque)
            {
                var contour = GrilleH3.Contour(tuile).Select(sommet => new PointDeCarte(
                    sommet.Latitude + hasard.Next(-1, 2) * Ecart, sommet.Longitude + hasard.Next(-1, 2) * Ecart)).ToList();
                var voisines = GrilleH3.Voisines(tuile);
                for (var cote = 0; cote < contour.Count; cote++)
                {
                    if (!aretes.Apparier(contour[cote], contour[(cote + 1) % contour.Count], tuile, out var autre))
                        continue;
                    Assert.That(voisines, Does.Contain(autre));
                    paires++;
                }
            }

            Assert.That(paires, Is.EqualTo(disque.Sum(tuile => GrilleH3.Voisines(tuile).Count(disque.Contains)) / 2));
        }
    }
}
