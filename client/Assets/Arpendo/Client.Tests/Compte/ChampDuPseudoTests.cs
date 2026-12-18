using Arpendo.Client.Compte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// Le message du champ du pseudo (spec UX §4.1, « États du champ ») : l'aide pendant la frappe,
    /// le verdict de format une fois la frappe arrêtée. <see cref="ChampDuPseudo.RendreLeVerdict"/>
    /// tient lieu des 400 ms sans frappe, que le planificateur du panneau compte.
    /// </summary>
    public class ChampDuPseudoTests
    {
        // La valeur retenue au banc (issue #158, décision 7), que les écrans reprennent avec le champ.
        [Test]
        public void Le_champ_masque_la_barre_de_saisie_native()
        {
            Assert.That(new ChampDuPseudo().Saisie.hideMobileInput, Is.True);
        }

        [Test]
        public void Vide_le_champ_du_pseudo_affiche_l_aide()
        {
            Assert.That(new ChampDuPseudo().Message, Is.EqualTo(Textes.Fr["pseudoAide"]));
        }

        [Test]
        public void Un_element_hors_du_jeu_ne_s_affiche_qu_une_fois_la_frappe_arretee()
        {
            var champ = new ChampDuPseudo();
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "aé";
                Assert.That(champ.Message, Is.EqualTo(Textes.Fr["pseudoAide"]), "pendant la frappe");

                champ.RendreLeVerdict();
                Assert.That(champ.Message, Is.EqualTo("Pas de é dans un pseudo."), "frappe arrêtée");
            }
        }

        [Test]
        public void Un_espace_fautif_se_dit_sans_s_afficher()
        {
            var champ = new ChampDuPseudo();
            champ.Saisie.value = "Jean Pierre";

            champ.RendreLeVerdict();

            Assert.That(champ.Message, Is.EqualTo(Textes.Fr["pseudoEspace"]));
        }
    }
}
