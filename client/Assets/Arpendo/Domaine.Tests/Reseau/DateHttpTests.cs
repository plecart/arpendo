using System;
using System.Globalization;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>
    /// La date d'un en-tête HTTP, dans la seule forme que l'api émet : la forme courante de la RFC 9110,
    /// §5.6.7. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au
    /// sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class DateHttpTests
    {
        const string Valide = "Tue, 01 Dec 2026 23:10:09 GMT";

        static readonly DateTimeOffset Instant = new DateTimeOffset(2026, 12, 1, 23, 10, 9, TimeSpan.Zero);

        [Test]
        public void Une_date_se_lit_en_temps_universel()
        {
            Assert.That(DateHttp.Lire(Valide), Is.EqualTo(Instant));
            Assert.That(DateHttp.Lire(Valide).Value.Offset, Is.EqualTo(TimeSpan.Zero));
        }

        // Le calendrier du thaï est bouddhique : 2026 y est l'an 1483. Le français est la langue du jeu.
        [TestCase("th-TH")]
        [TestCase("fr-FR")]
        public void Une_date_se_lit_de_meme_dans_la_langue_du_telephone(string langue)
        {
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(langue);
            try
            {
                Assert.That(DateHttp.Lire(Valide), Is.EqualTo(Instant));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        // Absente ; vide ; blanche ; un mot ; la forme ISO 8601 ; les deux formes obsolètes de la RFC 9110,
        // §5.6.7 ; un décalage, une autre zone, ou aucune ; un jour de la semaine faux ; un jour hors du
        // mois ; un jour à un chiffre ; un blanc de tête, une suite.
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("demain")]
        [TestCase("2026-12-01T23:10:09Z")]
        [TestCase("Tuesday, 01-Dec-26 23:10:09 GMT")]
        [TestCase("Tue Dec  1 23:10:09 2026")]
        [TestCase("Tue, 01 Dec 2026 23:10:09 +0100")]
        [TestCase("Tue, 01 Dec 2026 23:10:09 CET")]
        [TestCase("Tue, 01 Dec 2026 23:10:09")]
        [TestCase("Mon, 01 Dec 2026 23:10:09 GMT")]
        [TestCase("Tue, 32 Dec 2026 23:10:09 GMT")]
        [TestCase("Tue, 1 Dec 2026 23:10:09 GMT")]
        [TestCase(" Tue, 01 Dec 2026 23:10:09 GMT")]
        [TestCase("Tue, 01 Dec 2026 23:10:09 GMT, Tue, 01 Dec 2026 23:10:09 GMT")]
        public void Une_date_absente_ou_illisible_n_en_est_pas_une(string valeur)
        {
            Assert.That(DateHttp.Lire(valeur), Is.Null);
        }
    }
}
