using System;
using System.IO;
using System.Xml.Linq;
using Arpendo.Client.Demarrage;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arpendo.Editeur
{
    /// <summary>
    /// La configuration fournie à la build (cadrage §14.1, ligne « Url du serveur dans le bundle ») :
    /// <c>API_BASE_URL</c> et <c>GOOGLE_WEB_CLIENT_ID</c>, lues dans l'environnement — le
    /// <c>justfile</c> y charge le <c>.env</c> de la racine —, écrites dans la ressource que lit
    /// <see cref="Configuration"/> le temps de la build seulement, puis supprimées, <c>.meta</c>
    /// compris. Aucune valeur n'est écrite en dur ni dans le dépôt.
    /// </summary>
    /// <remarks>
    /// <para>Toute build du joueur la joue : <c>GardeDeBuild</c> la prépare après les refus de
    /// <see cref="Construire"/> — qui lèvent avant elle, et rien n'est alors écrit —, puis
    /// <c>FinDeBuild</c> ajuste le manifeste et supprime la ressource. Une build qui échoue après la
    /// préparation peut laisser la ressource, que le <c>.gitignore</c> du client tient hors de git ;
    /// la build suivante la réécrit.</para>
    /// <para>Le HTTP en clair n'est permis qu'en build de développement, des deux côtés :
    /// <c>UnityWebRequest</c> par <c>PlayerSettings.insecureHttpOption</c> (<see cref="Reglages"/>),
    /// le <c>HttpURLConnection</c> de <c>:capture</c> et de <c>Pont</c> par le manifeste
    /// (<see cref="Manifeste"/>), dont la doc de ce réglage ne dit rien. En release, une racine en
    /// <c>http://</c> fait refuser la build : Android refuserait le clair, et la panne passerait pour
    /// un serveur injoignable, réessayée sans fin.</para>
    /// </remarks>
    public static class ConfigurationDeBuild
    {
        const string VariableRacineApi = "API_BASE_URL";
        const string VariableClientWeb = "GOOGLE_WEB_CLIENT_ID";

        // L'attribut du manifeste qui permet le clair à l'application (android:usesCleartextTraffic).
        static readonly XName Clair = XNamespace.Get("http://schemas.android.com/apk/res/android") + "usesCleartextTraffic";

        const string Parent = "Assets/Arpendo/Client/Demarrage";

        /// <summary>
        /// Le dossier de la ressource, qu'elle occupe seule : la build le crée, puis le supprime
        /// entier. Ignoré par git (<c>client/.gitignore</c>).
        /// </summary>
        public const string Dossier = Parent + "/Resources";

        const string Fichier = Dossier + "/" + Configuration.Ressource + ".json";

        // La build en cours est de développement : posé à la préparation, qui reçoit le rapport de la
        // build, et lu à l'ajustement du manifeste, dont le rappel ne reçoit qu'un chemin.
        static bool developpement;

        /// <summary>
        /// Dit pourquoi la configuration fait refuser la build. Fonction pure. Le motif nomme la
        /// variable, jamais sa valeur.
        /// </summary>
        /// <param name="racineApi">La valeur d'<c>API_BASE_URL</c>, ou <c>null</c>.</param>
        /// <param name="clientWeb">La valeur de <c>GOOGLE_WEB_CLIENT_ID</c>, ou <c>null</c>.</param>
        /// <param name="developpement">La build est de développement
        /// (<see cref="BuildOptions.Development"/>).</param>
        /// <returns>
        /// Le motif du refus — une variable absente ou faite de blancs, une racine qui n'est pas une
        /// adresse absolue en <c>https://</c>, ou en <c>http://</c> hors d'une build de développement,
        /// le schéma en minuscules comme l'exige <c>:capture</c> —, ou <c>null</c>.
        /// </returns>
        public static string MotifDeRefus(string racineApi, string clientWeb, bool developpement)
        {
            if (string.IsNullOrWhiteSpace(racineApi))
                return Absente(VariableRacineApi);
            if (string.IsNullOrWhiteSpace(clientWeb))
                return Absente(VariableClientWeb);
            var clair = racineApi.StartsWith("http://", StringComparison.Ordinal);
            if (!(clair || racineApi.StartsWith("https://", StringComparison.Ordinal)) || !Uri.TryCreate(racineApi, UriKind.Absolute, out _))
                return VariableRacineApi + " n'est pas une adresse absolue en HTTPS, ou en HTTP pour une build de développement : " +
                       "la racine de l'api. Build refusée.";
            if (clair && !developpement)
                return VariableRacineApi + " est en HTTP, en clair, permis en build de développement seulement. Build refusée.";
            return null;
        }

        static string Absente(string variable) =>
            variable + " est absente ou vide : la build la lit dans l'environnement, où le justfile charge le .env. Build refusée.";

        /// <summary>
        /// Le manifeste du projet Gradle généré, ajusté au type de build. Fonction pure.
        /// </summary>
        /// <param name="manifeste">Le texte de <c>unityLibrary/src/main/AndroidManifest.xml</c>.</param>
        /// <param name="developpement">La build est de développement.</param>
        /// <returns>
        /// En développement, le manifeste dont l'élément <c>application</c> porte
        /// <c>android:usesCleartextTraffic="true"</c>. Sinon, le manifeste tel quel, sauf s'il porte
        /// cet attribut, laissé par une build de développement précédente : il est retiré.
        /// </returns>
        /// <exception cref="InvalidOperationException">Le manifeste n'a pas d'élément
        /// <c>application</c>.</exception>
        public static string Manifeste(string manifeste, bool developpement)
        {
            var document = XDocument.Parse(manifeste, LoadOptions.PreserveWhitespace);
            var application = document.Root?.Element("application")
                ?? throw new InvalidOperationException("Le manifeste de unityLibrary n'a pas d'élément application.");
            var attendu = developpement ? "true" : null;
            if ((string)application.Attribute(Clair) == attendu)
                return manifeste;
            application.SetAttributeValue(Clair, attendu);
            return (document.Declaration == null ? "" : document.Declaration + Environment.NewLine) + document.Root;
        }

        /// <summary>
        /// Écrit la ressource de <paramref name="configuration"/>, en remplaçant le dossier
        /// <see cref="Dossier"/>, puis l'importe : <see cref="Configuration.Lire"/> la trouve.
        /// </summary>
        public static void Ecrire(Configuration configuration)
        {
            Supprimer();
            AssetDatabase.CreateFolder(Parent, "Resources");
            File.WriteAllText(Fichier, JsonUtility.ToJson(configuration));
            AssetDatabase.ImportAsset(Fichier);
        }

        /// <summary>Supprime le dossier <see cref="Dossier"/>, ressource et <c>.meta</c> compris, s'il existe.</summary>
        public static void Supprimer() => AssetDatabase.DeleteAsset(Dossier);

        /// <summary>
        /// Lit les deux variables, refuse la build si elles ne conviennent pas, puis écrit la
        /// ressource. Appelée par <c>GardeDeBuild</c>, après les refus de <see cref="Construire"/>.
        /// </summary>
        /// <exception cref="BuildFailedException">Voir <see cref="MotifDeRefus"/>.</exception>
        internal static void Preparer(BuildReport report)
        {
            developpement = (report.summary.options & BuildOptions.Development) != 0;
            var racineApi = Environment.GetEnvironmentVariable(VariableRacineApi)?.Trim();
            var clientWeb = Environment.GetEnvironmentVariable(VariableClientWeb)?.Trim();
            var motif = MotifDeRefus(racineApi, clientWeb, developpement);
            if (motif != null)
                throw new BuildFailedException(motif);
            Ecrire(new Configuration { RacineApi = racineApi, ClientWeb = clientWeb });
        }

        /// <summary>
        /// Ajuste le manifeste du projet Gradle que la build vient de générer
        /// (<see cref="Manifeste"/>), au type de build lu par <see cref="Preparer"/>.
        /// </summary>
        /// <param name="unityLibrary">La racine du module <c>unityLibrary</c>.</param>
        internal static void AjusterLeManifeste(string unityLibrary)
        {
            var chemin = Path.Combine(unityLibrary, "src", "main", "AndroidManifest.xml");
            var avant = File.ReadAllText(chemin);
            var apres = Manifeste(avant, developpement);
            if (apres != avant)
                File.WriteAllText(chemin, apres);
        }
    }

    // La fin de toute build du joueur : le manifeste ajusté une fois le projet Gradle généré — path
    // est la racine de unityLibrary (doc d'IPostGenerateGradleAndroidProject) —, puis la ressource de
    // la configuration supprimée une fois la build finie.
    sealed class FinDeBuild : IPostGenerateGradleAndroidProject, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path) => ConfigurationDeBuild.AjusterLeManifeste(path);

        public void OnPostprocessBuild(BuildReport report) => ConfigurationDeBuild.Supprimer();
    }
}
