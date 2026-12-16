using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/pont.json</c>, appliquée aux constantes du domaine. <c>Capture</c> l'applique
    /// aux siennes (<c>PontContratTest.kt</c>, dans <c>Capture.androidlib/src/test/</c>) : un nom
    /// renommé ou retiré d'un seul côté rougit (ADR client-06, « Décision », point 4).
    /// </summary>
    public class PontContratTests
    {
        // Épinglé : un nom retiré des deux côtés passerait sans lui.
        const int NombreDIssues = 12;

        [Test]
        public void Les_issues_du_pont_sont_celles_du_domaine()
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Racine.Chemin("contrats", "pont.json")));
            var issues = document.RootElement.GetProperty("issues").EnumerateArray().Select(issue => issue.GetString()).ToList();

            Assert.That(issues.Count, Is.EqualTo(NombreDIssues));
            Assert.That(issues, Is.EquivalentTo(Enum.GetNames(typeof(IssueDEchange))));
        }
    }
}
