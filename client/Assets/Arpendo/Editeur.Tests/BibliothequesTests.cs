using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les DLL de H3 ne sont vues que du domaine (ADR client-11, « Décision », point 2) : leur « Auto Reference » est
    /// décoché dans leur <c>.meta</c>, et l'asmdef du domaine les nomme.
    /// </summary>
    public class BibliothequesTests
    {
        [TestCase("pocketken.H3.dll")]
        [TestCase("NetTopologySuite.dll")]
        public void Seul_le_domaine_reference_la_bibliotheque(string dll)
        {
            var assemblies = CompilationPipeline.GetAssemblies()
                .Where(assembly => assembly.compiledAssemblyReferences.Any(chemin => Path.GetFileName(chemin) == dll))
                .Select(assembly => assembly.name);

            Assert.That(assemblies, Is.EqualTo(new[] { "Arpendo.Domaine" }));
        }
    }
}
