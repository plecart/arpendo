using System.IO;
using System.Xml.Linq;
using Arpendo.Client.Demarrage;
using NUnit.Framework;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// La configuration fournie à la build (cadrage §14.1) : les refus d'<c>API_BASE_URL</c>, de
    /// <c>GOOGLE_WEB_CLIENT_ID</c>, d'<c>URL_CONFIDENTIALITE</c>, d'<c>URL_CGU</c> et
    /// d'<c>URL_SUPPRESSION_COMPTE</c>, le clair permis au manifeste d'une build de développement
    /// seulement, et la ressource écrite, lue par le client, puis supprimée.
    /// </summary>
    public class ConfigurationDeBuildTests
    {
        const string RacineHttps = "https://api.example";
        const string RacineHttp = "http://192.168.1.20:8000";
        const string ClientWeb = "1234-abcd.apps.googleusercontent.com";
        const string LienConfidentialite = "https://arpendo.example/confidentialite";
        const string LienCgu = "https://arpendo.example/cgu";
        const string LienSuppression = "https://arpendo.example/suppression-du-compte";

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

        static Configuration Config(string racine = RacineHttps, string clientWeb = ClientWeb,
            string confidentialite = LienConfidentialite, string cgu = LienCgu, string suppression = LienSuppression) => new Configuration
            {
                RacineApi = racine,
                ClientWeb = clientWeb,
                AdresseDeConfidentialite = confidentialite,
                AdresseDesCgu = cgu,
                AdresseDeSuppression = suppression,
            };

        // Le motif nomme la variable refusée, jamais une valeur de la configuration.
        static void VerifierLeRefus(Configuration configuration, bool developpement, string variable)
        {
            var motif = ConfigurationDeBuild.MotifDeRefus(configuration, developpement);

            Assert.That(motif, Does.Contain(variable));
            foreach (var valeur in new[] { configuration.RacineApi, configuration.ClientWeb, configuration.AdresseDeConfidentialite, configuration.AdresseDesCgu, configuration.AdresseDeSuppression })
                if (!string.IsNullOrWhiteSpace(valeur))
                    Assert.That(motif, Does.Not.Contain(valeur));
        }

        [TestCase(RacineHttps, false)]
        [TestCase(RacineHttps, true)]
        [TestCase(RacineHttp, true)]
        public void Les_variables_valides_laissent_partir_la_build(string racine, bool developpement)
        {
            Assert.That(ConfigurationDeBuild.MotifDeRefus(Config(racine), developpement), Is.Null);
        }

        // La variable refusée et la valeur qui la fait refuser.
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
            VerifierLeRefus(Config(racine, clientWeb), developpement, variable);
        }

        // Les pages publiques qu'ouvre l'application (spec UX §4, §8 ; cadrage §13.12) : obligatoires, et en
        // HTTPS même dans une build de développement.
        [TestCase(null, LienCgu, LienSuppression, "URL_CONFIDENTIALITE")]
        [TestCase(LienConfidentialite, " ", LienSuppression, "URL_CGU")]
        [TestCase(LienConfidentialite, LienCgu, null, "URL_SUPPRESSION_COMPTE")]
        [TestCase("http://arpendo.fr/confidentialite", LienCgu, LienSuppression, "URL_CONFIDENTIALITE")]
        [TestCase(LienConfidentialite, "arpendo.fr/cgu", LienSuppression, "URL_CGU")]
        [TestCase(LienConfidentialite, "https://", LienSuppression, "URL_CGU")]
        [TestCase("HTTPS://arpendo.fr/confidentialite", LienCgu, LienSuppression, "URL_CONFIDENTIALITE")]
        [TestCase(LienConfidentialite, LienCgu, "http://arpendo.fr/suppression-du-compte", "URL_SUPPRESSION_COMPTE")]
        public void Une_page_publique_absente_ou_hors_https_fait_refuser_la_build(string confidentialite, string cgu, string suppression, string variable)
        {
            VerifierLeRefus(Config(confidentialite: confidentialite, cgu: cgu, suppression: suppression), developpement: true, variable);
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
                ConfigurationDeBuild.Ecrire(Config());

                var lue = Configuration.Lire();
                Assert.That(lue.RacineApi, Is.EqualTo(RacineHttps));
                Assert.That(lue.ClientWeb, Is.EqualTo(ClientWeb));
                Assert.That(lue.AdresseDeConfidentialite, Is.EqualTo(LienConfidentialite));
                Assert.That(lue.AdresseDesCgu, Is.EqualTo(LienCgu));
                Assert.That(lue.AdresseDeSuppression, Is.EqualTo(LienSuppression));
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
