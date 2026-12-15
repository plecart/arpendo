using System.Collections.Generic;
using Arpendo.Domaine.Interface;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Interface
{
    /// <summary>
    /// La locale de test <c>fr-XA</c>. Sa règle est celle d'<c>allonger_arb.dart</c>, du socle
    /// Flutter retiré (lisible dans l'historique git), que reprend l'ADR client-07 : chaque texte
    /// encadré de <c>⟦</c> et <c>⟧</c>, suivi de ⌈0,3 × n⌉ fois <c>·</c>, n étant sa longueur en
    /// unités UTF-16. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au
    /// sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class LocaleAllongeeTests
    {
        static string Allonger(string texte) =>
            LocaleAllongee.Deriver(new Dictionary<string, string> { { "cle", texte } })["cle"];

        // Le texte vide, le plus court, l'arrondi au plafond (1,2 → 2), un multiple de 10 qui
        // tombe juste (3) et son suivant (3,3 → 4). Puis la longueur en unités UTF-16, comme
        // `String.length` en Dart : « a𝄞b » compte 4 unités (𝄞, U+1D11E, en prend deux) et reçoit
        // 2 points, quand ses 3 points de code n'en vaudraient qu'un.
        [TestCase("", "⟦⟧")]
        [TestCase("a", "⟦a·⟧")]
        [TestCase("abcd", "⟦abcd··⟧")]
        [TestCase("0123456789", "⟦0123456789···⟧")]
        [TestCase("0123456789a", "⟦0123456789a····⟧")]
        [TestCase("a𝄞b", "⟦a𝄞b··⟧")]
        public void Allonge_le_texte_de_30_pour_cent_arrondi_au_dessus_entre_ses_marqueurs(string texte, string attendu)
        {
            Assert.That(Allonger(texte), Is.EqualTo(attendu));
        }

        // Les paramètres d'un texte survivent à l'allongement : le texte allongé se compose comme
        // sa source, entre ses marqueurs et avant son remplissage. « {0} / {1} » compte 9 unités.
        [Test]
        public void Un_texte_a_parametres_allonge_se_compose_encore()
        {
            Assert.That(string.Format(Allonger("{0} / {1}"), 7, 16), Is.EqualTo("⟦7 / 16···⟧"));
        }

        [Test]
        public void La_table_allongee_garde_les_cles_de_la_source_sans_en_perdre_ni_en_ajouter()
        {
            Assert.That(Textes.Fr, Is.Not.Empty, "une table vide ne prouverait rien");

            // Des clés uniques des deux côtés : même ensemble, donc même compte.
            Assert.That(LocaleAllongee.Deriver(Textes.Fr).Keys, Is.EquivalentTo(Textes.Fr.Keys));
        }

        [Test]
        public void Chaque_texte_fr_allonge_est_le_texte_source_encadre_et_suivi_de_son_remplissage()
        {
            var allongee = LocaleAllongee.Deriver(Textes.Fr);
            Assert.That(Textes.Fr, Is.Not.Empty, "une table vide ne prouverait rien");

            foreach (var entree in Textes.Fr)
            {
                // ⌈0,3 × n⌉ calculé en entiers, sans le flottant de la règle sous test.
                var remplissage = new string('·', (3 * entree.Value.Length + 9) / 10);
                Assert.That(allongee[entree.Key], Is.EqualTo("⟦" + entree.Value + remplissage + "⟧"), entree.Key);
            }
        }
    }
}
