using System.Reflection;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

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
            var champ = new ChampDuCode(Textes.Fr);
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "k7m-p2q";

                Assert.That(champ.Saisie.value, Is.EqualTo("K7MP2Q"));
            }
        }

        // Le relevé d'un clavier qui contient encore la frappe brute : y écrire remplace tout son texte, et perd une lettre
        // tapée depuis. Dans l'éditeur, un clavier n'a pas de contrepartie native (sources d'Unity 6000.3,
        // TouchScreenKeyboard) : lire ou écrire son texte ou sa sélection lève une exception.
        [TestCase("LD")]
        [TestCase("ld")]
        [TestCase("l-d")]
        public void Un_code_filtre_ne_s_ecrit_pas_aussitot_au_clavier(string frappe)
        {
            var champ = new ChampDuCode(Textes.Fr);
            using (new PanneauDeTest(champ))
            {
                var clavier = new TouchScreenKeyboard(frappe, TouchScreenKeyboardType.ASCIICapable, false, false, false, false, "", 0);
                var texte = champ.Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();
                typeof(TextElement).GetField("m_TouchScreenKeyboard", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(texte, clavier);
                Assert.That(champ.Saisie.touchScreenKeyboard, Is.SameAs(clavier));
                champ.Saisie.LireLeClavier = () => frappe;

                champ.Saisie.value = frappe;

                Assert.That(champ.Code, Is.EqualTo("LD"));
            }
        }

        // Le clavier garde « ld » : chaque relevé le rend au champ.
        [Test]
        public void Un_releve_du_meme_texte_ne_leve_pas_de_nouveau_changement()
        {
            var champ = new ChampDuCode(Textes.Fr);
            var (changements, frappes) = (0, 0);
            champ.Saisie.RegisterValueChangedCallback(_ => changements++);
            champ.Frappe += () => frappes++;
            using (new PanneauDeTest(champ))
            {
                for (var releve = 0; releve < 3; releve++)
                    champ.Saisie.value = "ld";

                Assert.That((champ.Code, changements, frappes), Is.EqualTo(("LD", 1, 1)));
            }
        }

        // Resté au clavier logiciel, l'ancien texte reviendrait dans la saisie au dixième de seconde suivant. Une
        // majuscule, elle, n'a pas à s'y écrire : le filtre se rejoue.
        [Test]
        public void Un_code_remis_l_est_aussi_au_clavier_une_majuscule_non()
        {
            var clavier = "k7mp2";
            var champ = new ChampDuCode(Textes.Fr) { Saisie = { EcrireAuClavier = texte => clavier = texte } };
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "k7mp2";
                Assert.That((champ.Code, clavier), Is.EqualTo(("K7MP2", "k7mp2")));

                champ.Code = "K7M";
                Assert.That((champ.Code, clavier), Is.EqualTo(("K7M", "K7M")));
            }
        }

        // Collé, le code ne se dit que par la valeur du champ : aucune frappe ne l'a changée.
        [Test]
        public void Un_code_remis_se_lit_aussitot_au_lecteur_d_ecran()
        {
            var (champ, hierarchie) = (new ChampDuCode(Textes.Fr), new AccessibilityHierarchy());
            champ.AjouterA(hierarchie);
            using (new PanneauDeTest(champ))
            {
                champ.Code = "K7MP2Q";
                Assert.That(hierarchie.rootNodes[0].value, Is.EqualTo("K7MP2Q"));
            }
        }

        // La valeur retenue au banc (issue #158, décision 7), que les écrans reprennent avec le champ.
        [Test]
        public void Le_champ_masque_la_barre_de_saisie_native()
        {
            Assert.That(new ChampDuCode(Textes.Fr).Saisie.hideMobileInput, Is.True);
        }

        // Le filtre coupe à six, pas la saisie brute : bornée à six, « K7M P2Q » collé perdrait son
        // « Q » avant le filtre (relecture de la PR #181, passe 2).
        [Test]
        public void La_saisie_brute_du_code_n_est_pas_bornee_avant_le_filtre()
        {
            Assert.That(new ChampDuCode(Textes.Fr).Saisie.maxLength, Is.EqualTo(ChampDuCode.SansLimite));
        }

        [Test]
        public void Un_caractere_hors_de_l_alphabet_est_ignore_sans_message()
        {
            var champ = new ChampDuCode(Textes.Fr);
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "B0";

                Assert.That(champ.Saisie.value, Is.Empty);
                Assert.That(champ.Message, Is.Empty);
            }
        }

        // Un code complet refuse la frappe qui l'allongerait (CodeDePartie.Saisir) : le champ garde
        // le code entier, et le curseur la place qu'il avait avant la frappe.
        [Test]
        public void Une_frappe_dans_un_code_complet_est_refusee()
        {
            var champ = new ChampDuCode(Textes.Fr);
            using (new PanneauDeTest(champ))
            {
                champ.Saisie.value = "K7MP2Q";
                champ.Saisie.value = "K7XMP2Q";

                Assert.That(champ.Saisie.value, Is.EqualTo("K7MP2Q"));
            }
        }

        [TestCase("K7XMP2Q", 3, "K7MP2Q", 2)]
        [TestCase("K7MP2QX", 7, "K7MP2Q", 6)]
        [TestCase("XK7MP2Q", 1, "K7MP2Q", 0)]
        [TestCase("K7MxP2Q", 4, "K7MP2Q", 3)]
        public void Le_curseur_reprend_sa_place_apres_un_refus(string saisie, int curseur, string precedent, int attendu)
        {
            Assert.That(ChampDuCode.CurseurApresRefus(saisie, curseur, precedent), Is.EqualTo(attendu));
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
