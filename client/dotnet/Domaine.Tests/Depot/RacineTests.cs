using System;
using System.IO;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La racine du dépôt, que les tests de ce dossier trouvent par remontée depuis leur assembly.
    /// </summary>
    public class RacineTests
    {
        [Test]
        public void Trouve_la_racine_du_depot_en_remontant_depuis_l_assembly_de_test()
        {
            Assert.That(File.Exists(Racine.Chemin("client", "dotnet", "global.json")), Is.True);
            Assert.That(Directory.Exists(Racine.Chemin("contrats")), Is.True);
        }

        [Test]
        public void Trouve_la_racine_quel_que_soit_le_repertoire_courant()
        {
            var courant = Environment.CurrentDirectory;
            Environment.CurrentDirectory = Path.GetPathRoot(courant);
            try
            {
                Assert.That(File.Exists(Racine.Chemin("client", "dotnet", "global.json")), Is.True);
            }
            finally
            {
                Environment.CurrentDirectory = courant;
            }
        }

        // Un dossier qui n'en porte qu'un des deux n'est pas la racine, et aucun de ses parents ne
        // l'est : le dossier temporaire n'est pas dans le dépôt.
        [TestCase("client")]
        [TestCase("contrats")]
        public void Refuse_un_dossier_qui_ne_porte_pas_contrats_et_client(string seul)
        {
            var dossier = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(dossier, seul));
            try
            {
                Assert.Throws<DirectoryNotFoundException>(() => Racine.Trouver(dossier));
            }
            finally
            {
                Directory.Delete(dossier, true);
            }
        }
    }
}
