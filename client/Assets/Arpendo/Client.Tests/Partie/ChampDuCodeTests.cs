using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>
    /// Le champ du code de partie filtre à la frappe (spec UX §1.7) : majuscules forcées, tout
    /// caractère hors de l'alphabet ignoré sans message, le curseur recalé sur ce qui reste.
    /// </summary>
    public class ChampDuCodeTests
    {
        [Test]
        public void Le_champ_du_code_normalise_la_saisie()
        {
            var champ = new ChampDuCode();
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "k7m-p2q";

                Assert.That(champ.Saisie.value, Is.EqualTo("K7MP2Q"));
            }
        }

        // Le filtre coupe à six, pas la saisie brute : bornée à six, « K7M P2Q » collé perdrait son
        // « Q » avant le filtre (relecture de la PR #181, passe 2).
        [Test]
        public void La_saisie_brute_du_code_n_est_pas_bornee_avant_le_filtre()
        {
            Assert.That(new ChampDuCode().Saisie.maxLength, Is.EqualTo(ChampDuCode.SansLimite));
        }

        [Test]
        public void Un_caractere_hors_de_l_alphabet_est_ignore_sans_message()
        {
            var champ = new ChampDuCode();
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "B0";

                Assert.That(champ.Saisie.value, Is.Empty);
                Assert.That(champ.Message, Is.EqualTo(Textes.Fr["codeAide"]));
            }
        }

        // Le curseur garde sa place parmi les caractères retenus : un tiret avant lui part, une
        // lettre écartée aussi, et un curseur au-delà du texte revient à sa fin.
        [TestCase("k7m-p2", 4, 3)]
        [TestCase("k7m-p2", 6, 5)]
        [TestCase("K7BM", 3, 2)]
        [TestCase("K7", 0, 0)]
        [TestCase("K7", 9, 2)]
        public void Le_curseur_se_recale_sur_les_caracteres_retenus_avant_lui(string saisie, int curseur, int attendu)
        {
            Assert.That(ChampDuCode.CurseurApresNormalisation(saisie, curseur), Is.EqualTo(attendu));
        }
    }
}
