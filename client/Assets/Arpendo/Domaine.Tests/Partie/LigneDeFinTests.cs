using System;
using System.Globalization;
using System.Linq;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// La ligne de fin du bloc « Créer ta partie » (spec UX §5.1), dans un fuseau aux règles de Paris, construit
    /// ici : l'identifiant d'un fuseau du système change d'un poste à l'autre. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class LigneDeFinTests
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

        static string Composer(string maintenant, int secondes) => LigneDeFin.Composer(Textes.Fr,
            DureeDePartie.Toutes.Single(duree => duree.Secondes == secondes), DateTimeOffset.Parse(maintenant, CultureInfo.InvariantCulture), Paris);

        // Ses espaces insécables, celles de TextesTests, en espaces simples.
        static string Fin(string maintenant, int secondes) => Composer(maintenant, secondes).Replace('\u00A0', ' ');

        // Les huit crans, à 11 h 42 : les deux exemples de la spec, et ce que donnent les autres.
        [TestCase(30 * Minute, "fin aujourd'hui, 12 h 12")]
        [TestCase(Heure, "fin aujourd'hui, 12 h 42")]
        [TestCase(2 * Heure, "fin aujourd'hui, 13 h 42")]
        [TestCase(4 * Heure, "fin aujourd'hui, 15 h 42")]
        [TestCase(Jour, "fin demain, 11 h 42")]
        [TestCase(2 * Jour, "fin le 16 août, 11 h 42")]
        [TestCase(7 * Jour, "fin le 21 août, 11 h 42")]
        [TestCase(30 * Jour, "fin le 13 septembre, 11 h 42")]
        public void Chaque_cran_dit_sa_fin(int secondes, string fin)
        {
            Assert.That(Fin("2026-08-14T09:42:30Z", secondes), Is.EqualTo(fin));
        }

        // Le jour se compare en dates du téléphone, jamais en heures écoulées.
        [TestCase("2026-08-20T21:29:59Z", 30 * Minute, "fin aujourd'hui, 23 h 59", TestName = "Une minute avant minuit, aujourd'hui")]
        [TestCase("2026-08-20T21:30:00Z", 30 * Minute, "fin demain, 0 h 00", TestName = "À minuit, demain")]
        [TestCase("2026-08-20T22:00:00Z", 30 * Minute, "fin aujourd'hui, 0 h 30", TestName = "Après minuit au téléphone, avant minuit en UTC")]
        [TestCase("2026-08-20T21:59:00Z", 2 * Jour, "fin le 22 août, 23 h 59", TestName = "Quarante-huit heures, après-demain")]
        [TestCase("2026-08-30T22:29:00Z", 2 * Jour, "fin le 2 septembre, 0 h 29", TestName = "Un autre jour, à l'heure locale")]
        [TestCase("2026-08-29T22:29:00Z", 2 * Jour, "fin le 1er septembre, 0 h 29", TestName = "Le premier du mois")]
        [TestCase("2026-08-12T16:42:00Z", 2 * Jour, "fin le 14 août, 18 h 42", TestName = "L'exemple de la spec")]
        [TestCase("2026-08-14T16:42:00+02:00", 2 * Heure, "fin aujourd'hui, 18 h 42", TestName = "Un instant donné hors d'UTC")]
        [TestCase("2026-10-24T12:00:00Z", Jour, "fin demain, 13 h 00", TestName = "Le retour à l'heure d'hiver pendant la partie")]
        [TestCase("2026-10-24T22:30:00Z", Jour, "fin aujourd'hui, 23 h 30", TestName = "Vingt-quatre heures dans un jour de vingt-cinq")]
        [TestCase("2027-03-27T12:00:00Z", Jour, "fin demain, 14 h 00", TestName = "Le passage à l'heure d'été pendant la partie")]
        [TestCase("2027-03-27T22:30:00Z", Jour, "fin le 29 mars, 0 h 30", TestName = "Vingt-quatre heures par-dessus un jour de vingt-trois")]
        [TestCase("2026-12-31T10:05:00Z", Jour, "fin demain, 11 h 05", TestName = "Le premier janvier, demain")]
        [TestCase("2026-12-31T10:05:00Z", 2 * Jour, "fin le 2 janvier, 11 h 05", TestName = "Le passage d'année")]
        [TestCase("2026-12-27T10:05:00Z", 30 * Jour, "fin le 26 janvier, 11 h 05", TestName = "Un mois vaut trente jours")]
        public void Le_jour_et_l_heure_sont_ceux_du_telephone(string maintenant, int secondes, string fin)
        {
            Assert.That(Fin(maintenant, secondes), Is.EqualTo(fin));
        }

        [Test]
        public void L_heure_et_la_date_ne_se_coupent_pas()
        {
            Assert.That(Composer("2026-08-12T16:42:00Z", 2 * Jour), Is.EqualTo("fin le 14\u00A0août, 18\u00A0h\u00A042"));
            Assert.That(Composer("2026-08-12T16:42:00Z", Jour), Is.EqualTo("fin demain, 18\u00A0h\u00A042"));
            Assert.That(Composer("2026-08-12T16:42:00Z", Heure), Is.EqualTo("fin aujourd'hui, 19\u00A0h\u00A042"));
        }

        [Test]
        public void Chaque_mois_porte_son_nom()
        {
            var noms = Enumerable.Range(1, 12).Select(mois => Fin($"2026-{mois:00}-12T12:00:00Z", 2 * Jour).Split(new[] { "fin le 14 ", ", " }, StringSplitOptions.None)[1]);

            Assert.That(noms, Is.EqualTo(new[] { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" }));
        }

        // La culture du système n'est pas garantie sous IL2CPP.
        [Test]
        public void La_culture_du_systeme_ne_change_rien()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("en-US");
                Assert.That(Fin("2026-08-12T16:42:00Z", 2 * Jour), Is.EqualTo("fin le 14 août, 18 h 42"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
