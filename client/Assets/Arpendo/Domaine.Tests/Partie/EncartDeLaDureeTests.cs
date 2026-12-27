using System;
using System.Globalization;
using System.Linq;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// L'encart du bloc « Créer une partie » (spec UX §5.1), dans un fuseau aux règles de Paris, construit
    /// ici : l'identifiant d'un fuseau du système change d'un poste à l'autre. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class EncartDeLaDureeTests
    {
        const int Minute = 60;
        const int Heure = 3600;
        const int Jour = 24 * Heure;

        // UTC+1, puis UTC+2 du dernier dimanche de mars à 2 h au dernier dimanche d'octobre à 3 h.
        static readonly TimeZoneInfo Paris = TimeZoneInfo.CreateCustomTimeZone("paris", TimeSpan.FromHours(1), "Paris", "Paris", "Paris, été", new[]
        {
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, DateTime.MaxValue.Date, TimeSpan.FromHours(1),
                DernierDimanche(mois: 3, heure: 2), DernierDimanche(mois: 10, heure: 3)),
        });

        static TimeZoneInfo.TransitionTime DernierDimanche(int mois, int heure) =>
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, heure, 0, 0), mois, 5, DayOfWeek.Sunday);

        // Ses espaces insécables, celles de TextesTests, en espaces simples.
        static string Encart(string maintenant, int secondes) => EncartDeLaDuree.Composer(Textes.Fr,
            DureeDePartie.Toutes.Single(duree => duree.Secondes == secondes), DateTimeOffset.Parse(maintenant, CultureInfo.InvariantCulture), Paris).Replace('\u00A0', ' ');

        // L'exemple de la spec, mot pour mot.
        [Test]
        public void L_encart_est_celui_de_la_spec()
        {
            Assert.That(Encart("2026-08-14T14:42:30Z", 2 * Heure), Is.EqualTo(
                "La partie démarre tout de suite et se termine le 14 août à 18 h 42. Tu peux voler une tuile au même joueur toutes les 3 min."));
        }

        [TestCase("2026-08-13T16:42:00Z", Jour, "le 14 août à 18 h 42.", TestName = "La fin en heure d'été")]
        [TestCase("2026-10-24T12:00:00Z", Jour, "le 25 octobre à 13 h 00.", TestName = "Le retour à l'heure d'hiver pendant la partie")]
        [TestCase("2027-03-27T12:00:00Z", Jour, "le 28 mars à 14 h 00.", TestName = "Le passage à l'heure d'été pendant la partie")]
        [TestCase("2026-12-27T10:05:00Z", 7 * Jour, "le 3 janvier à 11 h 05.", TestName = "Le passage d'année")]
        [TestCase("2026-12-27T10:05:00Z", 30 * Jour, "le 26 janvier à 11 h 05.", TestName = "Un mois vaut trente jours")]
        [TestCase("2026-08-31T21:59:00Z", 30 * Minute, "le 1er septembre à 0 h 29.", TestName = "Le premier du mois, à l'heure locale")]
        [TestCase("2026-08-20T21:59:00Z", 30 * Minute, "le 21 août à 0 h 29.", TestName = "Le vingt et un, en chiffres")]
        [TestCase("2026-08-14T16:42:00+02:00", 2 * Heure, "le 14 août à 18 h 42.", TestName = "Un instant donné hors d'UTC")]
        public void La_fin_se_dit_dans_le_fuseau(string maintenant, int secondes, string fin)
        {
            Assert.That(Encart(maintenant, secondes), Does.Contain(" se termine " + fin + " Tu peux"));
        }

        [Test]
        public void Chaque_mois_porte_son_nom()
        {
            var noms = Enumerable.Range(1, 12).Select(mois => Encart($"2026-{mois:00}-14T12:00:00Z", Heure).Split(new[] { " le 14 ", " à " }, StringSplitOptions.None)[1]);

            Assert.That(noms, Is.EqualTo(new[] { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" }));
        }

        // Les paires durée → verrou sont celles de contrats/durees-partie.json.
        [TestCase(4 * Heure, "toutes les 3 min.")]
        [TestCase(Jour, "toutes les 5 min.")]
        public void Le_verrou_de_vol_suit_la_duree(int secondes, string fin)
        {
            Assert.That(Encart("2026-08-14T12:00:00Z", secondes), Does.EndWith(fin));
        }

        // La culture du système n'est pas garantie sous IL2CPP.
        [Test]
        public void La_culture_du_systeme_ne_change_rien()
        {
            var culture = CultureInfo.CurrentCulture;
            var attendu = Encart("2026-08-14T12:00:00Z", Jour);
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("en-US");
                Assert.That(Encart("2026-08-14T12:00:00Z", Jour), Is.EqualTo(attendu));
                Assert.That(attendu, Does.Contain("août"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
