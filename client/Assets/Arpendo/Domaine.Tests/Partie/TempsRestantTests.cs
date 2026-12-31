using System;
using System.Linq;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// Le temps restant d'une partie (spec UX §7.1, « Le timer »), à une heure donnée : chaque format, chacune de
    /// ses bornes, sa lecture, et l'instant où il change. Ce fichier tourne par <c>dotnet test</c> et en EditMode :
    /// il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class TempsRestantTests
    {
        const double Minute = 60;
        const double Heure = 60 * Minute;
        const double Jour = 24 * Heure;

        // Une fraction de seconde : le serveur date la fin à la microseconde.
        static readonly DateTimeOffset Fin = new DateTimeOffset(2026, 12, 31, 18, 42, 7, 345, TimeSpan.Zero);

        static TempsRestant Avant(double secondes) => TempsRestant.Lire(Textes.Fr, Fin, Fin.AddSeconds(-secondes));

        // Ses espaces insécables, celles de TextesTests, en espaces simples.
        static string Affiche(TempsRestant temps) => temps.Texte.Replace('\u00A0', ' ');

        [TestCase(30 * Jour, "30 j")]
        [TestCase(8 * Jour + 5 * Heure, "8 j")]
        [TestCase(8 * Jour - 1, "7 j")]
        [TestCase(7 * Jour + 1, "7 j")]
        [TestCase(7 * Jour, "7 j 00 h")]
        [TestCase(7 * Jour - 1, "6 j 23 h")]
        [TestCase(2 * Jour + 4 * Heure, "2 j 04 h")]
        [TestCase(48 * Heure, "2 j 00 h")]
        [TestCase(48 * Heure - 1, "47 h")]
        [TestCase(2 * Heure, "2 h")]
        [TestCase(2 * Heure - 1, "1 h 59")]
        [TestCase(Heure + 5 * Minute, "1 h 05")]
        [TestCase(Heure, "1 h 00")]
        [TestCase(Heure - 1, "59 min")]
        [TestCase(10 * Minute, "10 min")]
        [TestCase(10 * Minute - 1, "09:59")]
        [TestCase(10 * Minute - 0.001, "09:59")]
        [TestCase(1, "00:01")]
        [TestCase(0.001, "00:00")]
        [TestCase(0, "Terminée")]
        [TestCase(-Jour, "Terminée")]
        public void Le_format_suit_le_temps_qui_reste_arrondi_vers_le_bas(double secondes, string affiche)
        {
            Assert.That(Affiche(Avant(secondes)), Is.EqualTo(affiche));
        }

        [TestCase(8 * Jour + 5 * Heure, "Temps restant : 8 jours")]
        [TestCase(7 * Jour, "Temps restant : 7 jours")]
        [TestCase(2 * Jour + 4 * Heure, "Temps restant : 2 jours et 4 heures")]
        [TestCase(2 * Jour + Heure, "Temps restant : 2 jours et 1 heure")]
        [TestCase(47 * Heure, "Temps restant : 47 heures")]
        [TestCase(Heure + 12 * Minute, "Temps restant : 1 heure et 12 minutes")]
        [TestCase(Heure + Minute, "Temps restant : 1 heure et 1 minute")]
        [TestCase(Heure, "Temps restant : 1 heure")]
        [TestCase(47 * Minute, "Temps restant : 47 minutes")]
        [TestCase(9 * Minute + 47, "Temps restant : 9 minutes et 47 secondes")]
        [TestCase(Minute + 1, "Temps restant : 1 minute et 1 seconde")]
        [TestCase(2 * Minute, "Temps restant : 2 minutes")]
        [TestCase(45, "Temps restant : 45 secondes")]
        [TestCase(0.5, "Temps restant : 0 seconde")]
        [TestCase(0, "Terminée")]
        public void Le_lecteur_d_ecran_dit_le_meme_temps_en_toutes_lettres(double secondes, string lecture)
        {
            Assert.That(Avant(secondes).Lecture, Is.EqualTo(lecture));
        }

        [TestCase(Jour, false)]
        [TestCase(10 * Minute, false)]
        [TestCase(10 * Minute - 0.001, true)]
        [TestCase(0.001, true)]
        [TestCase(0, false)]
        public void Sous_dix_minutes_se_signale_jusqu_a_la_fin(double secondes, bool sousDixMinutes)
        {
            Assert.That(Avant(secondes).SousDixMinutes, Is.EqualTo(sousDixMinutes));
        }

        // De changement en changement, d'un départ sans rapport avec une borne jusqu'à la fin : 24 de jour en jour,
        // jusqu'à « 7 j 00 h », puis 120 et 46 d'heure en heure, 60 et 50 de minute en minute, 600 de seconde en
        // seconde, et « Terminée ».
        [Test]
        public void L_affichage_change_a_l_instant_annonce_et_jamais_avant()
        {
            var maintenant = Fin.AddSeconds(-(30 * Jour + 5 * Heure + 0.123));
            var temps = TempsRestant.Lire(Textes.Fr, Fin, maintenant);
            var changements = 0;

            while (temps.ProchainChangement is DateTimeOffset prochain)
            {
                Assert.That(prochain, Is.GreaterThan(maintenant));
                var justeAvant = TempsRestant.Lire(Textes.Fr, Fin, prochain.AddTicks(-1));
                Assert.That((justeAvant.Texte, justeAvant.Lecture, justeAvant.ProchainChangement), Is.EqualTo((temps.Texte, temps.Lecture, temps.ProchainChangement)));

                var suivant = TempsRestant.Lire(Textes.Fr, Fin, prochain);
                Assert.That(suivant.Texte, Is.Not.EqualTo(temps.Texte));
                (maintenant, temps) = (prochain, suivant);
                changements++;
            }

            Assert.That(temps.Texte, Is.EqualTo("Terminée"));
            Assert.That(maintenant, Is.EqualTo(Fin));
            Assert.That(changements, Is.EqualTo(901));
        }

        // Un texte par format, au plus long temps qu'il affiche : de quoi réserver sa place une fois pour toutes.
        [Test]
        public void Les_plus_larges_sont_les_derniers_temps_de_chaque_format_et_Terminee()
        {
            var larges = TempsRestant.LesPlusLarges(Textes.Fr).Select(texte => texte.Replace('\u00A0', ' '));

            Assert.That(larges, Is.EquivalentTo(new[] { "30 j", "7 j 00 h", "47 h", "1 h 59", "59 min", "09:59", "Terminée" }));
        }

        [Test]
        public void Les_deux_heures_se_comparent_d_un_fuseau_a_l_autre()
        {
            var ailleurs = Fin.AddSeconds(-47 * Minute).ToOffset(TimeSpan.FromHours(9));

            Assert.That(Affiche(TempsRestant.Lire(Textes.Fr, Fin, ailleurs)), Is.EqualTo("47 min"));
        }
    }
}
