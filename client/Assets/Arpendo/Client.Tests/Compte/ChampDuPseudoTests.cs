using Arpendo.Client.Compte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// Le champ du pseudo (spec UX §4.1) : ce qu'il signale de la saisie. Le verdict est à
    /// <c>ChoixDuPseudo</c>.
    /// </summary>
    public class ChampDuPseudoTests
    {
        // La valeur retenue au banc (issue #158, décision 7), que les écrans reprennent avec le champ.
        [Test]
        public void Le_champ_masque_la_barre_de_saisie_native()
        {
            Assert.That(new ChampDuPseudo(Textes.Fr).Saisie.hideMobileInput, Is.True);
        }

        [Test]
        public void Une_frappe_se_signale_un_texte_remis_non()
        {
            var champ = new ChampDuPseudo(Textes.Fr);
            var frappes = 0;
            champ.Frappe += () => frappes++;
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "Alexandre";
                Assert.That((frappes, champ.Valeur), Is.EqualTo((1, "Alexandre")));

                champ.Valeur = "Alex";
                Assert.That((frappes, champ.Saisie.value), Is.EqualTo((1, "Alex")));
            }
        }

        // Resté au clavier logiciel, l'ancien texte reviendrait dans la saisie au dixième de seconde suivant.
        [Test]
        public void Un_texte_remis_l_est_aussi_au_clavier()
        {
            var clavier = "Alexi";
            var champ = new ChampDuPseudo(Textes.Fr) { Saisie = { EcrireAuClavier = texte => clavier = texte } };
            champ.Valeur = "Alex";
            Assert.That((champ.Valeur, clavier), Is.EqualTo(("Alex", "Alex")));
        }
    }
}
