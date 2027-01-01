using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// Le mot à écrire d'une confirmation (spec UX §2.6 ; issue #191, décision 8) : la casse, les accents et
    /// les blancs du début et de la fin ne comptent pas, le reste si.
    /// </summary>
    public class MotAConfirmerTests
    {
        [TestCase("supprimer")]
        [TestCase("SUPPRIMER")]
        [TestCase("Supprimer")]
        [TestCase("  supprimer ")]
        [TestCase("supprimer\u00A0")]
        [TestCase("\tsupprimer\n")]
        // Accents composés, puis décomposés : la lettre et sa marque combinante.
        [TestCase("suppr\u00EEm\u00E9r")]
        [TestCase("suppri\u0302me\u0301r")]
        [TestCase("SUPPR\u0130MER")]
        public void Le_mot_s_ecrit_sans_souci_de_casse_d_accents_ni_de_blancs_autour(string saisie)
        {
            Assert.That(MotAConfirmer.Correspond(saisie, "supprimer"), Is.True);
        }

        // Les accents du mot attendu ne comptent pas non plus.
        [TestCase("DEFINITIVEMENT")]
        [TestCase("d\u00E9finitivement")]
        [TestCase("de\u0301finitivement")]
        public void Un_mot_attendu_accentue_s_ecrit_sans_son_accent(string saisie)
        {
            Assert.That(MotAConfirmer.Correspond(saisie, "d\u00E9finitivement"), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\u0301")]
        [TestCase("supprime")]
        [TestCase("supprimerr")]
        [TestCase("suppr imer")]
        [TestCase("supprimer !")]
        [TestCase("supprimer supprimer")]
        public void Toute_autre_saisie_est_refusee(string saisie)
        {
            Assert.That(MotAConfirmer.Correspond(saisie, "supprimer"), Is.False);
        }

        // Un emoji coupé en deux n'est pas de l'Unicode : string.Normalize lève. Hors d'un TestCase, dont les
        // chaînes passent en UTF-8 et perdraient cette moitié.
        [Test]
        public void Une_saisie_qui_n_est_pas_de_l_Unicode_est_refusee_sans_lever()
        {
            Assert.That(MotAConfirmer.Correspond("supprimer\uD83D", "supprimer"), Is.False);
        }

        // En turc, la minuscule de « I » n'est pas « i ».
        [Test, SetCulture("tr-TR")]
        public void La_langue_du_telephone_ne_change_rien()
        {
            Assert.That(MotAConfirmer.Correspond("SUPPRIMER", "supprimer"), Is.True);
        }
    }
}
