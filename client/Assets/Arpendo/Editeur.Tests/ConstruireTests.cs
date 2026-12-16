using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les deux refus de la build (ADR client-02, décision 4.11), le cas où elle part, et la garde
    /// qui les joue pour toute build du joueur, lue sur les vraies entrées du projet ; les options
    /// des builds de release et de développement.
    /// </summary>
    public class ConstruireTests
    {
        [Test]
        public void Sans_le_symbole_Mapbox_la_build_est_refusee()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: false, jeton: null), Is.Not.Null.And.Contains("ARPENDO_MAPBOX"));
        }

        // Le jeton est nommé même sans le symbole : c'est lui qui finirait dans l'AAB.
        [TestCase(true)]
        [TestCase(false)]
        public void Avec_un_jeton_la_build_est_refusee_et_le_motif_nomme_son_chemin(bool symboleMapboxDefini)
        {
            const string jeton = "Assets/Carte/Resources/Mapbox/MapboxConfiguration.json";
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini, jeton), Is.Not.Null.And.Contains(jeton));
        }

        [Test]
        public void Avec_le_symbole_et_sans_jeton_la_build_part()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: true, jeton: null), Is.Null);
        }

        // La build de développement monte le banc de saisie (DEVELOPMENT_BUILD) ; celle de release
        // ne porte aucune option.
        [Test]
        public void La_build_de_developpement_porte_l_option_Development()
        {
            Assert.That(Construire.Options(developpement: true), Is.EqualTo(BuildOptions.Development));
        }

        [Test]
        public void La_build_de_release_ne_porte_aucune_option()
        {
            Assert.That(Construire.Options(developpement: false), Is.EqualTo(BuildOptions.None));
        }

        // Les formes sous lesquelles un jeton atteindrait l'AAB, par les deux voies de la garde.
        // Importé, le SDK le trouve par Resources.Load<TextAsset>("Mapbox/MapboxConfiguration") :
        // ce nom sous tout dossier Resources/ d'Assets, à toute profondeur, avec chacune des dix
        // extensions de TextAsset (manuel d'Unity 6000.3, « Text assets »). Pas encore importé, il
        // est sur le disque au chemin où le SDK l'écrit par File.WriteAllText (« Mapbox > Token
        // Configuration », MapboxContext.SetTelemetryCollectionState). Le jeton du mainteneur, s'il
        // est là, ne change pas le verdict : le fichier n'est créé que s'il manque.
        [TestCase("Assets/Resources/Mapbox/MapboxConfiguration.txt", false)]
        [TestCase("Assets/Resources/Mapbox/MapboxConfiguration.txt", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.bytes", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.csv", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.fnt", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.htm", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.html", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.json", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.md", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.xml", true)]
        [TestCase("Assets/Carte/Resources/Mapbox/MapboxConfiguration.yaml", true)]
        [TestCase("Assets/EssaiDeLaGarde/Profond/Resources/Mapbox/MapboxConfiguration.txt", true)]
        public void Un_jeton_dans_le_projet_fait_refuser_toute_build(string jeton, bool importe)
        {
            var cree = PoserSIlManque(jeton, importe);
            try
            {
                Assert.That(MotifsDesRappels(), Has.Some.Contains("MapboxConfiguration"));
            }
            finally
            {
                Retirer(cree);
            }
        }

        // Les motifs de refus des rappels de pré-build d'Arpendo.Editeur, cherchés par leur interface
        // dans le TypeCache : sans eux, une build lancée hors de Construire.Aab() partirait sans les
        // refus.
        static string[] MotifsDesRappels() =>
            TypeCache.GetTypesDerivedFrom<IPreprocessBuildWithReport>()
                .Where(type => type.Assembly == typeof(Construire).Assembly)
                .Select(type => MotifDuRefus((IPreprocessBuildWithReport)Activator.CreateInstance(type, nonPublic: true)))
                .Where(motif => motif != null)
                .ToArray();

        static string MotifDuRefus(IPreprocessBuildWithReport rappel)
        {
            try
            {
                rappel.OnPreprocessBuild(null);
                return null;
            }
            catch (BuildFailedException refus)
            {
                return refus.Message;
            }
        }

        // Écrit le fichier vide et ses dossiers manquants, puis les importe si demandé. Rend le plus
        // haut chemin créé, dossier ou fichier, que Retirer supprime ; null si le fichier existait.
        static string PoserSIlManque(string fichier, bool importer)
        {
            if (File.Exists(fichier))
                return null;

            var premierCree = fichier;
            for (var dossier = Parent(fichier); !Directory.Exists(dossier); dossier = Parent(dossier))
                premierCree = dossier;
            Directory.CreateDirectory(Parent(fichier));
            File.WriteAllText(fichier, string.Empty);
            if (importer)
                AssetDatabase.ImportAsset(premierCree, ImportAssetOptions.ImportRecursive);
            return premierCree;
        }

        // Supprime ce que PoserSIlManque a créé, et le .meta qu'un import lui a donné : par
        // l'AssetDatabase s'il est importé, sur le disque sinon.
        static void Retirer(string cree)
        {
            if (cree == null || AssetDatabase.DeleteAsset(cree))
                return;
            FileUtil.DeleteFileOrDirectory(cree);
            FileUtil.DeleteFileOrDirectory(cree + ".meta");
        }

        static string Parent(string chemin) => chemin.Substring(0, chemin.LastIndexOf('/'));
    }
}
