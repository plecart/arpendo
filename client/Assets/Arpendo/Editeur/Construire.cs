using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arpendo.Editeur
{
    /// <summary>
    /// La build du projet (ADR client-02, décision 4.11) : <see cref="Aab"/> en est le point d'entrée
    /// en mode batch, et ses deux refus jouent pour toute build du joueur, quelle que soit la voie qui
    /// la lance. Elle refuse de construire sans le SDK Mapbox attendu, ou si un jeton Mapbox risque
    /// de finir dans l'AAB (ADR client-01, décisions 3 et 7).
    /// </summary>
    /// <remarks>
    /// Un jeton est cherché par deux voies. La première pose au moteur la question du SDK 3.2.0
    /// (<c>MapboxContext.LoadAndParseConfig</c>) : un <see cref="TextAsset"/> nommé
    /// <c>Mapbox/MapboxConfiguration</c> sous tout dossier <c>Resources/</c>, quelle que soit son
    /// extension. Elle ne voit que les assets importés. La seconde lit le disque au chemin où le SDK
    /// écrit le jeton par <c>File.WriteAllText</c>, avant tout import : « Mapbox > Token
    /// Configuration », et <c>MapboxContext.SetTelemetryCollectionState</c>, qu'appelle le
    /// <c>TelemetryConfigurationButton</c> du SDK. Rien du projet ne l'appelle ; un tel bouton pressé
    /// en Play Mode écrirait ce fichier, et la build serait ensuite refusée, comme il se doit.
    /// </remarks>
    public static class Construire
    {
        // Le nom sous lequel le SDK charge son jeton par Resources.Load<TextAsset>.
        const string NomDuJeton = "Mapbox/MapboxConfiguration";

        // Où le SDK écrit le jeton (Constants.Path.MAPBOX_CONFIG_ABSOLUTE), relatif à la racine du
        // projet. Ignoré par git (client/.gitignore).
        const string FichierJeton = "Assets/Resources/Mapbox/MapboxConfiguration.txt";

        const string Sortie = "Build/Arpendo.aab";

        // Défini par le versionDefines de l'asmdef Arpendo.Editeur sur com.mapbox.sdk, quand le
        // paquet résolu est à la version attendue.
#if ARPENDO_MAPBOX
        const bool SymboleMapboxDefini = true;
#else
        const bool SymboleMapboxDefini = false;
#endif

        /// <summary>
        /// Dit pourquoi la build doit être refusée. Fonction pure.
        /// </summary>
        /// <param name="symboleMapboxDefini">Le symbole <c>ARPENDO_MAPBOX</c> est défini : le SDK
        /// Mapbox résolu est à la version attendue.</param>
        /// <param name="jeton">Le chemin du jeton Mapbox trouvé dans le projet, ou <c>null</c>.</param>
        /// <returns>Le motif du refus, ou <c>null</c> si rien ne s'oppose à la build. Un jeton
        /// trouvé est nommé en premier : c'est lui qui finirait dans l'AAB.</returns>
        public static string MotifDeRefus(bool symboleMapboxDefini, string jeton)
        {
            if (jeton != null)
                return jeton + " existe : le SDK Mapbox y lit son jeton, qui finirait dans l'AAB. " +
                       "Supprimer ce fichier avant de construire. Build refusée.";
            if (!symboleMapboxDefini)
                return "ARPENDO_MAPBOX n'est pas défini : le SDK Mapbox résolu n'est pas à la version " +
                       "qu'attend le versionDefines de l'asmdef Arpendo.Editeur. Build refusée.";
            return null;
        }

        /// <summary>
        /// Lève <see cref="BuildFailedException"/> si le projet, tel qu'il est, doit refuser la
        /// build : le symbole tel qu'il est compilé, le jeton cherché par ses deux voies.
        /// </summary>
        /// <exception cref="BuildFailedException">Voir <see cref="MotifDeRefus"/>.</exception>
        internal static void RefuserSIlLeFaut()
        {
            var motif = MotifDeRefus(SymboleMapboxDefini, JetonTrouve());
            if (motif != null)
                throw new BuildFailedException(motif);
        }

        // Le chemin du jeton que trouve l'une des deux voies (voir les remarques de la classe), ou null.
        static string JetonTrouve()
        {
            var importe = Resources.Load<TextAsset>(NomDuJeton);
            if (importe != null)
                return AssetDatabase.GetAssetPath(importe);
            return File.Exists(FichierJeton) ? FichierJeton : null;
        }

        /// <summary>
        /// Les options de la build : <see cref="BuildOptions.Development"/> pour celle de
        /// développement, aucune sinon. Fonction pure.
        /// </summary>
        public static BuildOptions Options(bool developpement) =>
            developpement ? BuildOptions.Development : BuildOptions.None;

        /// <summary>
        /// Construit l'AAB IL2CPP ARM64 des scènes actives de la liste de build, vers
        /// <c>Build/Arpendo.aab</c>, après avoir rejoué <see cref="Reglages.Appliquer"/>. Point
        /// d'entrée du mode batch : <c>-executeMethod Arpendo.Editeur.Construire.Aab</c>, qui rend 1
        /// sur une exception. Les refus jouent avant tout effet de bord.
        /// </summary>
        /// <remarks>
        /// Effets de bord : ceux de <see cref="Reglages.Appliquer"/> ; passe la build Android en
        /// Android App Bundle (<c>EditorUserBuildSettings.buildAppBundle</c>) ; écrit l'AAB.
        /// </remarks>
        /// <exception cref="BuildFailedException">
        /// La build est refusée (<see cref="MotifDeRefus"/>), ou elle a échoué.
        /// </exception>
        /// <exception cref="System.InvalidOperationException">
        /// Levée par <see cref="Reglages.Appliquer"/>.
        /// </exception>
        public static void Aab() => ConstruireLAab(developpement: false);

        /// <summary>
        /// <see cref="Aab"/> en build de développement (<see cref="Options"/>) : mêmes refus, même
        /// chemin ; <c>Amorce</c> y monte le banc de saisie et le banc de connexion, et
        /// <see cref="ConfigurationDeBuild"/> y permet une <c>API_BASE_URL</c> en <c>http://</c>.
        /// Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.Construire.AabDeDeveloppement</c>.
        /// </summary>
        /// <remarks>Effets de bord, exceptions : ceux de <see cref="Aab"/>.</remarks>
        public static void AabDeDeveloppement() => ConstruireLAab(developpement: true);

        static void ConstruireLAab(bool developpement)
        {
            RefuserSIlLeFaut();
            Reglages.Appliquer();
            EditorUserBuildSettings.buildAppBundle = true;
            var rapport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = Sortie,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = Options(developpement),
            });
            if (rapport.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    $"Build {rapport.summary.result} : {rapport.summary.totalErrors} erreur(s), voir le journal de l'éditeur.");
        }
    }

    // Joue les refus de Construire pour toute build du joueur : Construire.Aab(),
    // AabDeDeveloppement(), File > Build Profiles, tout appel de BuildPipeline.BuildPlayer, l'export
    // du projet Gradle. Une BuildFailedException levée ici fait échouer la build (manuel d'Unity,
    // « Use build callbacks »).
    // Puis la configuration de la build, dans le même rappel : une exception n'arrête pas les rappels
    // suivants, et seule cette suite garantit qu'aucune ressource n'est écrite pour une build refusée.
    sealed class GardeDeBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Construire.RefuserSIlLeFaut();
            ConfigurationDeBuild.Preparer(report);
        }
    }
}
