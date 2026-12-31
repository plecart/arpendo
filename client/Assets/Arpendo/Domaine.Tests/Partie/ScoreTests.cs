using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// Le score tel que le cadre le montre et que le lecteur d'écran le dit (spec UX §7.1). Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ScoreTests
    {
        // Les espaces insécables des milliers et de « pts », en espaces simples.
        static string Simple(string texte) => texte.Replace('\u00A0', ' ');

        [TestCase(0, 0L, "0", "0 pts", "0 hexagone, 0 point")]
        [TestCase(1, 100L, "1", "100 pts", "1 hexagone, 100 points")]
        [TestCase(2, 200L, "2", "200 pts", "2 hexagones, 200 points")]
        [TestCase(124, 12400L, "124", "12 400 pts", "124 hexagones, 12 400 points")]
        [TestCase(999, 99900L, "999", "99 900 pts", "999 hexagones, 99 900 points")]
        [TestCase(1000, 100000L, "1 000", "100 000 pts", "1 000 hexagones, 100 000 points")]
        [TestCase(3000, 300000L, "3 000", "300 000 pts", "3 000 hexagones, 300 000 points")]
        [TestCase(12345678, 1234567800L, "12 345 678", "1 234 567 800 pts", "12 345 678 hexagones, 1 234 567 800 points")]
        public void Un_score_recu_separe_ses_milliers_et_se_lit_en_toutes_lettres(int tuiles, long points, string lesTuiles, string lesPoints, string lecture)
        {
            var affiche = ScoreAffiche.Lire(Textes.Fr, new Score(tuiles, points));

            Assert.That((Simple(affiche.Tuiles), Simple(affiche.Points), Simple(affiche.Lecture)), Is.EqualTo((lesTuiles, lesPoints, lecture)));
        }

        // Jamais 0 : ce serait une information fausse.
        [Test]
        public void Un_score_pas_encore_recu_n_est_pas_un_zero()
        {
            var affiche = ScoreAffiche.Lire(Textes.Fr, null);

            Assert.That((affiche.Tuiles, Simple(affiche.Points), affiche.Lecture), Is.EqualTo(("—", "— pts", "Score pas encore reçu")));
        }

        // Un nombre coupé en deux lignes se lirait comme deux nombres.
        [Test]
        public void Rien_de_ce_qui_s_affiche_ne_se_coupe()
        {
            var affiche = ScoreAffiche.Lire(Textes.Fr, Score.LePlusLarge);

            Assert.That(affiche.Tuiles + affiche.Points, Does.Not.Contain(" "));
        }
    }
}
