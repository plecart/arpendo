using System.Collections.Generic;
using System.Text.Json;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/code-partie.json</c>, appliquée à la normalisation du code de partie. Le
    /// serveur l'applique à la sienne et à sa génération (<c>api/tests/test_invitation.py</c> ; spec UX
    /// §1.7 : « La règle de génération et la vérification côté serveur portent le même alphabet ») :
    /// chaque code garde ses valeurs, et la table rougit chez celui qu'elle contredit (ADR client-03,
    /// « Décision », point 4).
    /// </summary>
    public class CodeDePartieContratTests
    {
        // Épinglé : sans lui, un cas retiré de la table passerait sans un mot.
        const int NombreDeCas = 24;

        static JsonElement Table() => Contrats.Lire("code-partie.json");

        static IEnumerable<TestCaseData> Cas() => Contrats.Cas("code-partie.json", valeur => valeur.GetString());

        [Test]
        public void La_table_porte_ses_cas_aux_noms_uniques_l_alphabet_et_la_longueur_du_domaine()
        {
            var table = Table();
            var noms = Contrats.Noms(table);

            Assert.That(noms.Count, Is.EqualTo(NombreDeCas));
            Assert.That(noms, Is.Unique);
            Assert.That(table.GetProperty("alphabet").GetString(), Is.EqualTo(CodeDePartie.Alphabet));
            Assert.That(table.GetProperty("longueur").GetInt32(), Is.EqualTo(CodeDePartie.Longueur));
        }

        // Un code généré dans l'alphabet de la table doit passer le filtre du champ : sinon, il
        // serait insaisissable (spec UX §1.7).
        [Test]
        public void Chaque_caractere_de_l_alphabet_de_la_table_est_garde_tel_quel()
        {
            var alphabet = Table().GetProperty("alphabet").GetString();
            Assert.That(alphabet, Is.Not.Empty, "un alphabet vide ne prouverait rien");

            foreach (var caractere in alphabet)
            {
                Assert.That(CodeDePartie.Normaliser(caractere.ToString()), Is.EqualTo(caractere.ToString()));
            }
        }

        [TestCaseSource(nameof(Cas))]
        public void La_normalisation_rend_la_sortie_du_cas(string entree, string sortie)
        {
            Assert.That(CodeDePartie.Normaliser(entree), Is.EqualTo(sortie));
        }
    }
}
