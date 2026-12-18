using System;
using Arpendo.Domaine.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Le format du pseudo : de 3 à 16 caractères, <c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, tiret et
    /// souligné, ASCII seul — la contrainte <c>CHECK</c> de l'ADR backend-10. La table
    /// <c>contrats/pseudo.json</c> en reprend les cas que lit aussi le serveur ; ceux-ci tiennent en
    /// plus l'élément fautif, que la table ne porte pas. Ce fichier tourne par <c>dotnet test</c> et
    /// en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class PseudoTests
    {
        // Les deux longueurs bornes, deux pseudos ordinaires, puis la première et la dernière lettre
        // de chaque plage, avec le tiret et le souligné.
        [TestCase("abc")]
        [TestCase("abcdefghijklmnop")]
        [TestCase("Alex_42")]
        [TestCase("a-b_c")]
        [TestCase("AZaz09-_")]
        public void Un_pseudo_au_format_est_valide(string pseudo)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(NatureDuVerdict.Valide));
            Assert.That(verdict.ElementFautif, Is.Null);
        }

        [TestCase("", NatureDuVerdict.TropCourt)]
        [TestCase("a", NatureDuVerdict.TropCourt)]
        [TestCase("ab", NatureDuVerdict.TropCourt)]
        [TestCase("abcdefghijklmnopq", NatureDuVerdict.TropLong)]
        [TestCase("abcdefghijklmnopqrstuvwxyz0123456789", NatureDuVerdict.TropLong)]
        public void Un_pseudo_du_jeu_hors_des_longueurs_est_trop_court_ou_trop_long(string pseudo, NatureDuVerdict nature)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(nature));
            Assert.That(verdict.ElementFautif, Is.Null);
        }

        // Les caractères hors de l'ASCII s'écrivent en échappements : « É » d'« Élodie », « é » et
        // « è » précomposés ; « e » suivi de l'accent combinant U+0301, un « é » décomposé, qui sort
        // entier ; le chiffre trois arabe-indien (U+0663) ; le « a » pleine chasse (U+FF41) ; l'emoji
        // U+1F600, hors du plan multilingue de base, deux unités UTF-16, qui sort entier aussi. De
        // deux éléments fautifs, le premier sort. Un caractère hors du jeu l'emporte sur la
        // longueur, en deçà de 3 comme au-delà de 16. Puis le caractère qui précède et celui qui
        // suit chacune des trois plages : « [A-z] » laisserait passer « [ » et « ` ».
        [TestCase("\u00C9lodie", "\u00C9")]
        [TestCase("a\u00E9\u00E8", "\u00E9")]
        [TestCase("a\u00E9", "\u00E9")]
        [TestCase("abcdefghijklmnop\u00E9", "\u00E9")]
        [TestCase("Rene\u0301", "e\u0301")]
        [TestCase("abc\n", "\n")]
        [TestCase("abc\u0663", "\u0663")]
        [TestCase("\uFF41bc", "\uFF41")]
        [TestCase("ab c", " ")]
        [TestCase("abc\U0001F600", "\U0001F600")]
        [TestCase("ab@", "@")]
        [TestCase("ab[", "[")]
        [TestCase("ab`", "`")]
        [TestCase("ab{", "{")]
        [TestCase("ab/", "/")]
        [TestCase("ab:", ":")]
        public void Un_pseudo_hors_du_jeu_rend_son_premier_element_fautif(string pseudo, string element)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(NatureDuVerdict.HorsDuJeu));
            Assert.That(verdict.ElementFautif, Is.EqualTo(element));
        }

        // Deux séquences que .NET 10 et le Mono d'Unity segmentent autrement (remarques de
        // VerdictDuPseudo.ElementFautif) : « \r\n », et une famille de trois emojis liés par U+200D
        // (ZWJ). L'élément fautif est la séquence entière, ou son premier élément sous Mono.
        [TestCase("abc\r\n", "\r\n", "\r")]
        [TestCase("abc\U0001F468\u200D\U0001F469\u200D\U0001F467", "\U0001F468\u200D\U0001F469\u200D\U0001F467", "\U0001F468")]
        public void Une_sequence_hors_du_jeu_sort_entiere_ou_par_son_premier_element_selon_l_execution(string pseudo, string entiere, string premier)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(NatureDuVerdict.HorsDuJeu));
            Assert.That(verdict.ElementFautif, Is.EqualTo(entiere).Or.EqualTo(premier));
        }

        // Sans glyphe visible, l'élément fautif ne peut pas s'afficher dans « Pas de … dans un
        // pseudo. ». Au moins un cas par catégorie Unicode : Zs (espace, espace insécable U+00A0),
        // Zl (U+2028), Zp (U+2029), Cc (tabulation, saut de ligne, « \r\n »), Cf (U+200B, et
        // U+E0001, hors du plan de base : deux unités UTF-16 à franchir d'un pas).
        [TestCase("Jean Pierre")]
        [TestCase("ab\u00A0c")]
        [TestCase("ab\u2028c")]
        [TestCase("ab\u2029c")]
        [TestCase("ab\tc")]
        [TestCase("abc\n")]
        [TestCase("abc\r\n")]
        [TestCase("ab\u200Bc")]
        [TestCase("\U000E0001ab")]
        public void Un_element_fautif_sans_glyphe_est_invisible(string pseudo)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(NatureDuVerdict.HorsDuJeu));
            Assert.That(verdict.ElementFautifVisible, Is.False);
        }

        // Un glyphe visible, même seul : l'accent combinant U+0301 en tête, sans lettre qui le porte.
        [TestCase("a\u00E9")]
        [TestCase("Rene\u0301")]
        [TestCase("\u0301ab")]
        [TestCase("abc\U0001F600")]
        [TestCase("abc\U0001F468\u200D\U0001F469\u200D\U0001F467")]
        [TestCase("ab@")]
        public void Un_element_fautif_a_glyphe_est_visible(string pseudo)
        {
            var verdict = Pseudo.Valider(pseudo);

            Assert.That(verdict.Nature, Is.EqualTo(NatureDuVerdict.HorsDuJeu));
            Assert.That(verdict.ElementFautifVisible, Is.True);
        }

        [TestCase("Alex_42")]
        [TestCase("ab")]
        public void Un_verdict_sans_element_fautif_n_a_rien_de_visible(string pseudo)
        {
            Assert.That(Pseudo.Valider(pseudo).ElementFautifVisible, Is.False);
        }

        [Test]
        public void Le_verdict_attend_400_ms_d_inactivite_de_frappe()
        {
            Assert.That(Pseudo.InactiviteDeFrappeMs, Is.EqualTo(400));
        }

        [Test]
        public void Un_pseudo_null_leve()
        {
            Assert.Throws<ArgumentNullException>(() => Pseudo.Valider(null));
        }
    }
}
