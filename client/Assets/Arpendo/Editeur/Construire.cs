using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Arpendo.Editeur
{
    /// <summary>
    /// La build du projet (ADR client-02, décision 4.11) : <see cref="Aab"/> en est le point d'entrée
    /// en mode batch, et ses deux refus jouent pour toute build du joueur, quelle que soit la voie qui
    /// la lance. Elle refuse de construire sans le SDK Mapbox attendu, ou si le jeton de l'éditeur
    /// risque de finir dans l'AAB (ADR client-01, décisions 3 et 7).
    /// </summary>
    public static class Construire
    {
        // Où « Mapbox > Token Configuration » écrit le jeton de l'éditeur, relatif à la racine du
        // projet. Ignoré par git (client/.gitignore) ; sa seule présence bloque la build.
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
        /// <param name="fichierJetonPresent">Le fichier de jeton de l'éditeur,
        /// <c>Assets/Resources/Mapbox/MapboxConfiguration.txt</c>, existe.</param>
        /// <returns>Le motif du refus, ou <c>null</c> si rien ne s'oppose à la build.</returns>
        public static string MotifDeRefus(bool symboleMapboxDefini, bool fichierJetonPresent)
        {
            if (!symboleMapboxDefini)
                return "ARPENDO_MAPBOX n'est pas défini : le SDK Mapbox résolu n'est pas à la version " +
                       "qu'attend le versionDefines de l'asmdef Arpendo.Editeur. Build refusée.";
            if (fichierJetonPresent)
                return FichierJeton + " existe : le jeton de l'éditeur finirait dans l'AAB. " +
                       "Supprimer ce fichier avant de construire. Build refusée.";
            return null;
        }

        /// <summary>
        /// Lève <see cref="BuildFailedException"/> si le projet, tel qu'il est, doit refuser la
        /// build : le symbole tel qu'il est compilé, le fichier de jeton à son vrai chemin.
        /// </summary>
        /// <exception cref="BuildFailedException">Voir <see cref="MotifDeRefus"/>.</exception>
        internal static void RefuserSIlLeFaut()
        {
            var motif = MotifDeRefus(SymboleMapboxDefini, File.Exists(FichierJeton));
            if (motif != null)
                throw new BuildFailedException(motif);
        }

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
        public static void Aab()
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
            });
            if (rapport.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    $"Build {rapport.summary.result} : {rapport.summary.totalErrors} erreur(s), voir le journal de l'éditeur.");
        }
    }

    // Joue les refus de Construire pour toute build du joueur : Construire.Aab(), File > Build
    // Profiles, tout appel de BuildPipeline.BuildPlayer, l'export du projet Gradle. Une
    // BuildFailedException levée ici fait échouer la build (manuel d'Unity, « Use build callbacks »).
    sealed class GardeDeBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => Construire.RefuserSIlLeFaut();
    }
}
