using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Le <c>minSdk</c> et le <c>compileSdk</c> de chaque bibliothèque Android du projet, un dossier
    /// <c>.androidlib</c> sous <c>Assets/Plugins/Android/</c>, contre les réglages du joueur que pose
    /// <c>Reglages.Appliquer()</c>, lus dans l'état du projet (ADR client-06, décision 4). Unity les
    /// construit dans l'export du joueur : un écart ne se verrait qu'à la build, ou sur le téléphone.
    /// Les dossiers sont trouvés, jamais listés : une bibliothèque ajoutée entre dans le test sans
    /// qu'on le retouche.
    /// </summary>
    public class AndroidlibTests
    {
        const string DossierDesPlugins = "Assets/Plugins/Android";

        [Test]
        public void Chaque_androidlib_vise_les_niveaux_d_API_du_joueur()
        {
            var dossiers = Directory.GetDirectories(DossierDesPlugins, "*.androidlib");
            Assert.That(dossiers, Is.Not.Empty, $"aucun dossier .androidlib sous {DossierDesPlugins}");

            // Unity compile l'export au niveau d'API cible du joueur : « Unity sets the APIVERSION
            // and TARGETSDK to the same value » (manuel d'Unity 6000.3, « Gradle template
            // variables »).
            var duJoueur = ((int)PlayerSettings.Android.minSdkVersion, (int)PlayerSettings.Android.targetSdkVersion);
            foreach (var dossier in dossiers)
            {
                var gradle = File.ReadAllText(Path.Combine(dossier, "build.gradle"));
                Assert.That((Reglage(gradle, "minSdk"), Reglage(gradle, "compileSdk")), Is.EqualTo(duJoueur), Path.GetFileName(dossier));
            }
        }

        [TestCase("minSdk 26", ExpectedResult = 26)]
        [TestCase("    minSdk = 26\r\n", ExpectedResult = 26)]
        [TestCase("minSdk 26 // minSdk 24", ExpectedResult = 26)]
        public int Un_reglage_se_lit_seul_sur_sa_ligne_avec_ou_sans_egal(string gradle) => Reglage(gradle, "minSdk");

        [TestCase("compileSdk 36", Description = "absent")]
        [TestCase("minSdkVersion 26", Description = "ancien nom")]
        [TestCase("minSdk = libs.versions.minSdk", Description = "valeur non littérale")]
        [TestCase("minSdk 26\nminSdk 24", Description = "deux fois")]
        [TestCase("minSdk 26\nminSdkPreview 'Baklava'", Description = "réglage voisin")]
        [TestCase("defaultConfig { minSdk 26 }", Description = "pas seul sur sa ligne")]
        public void Un_reglage_absent_double_ou_sous_une_forme_non_lue_fait_echouer(string gradle)
        {
            Assert.Throws<FormatException>(() => Reglage(gradle, "minSdk"));
        }

        // Un réglage entier d'un build.gradle Groovy, écrit « nom 26 » ou « nom = 26 », seul sur sa
        // ligne, une seule fois hors commentaires. Toute autre mention du nom, préfixe compris
        // (minSdkVersion, compileSdkPreview), lève : une forme que le motif ne lit pas ne doit jamais
        // passer pour une valeur juste, ni pour une absence.
        static int Reglage(string gradle, string nom)
        {
            var code = Regex.Replace(gradle, @"//[^\n]*|\r", "");
            var mentions = Regex.Matches(code, $@"\b{nom}").Count;
            var lus = Regex.Matches(code, $@"^[ \t]*{nom}[ \t]*=?[ \t]*(\d+)[ \t]*$", RegexOptions.Multiline);
            if (mentions != 1 || lus.Count != 1)
                throw new FormatException($"{nom} : {mentions} mention(s), {lus.Count} lue(s) ; attendu une ligne « {nom} <entier> »");
            return int.Parse(lus[0].Groups[1].Value);
        }
    }
}
