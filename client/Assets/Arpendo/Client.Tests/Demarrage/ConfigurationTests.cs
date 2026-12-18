using Arpendo.Client.Demarrage;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Demarrage
{
    /// <summary>
    /// La configuration hors d'une build : la ressource n'existe que le temps de la build, et
    /// l'éditeur ne la trouve pas. Sa lecture après l'écriture de la build est éprouvée avec celle-ci
    /// (<c>ConfigurationDeBuildTests</c>, dans <c>Arpendo.Editeur.Tests</c>).
    /// </summary>
    public class ConfigurationTests
    {
        [Test]
        public void Sans_la_ressource_de_la_build_la_configuration_est_absente()
        {
            Assert.That(Configuration.Lire(), Is.Null);
        }
    }
}
