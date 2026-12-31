using System;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// La normalisation du code de partie : majuscules, tout caractère hors de l'alphabet de la spec
    /// UX §1.7 ignoré, coupe à 6. La table <c>contrats/code-partie.json</c> en reprend les cas avec
    /// l'alphabet et la longueur. Puis le code cherché dans un texte collé. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en
    /// tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class CodeDePartieTests
    {
        // Les 28 caractères de l'alphabet, écrits ici en littéraux, par tranches de 6 au plus.
        [TestCase("ACDEFH")]
        [TestCase("JKLMNP")]
        [TestCase("QRTUVW")]
        [TestCase("XY2345")]
        [TestCase("6789")]
        public void Chaque_caractere_de_l_alphabet_est_garde_tel_quel(string code)
        {
            Assert.That(CodeDePartie.Normaliser(code), Is.EqualTo(code));
        }

        [TestCase("acdefh", "ACDEFH")]
        [TestCase("jklmnp", "JKLMNP")]
        [TestCase("qrtuvw", "QRTUVW")]
        [TestCase("xy", "XY")]
        [TestCase("k7m-p2q", "K7MP2Q")]
        public void Les_minuscules_passent_en_majuscules(string saisie, string code)
        {
            Assert.That(CodeDePartie.Normaliser(saisie), Is.EqualTo(code));
        }

        // Lettres et chiffres mêlés, puis chaque caractère écarté par la spec UX §1.7, en capitale, et ses
        // lettres en minuscule. Hors de l'ASCII : « é » précomposé ; « e » suivi de l'accent
        // combinant U+0301, dont seul l'accent part ; le « M » pleine chasse (U+FF2D) ; le chiffre
        // trois arabe-indien (U+0663) ; la ligature « fi » (U+FB01), sans majuscule simple. Puis
        // les espaces, la tabulation et le saut de ligne d'un code collé.
        [TestCase("abc010", "AC")]
        [TestCase("AOC", "AC")]
        [TestCase("AIC", "AC")]
        [TestCase("A0C", "AC")]
        [TestCase("A1C", "AC")]
        [TestCase("ASC", "AC")]
        [TestCase("ABC", "AC")]
        [TestCase("AZC", "AC")]
        [TestCase("AGC", "AC")]
        [TestCase("aoisbzgc", "AC")]
        [TestCase("c\u00E97", "C7")]
        [TestCase("ce\u03017", "CE7")]
        [TestCase("K\uFF2D7", "K7")]
        [TestCase("K\u06637", "K7")]
        [TestCase("K\uFB017", "K7")]
        [TestCase(" K7M P2Q ", "K7MP2Q")]
        [TestCase("K7M\tP2Q\n", "K7MP2Q")]
        public void Tout_caractere_hors_de_l_alphabet_est_ignore(string saisie, string code)
        {
            Assert.That(CodeDePartie.Normaliser(saisie), Is.EqualTo(code));
        }

        // La coupe se fait après le filtre : un caractère ignoré ne compte pas dans les 6.
        [TestCase("", "")]
        [TestCase("K7MP2", "K7MP2")]
        [TestCase("ACDEFHJ", "ACDEFH")]
        [TestCase("A-C-D-E-F-H-J", "ACDEFH")]
        [TestCase("K7MP2QACDEFH", "K7MP2Q")]
        public void Le_code_est_coupe_a_6_caracteres_apres_le_filtre(string saisie, string code)
        {
            Assert.That(CodeDePartie.Normaliser(saisie), Is.EqualTo(code));
        }

        [Test]
        public void Une_saisie_null_leve()
        {
            Assert.Throws<ArgumentNullException>(() => CodeDePartie.Normaliser(null));
        }

        // Un code complet refuse la frappe qui l'allongerait : le caractère inséré part, le code
        // reste entier (décision du mainteneur, 18 décembre 2026, mesure du banc). Tout autre
        // changement passe par Normaliser : une saisie incomplète, un collage qui remplace le code,
        // un effacement.
        [TestCase("K7MP2Q", "K7XMP2Q", "K7MP2Q")]
        [TestCase("K7MP2Q", "XK7MP2Q", "K7MP2Q")]
        [TestCase("K7MP2Q", "K7MP2QX", "K7MP2Q")]
        [TestCase("K7MP2Q", "K7MxP2Q", "K7MP2Q")]
        [TestCase("K7MP2Q", "K7M-P2Q", "K7MP2Q")]
        [TestCase("K7MP2", "K7XMP2", "K7XMP2")]
        [TestCase("K7MP2", "K7MP2ACD", "K7MP2A")]
        [TestCase("K7MP2Q", "ACDEFHJ", "ACDEFH")]
        [TestCase("K7MP2Q", "K7MACDE", "K7MACD")]
        [TestCase("K7MP2Q", "K7MP2", "K7MP2")]
        [TestCase("", "k7m p2q", "K7MP2Q")]
        public void Saisir_rend_le_code_apres_une_frappe(string precedent, string saisie, string attendu)
        {
            Assert.That(CodeDePartie.Saisir(precedent, saisie), Is.EqualTo(attendu));
        }

        // Le filtre sans coupe, que le champ lit pour replacer son curseur après un refus.
        [TestCase("k7m-p2qx", "K7MP2QX")]
        [TestCase("B01", "")]
        public void Filtrer_garde_les_caracteres_de_l_alphabet_sans_couper(string saisie, string attendu)
        {
            Assert.That(CodeDePartie.Filtrer(saisie), Is.EqualTo(attendu));
        }

        [Test]
        public void Saisir_refuse_null()
        {
            Assert.Throws<ArgumentNullException>(() => CodeDePartie.Saisir(null, "A"));
            Assert.Throws<ArgumentNullException>(() => CodeDePartie.Saisir("A", null));
            Assert.Throws<ArgumentNullException>(() => CodeDePartie.Filtrer(null));
        }

        // Le texte entier, ses blancs et ses tirets mis à part : insécables (U+00A0, U+202F), saut de ligne,
        // trait d'union insécable (U+2011), demi-cadratin, cadratin.
        [TestCase("K7MQ4P")]
        [TestCase("k7mq4p")]
        [TestCase("k7m-q4p")]
        [TestCase("K7M Q4P")]
        [TestCase(" K7MQ4P\r\n")]
        [TestCase("K7M\u00A0Q4P")]
        [TestCase("K7M\u202FQ4P")]
        [TestCase("K7M\u2011Q4P")]
        [TestCase("K7M \u2013 Q4P")]
        [TestCase("K-7-M-Q-4-P\u2014")]
        public void Un_code_seul_se_trouve_quels_que_soient_sa_casse_ses_blancs_et_ses_tirets(string texte)
        {
            Assert.That(CodeDePartie.Trouver(texte), Is.EqualTo("K7MQ4P"));
        }

        // Sinon, le premier mot de six caractères de l'alphabet, en majuscules. Le premier cas est le message de
        // partage de la spec UX §7.4, entier.
        [TestCase("Rejoins ma partie sur Arpendo, le code est K7MQ4P.\nArpendo, c'est un jeu de territoire : tu colores les hexagones où tu marches.\nhttps://play.google.com/store/apps/details?id=com.arpendo", "K7MQ4P")]
        [TestCase("« K7MQ4P »", "K7MQ4P")]
        [TestCase("*K7MQ4P*", "K7MQ4P")]
        [TestCase("code:K7MQ4P", "K7MQ4P")]
        [TestCase("K7MQ4P ou ACDEFH", "K7MQ4P")]
        [TestCase("K7MQ4PX puis ACDEFH", "ACDEFH")]
        public void Dans_un_message_le_premier_mot_qui_est_un_code_se_trouve(string texte, string code)
        {
            Assert.That(CodeDePartie.Trouver(texte), Is.EqualTo(code));
        }

        // Rien ne se filtre : ni la ponctuation, ni une lettre hors de l'alphabet, ni ce qui dépasse six. Une
        // minuscule n'est un code que seule ; une lettre accentuée ou d'un autre alphabet allonge le mot.
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" - ")]
        [TestCase("Rejoins ma partie sur Arpendo")]
        [TestCase("K7MQ4")]
        [TestCase("K7MQ4PX")]
        [TestCase("K7M.Q4P")]
        [TestCase("K7MQ4O")]
        [TestCase("K7MQ4PO")]
        [TestCase("k7mq4p.")]
        [TestCase("le code est k7mq4p")]
        [TestCase("le code est K7M Q4P")]
        [TestCase("ÉK7MQ4P !")]
        [TestCase("K7MQ4P\u0663 !")]
        public void Un_texte_sans_code_ne_rend_rien(string texte)
        {
            Assert.That(CodeDePartie.Trouver(texte), Is.Null);
        }
    }
}
