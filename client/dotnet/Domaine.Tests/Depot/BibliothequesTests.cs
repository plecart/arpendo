using System.IO;
using System.Reflection;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// Les bibliothèques que charge <c>dotnet test</c>, venues de NuGet, contre celles du dépôt, que charge Unity
    /// (ADR client-10, « Décision », point 4) : les tests du domaine ne prouvent quelque chose du jeu que si ce sont les
    /// mêmes fichiers.
    /// </summary>
    public class BibliothequesTests
    {
        [TestCase("pocketken.H3")]
        [TestCase("NetTopologySuite")]
        public void La_bibliotheque_chargee_est_celle_du_depot_octet_pour_octet(string nom)
        {
            var chargee = Assembly.Load(nom).Location;
            var duDepot = Racine.Chemin("client", "Assets", "Plugins", "H3", nom + ".dll");

            Assert.That(File.ReadAllBytes(chargee), Is.EqualTo(File.ReadAllBytes(duDepot)), chargee);
        }
    }
}
