using System;
using System.IO;
using Arpendo.Client.Flux.Banc;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Arpendo.Editeur.Banc
{
    /// <summary>
    /// La build du banc de mesure du prototype 1 (issue #157) : PROVISOIRE, retirée avant le merge
    /// avec ce dossier et <c>Client/Flux/Banc/</c>. Un APK IL2CPP de release vers
    /// <c>Build/banc-&lt;abi&gt;.apk</c>, qui porte la clé du serveur d'essai, et rend le projet tel
    /// qu'il l'a trouvé : l'AAB du produit reste ARM64 seul, et <c>just garde-reglages</c> vert
    /// (décision « L'émulateur d'abord »).
    /// </summary>
    /// <remarks>
    /// <para>Depuis la racine, éditeur fermé sur <c>client/</c> :
    /// <c>just _batch banc-emulateur.log -executeMethod Arpendo.Editeur.Banc.ConstruireBanc.ApkEmulateur</c>,
    /// et <c>ApkTelephone</c> pour le téléphone.</para>
    /// <para>La clé vient de la variable <c>ESSAI_SSE_CLE</c>, que le <c>justfile</c> charge du
    /// <c>.env</c> de la racine. Elle n'est écrite dans le projet que le temps de la build, en
    /// ressource lue par <see cref="BancDuFlux"/>, puis supprimée, <c>.meta</c> compris, quoi qu'il
    /// arrive ; le <c>.gitignore</c> du banc la tient hors de git si l'éditeur meurt entre-temps.</para>
    /// </remarks>
    public static class ConstruireBanc
    {
        const string VariableDeLaCle = "ESSAI_SSE_CLE";
        const string DossierDuBanc = "Assets/Arpendo/Client/Flux/Banc";
        const string DossierDeLaCle = DossierDuBanc + "/Resources";

        /// <summary>L'APK x86_64, pour l'émulateur du poste.</summary>
        public static void ApkEmulateur() => Apk(AndroidArchitecture.X86_64, "x86_64");

        /// <summary>L'APK ARM64, pour le téléphone.</summary>
        public static void ApkTelephone() => Apk(AndroidArchitecture.ARM64, "arm64");

        static void Apk(AndroidArchitecture architecture, string abi)
        {
            var cle = Environment.GetEnvironmentVariable(VariableDeLaCle)?.Trim();
            if (string.IsNullOrEmpty(cle))
                throw new BuildFailedException(
                    $"{VariableDeLaCle} est absente ou vide : le banc ne joindrait pas le serveur d'essai. Build refusée.");
            Construire.RefuserSIlLeFaut();
            Reglages.Appliquer();
            var architectures = PlayerSettings.Android.targetArchitectures;
            var appBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                AssetDatabase.DeleteAsset(DossierDeLaCle);
                AssetDatabase.CreateFolder(DossierDuBanc, "Resources");
                var fichier = $"{DossierDeLaCle}/{BancDuFlux.RessourceDeLaCle}.txt";
                File.WriteAllText(fichier, cle);
                AssetDatabase.ImportAsset(fichier);
                PlayerSettings.Android.targetArchitectures = architecture;
                EditorUserBuildSettings.buildAppBundle = false;
                var rapport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                    locationPathName = $"Build/banc-{abi}.apk",
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                });
                if (rapport.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException(
                        $"Build {rapport.summary.result} : {rapport.summary.totalErrors} erreur(s), voir le journal de l'éditeur.");
            }
            finally
            {
                AssetDatabase.DeleteAsset(DossierDeLaCle);
                PlayerSettings.Android.targetArchitectures = architectures;
                EditorUserBuildSettings.buildAppBundle = appBundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
