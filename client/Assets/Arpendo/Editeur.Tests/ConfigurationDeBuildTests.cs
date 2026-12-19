using System.IO;
using System.Xml.Linq;
using Arpendo.Client.Demarrage;
using NUnit.Framework;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// La configuration fournie à la build (cadrage §14.1) : les refus d'<c>API_BASE_URL</c> et de
    /// <c>GOOGLE_WEB_CLIENT_ID</c>, le clair permis au manifeste d'une build de développement
    /// seulement, et la ressource écrite, lue par le client, puis supprimée.
    /// </summary>
    public class ConfigurationDeBuildTests
    {
        const string RacineHttps = "https://api.example";
        const string RacineHttp = "http://192.168.1.20:8000";
        const string ClientWeb = "1234-abcd.apps.googleusercontent.com";

        // Un extrait du manifeste de unityLibrary qu'Unity 6000.3.30f1 a généré pour les builds du banc
        // de #157 et de #158 (Library/Bee/Android/Prj/IL2CPP/Gradle/, 15 et 16 décembre 2026) : aucun
        // ne porte usesCleartextTraffic.
        const string ManifesteDUnity = @"<?xml version=""1.0"" encoding=""utf-8""?>
<manifest xmlns:android=""http://schemas.android.com/apk/res/android"" xmlns:tools=""http://schemas.android.com/tools"">
  <uses-permission android:name=""android.permission.INTERNET"" />
  <application android:appCategory=""game"" android:enableOnBackInvokedCallback=""true"" android:extractNativeLibs=""true"">
    <meta-data android:name=""unity.splash-mode"" android:value=""0"" />
  </application>
</manifest>";

        static readonly XName Clair = XNamespace.Get("http://schemas.android.com/apk/res/android") + "usesCleartextTraffic";

        static string ClairDuManifeste(string manifeste) =>
            (string)XDocument.Parse(manifeste).Root.Element("application").Attribute(Clair);

        static string AvecClair(string valeur) =>
            ManifesteDUnity.Replace("<application ", @"<application android:usesCleartextTraffic=""" + valeur + @""" ");

        [TestCase(RacineHttps, false)]
        [TestCase(RacineHttps, true)]
        [TestCase(RacineHttp, true)]
        public void Les_deux_variables_valides_laissent_partir_la_build(string racine, bool developpement)
        {
            Assert.That(ConfigurationDeBuild.MotifDeRefus(racine, ClientWeb, developpement), Is.Null);
        }

        // La variable refusée et la valeur qui la fait refuser ; le motif nomme l'une, jamais l'autre.
        [TestCase(null, ClientWeb, false, "API_BASE_URL")]
        [TestCase("  ", ClientWeb, true, "API_BASE_URL")]
        [TestCase(RacineHttps, null, false, "GOOGLE_WEB_CLIENT_ID")]
        [TestCase(RacineHttps, "", true, "GOOGLE_WEB_CLIENT_ID")]
        [TestCase(RacineHttp, ClientWeb, false, "API_BASE_URL")]
        [TestCase("ftp://api.example", ClientWeb, true, "API_BASE_URL")]
        [TestCase("api.example:8000", ClientWeb, true, "API_BASE_URL")]
        [TestCase("HTTPS://api.example", ClientWeb, true, "API_BASE_URL")]
        [TestCase("https://", ClientWeb, true, "API_BASE_URL")]
        public void Une_variable_absente_ou_invalide_fait_refuser_la_build(string racine, string clientWeb, bool developpement, string variable)
        {
            var motif = ConfigurationDeBuild.MotifDeRefus(racine, clientWeb, developpement);

            Assert.That(motif, Does.Contain(variable));
            if (!string.IsNullOrWhiteSpace(racine))
                Assert.That(motif, Does.Not.Contain(racine));
            if (!string.IsNullOrWhiteSpace(clientWeb))
                Assert.That(motif, Does.Not.Contain(clientWeb));
        }

        [Test]
        public void Le_manifeste_d_une_build_de_developpement_permet_le_clair()
        {
            Assert.That(ClairDuManifeste(ConfigurationDeBuild.Manifeste(ManifesteDUnity, developpement: true)), Is.EqualTo("true"));
        }

        [Test]
        public void Le_manifeste_d_une_build_de_developpement_qui_refuse_le_clair_le_permet()
        {
            Assert.That(ClairDuManifeste(ConfigurationDeBuild.Manifeste(AvecClair("false"), developpement: true)), Is.EqualTo("true"));
        }

        [Test]
        public void Le_manifeste_d_une_build_de_release_n_est_pas_touche()
        {
            Assert.That(ConfigurationDeBuild.Manifeste(ManifesteDUnity, developpement: false), Is.EqualTo(ManifesteDUnity));
        }

        // Un projet Gradle d'une build de développement précédente, que la génération n'aurait pas réécrit.
        [Test]
        public void Le_manifeste_d_une_build_de_release_perd_le_clair_d_une_build_precedente()
        {
            Assert.That(ClairDuManifeste(ConfigurationDeBuild.Manifeste(AvecClair("true"), developpement: false)), Is.Null);
        }

        [Test]
        public void La_configuration_ecrite_se_lit_dans_le_client_puis_disparait_avec_sa_suppression()
        {
            try
            {
                ConfigurationDeBuild.Ecrire(new Configuration { RacineApi = RacineHttps, ClientWeb = ClientWeb });

                var lue = Configuration.Lire();
                Assert.That(lue.RacineApi, Is.EqualTo(RacineHttps));
                Assert.That(lue.ClientWeb, Is.EqualTo(ClientWeb));
            }
            finally
            {
                ConfigurationDeBuild.Supprimer();
            }

            Assert.That(Configuration.Lire(), Is.Null);
            Assert.That(Directory.Exists(ConfigurationDeBuild.Dossier), Is.False);
            Assert.That(File.Exists(ConfigurationDeBuild.Dossier + ".meta"), Is.False);
        }
    }
}
