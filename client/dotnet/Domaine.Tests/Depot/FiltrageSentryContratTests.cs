using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Arpendo.Domaine.Rapports;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/filtrage-sentry.json</c>, appliquée au filtrage du domaine. Le serveur
    /// l'applique à <c>scrub</c> (<c>api/tests/test_sentry.py</c>) : chaque code garde ses valeurs, et
    /// la table rougit chez celui qu'elle contredit (ADR client-03, « Décision », point 4). Elle
    /// couvre chaque atome des motifs de chaque côté de son seuil ; le dénombrement est à
    /// <c>test_scrub_rend_la_sortie_de_chaque_cas_de_la_table</c>.
    /// </summary>
    public class FiltrageSentryContratTests
    {
        // Épinglé : sans lui, un cas retiré de la table passerait sans un mot.
        const int NombreDeCas = 51;

        static JsonElement Table()
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Racine.Chemin("contrats", "filtrage-sentry.json")));
            return document.RootElement.Clone();
        }

        // L'arbre neutre du filtrage, lu comme `json` le lit en Python : un nombre sans point ni
        // exposant est un entier, tout autre un flottant.
        static object Arbre(JsonElement element) => element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject().ToDictionary(propriete => propriete.Name, propriete => Arbre(propriete.Value)),
            JsonValueKind.Array => element.EnumerateArray().Select(Arbre).ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number when element.GetRawText().IndexOfAny(new[] { '.', 'e', 'E' }) < 0 => element.GetInt64(),
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => throw new JsonException($"valeur JSON inattendue : {element.ValueKind}"),
        };

        static IEnumerable<TestCaseData> Cas() =>
            Table().GetProperty("cas").EnumerateArray().Select(cas =>
                new TestCaseData(Arbre(cas.GetProperty("entree")), Arbre(cas.GetProperty("sortie")))
                    .SetName(cas.GetProperty("nom").GetString()));

        [Test]
        public void La_table_porte_ses_cas_aux_noms_uniques_et_le_marqueur_du_domaine()
        {
            var table = Table();
            var noms = table.GetProperty("cas").EnumerateArray().Select(cas => cas.GetProperty("nom").GetString()).ToList();

            Assert.That(noms.Count, Is.EqualTo(NombreDeCas));
            Assert.That(noms, Is.Unique);
            Assert.That(table.GetProperty("marqueur").GetString(), Is.EqualTo(FiltrageSentry.Marqueur));
        }

        [TestCaseSource(nameof(Cas))]
        public void Le_filtrage_rend_la_sortie_du_cas(object entree, object sortie)
        {
            Assert.That(FiltrageSentry.Assainir((IDictionary)entree), Is.EqualTo(sortie));
        }
    }
}
