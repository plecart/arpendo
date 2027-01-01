using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les réglages du projet, lus dans son état tel qu'il est commité : aucun test ne rappelle
    /// <c>Reglages.Appliquer()</c>, sinon il ne vérifierait que lui-même. Les valeurs attendues
    /// sont écrites ici d'après le cadrage (§1), l'issue #156 (décisions 7 et 8), l'ADR client-01
    /// (décision 4) ou ce qu'un éditeur ouvert sur le projet y écrirait, noté au-dessus du test,
    /// jamais tirées de <c>Reglages</c>.
    /// </summary>
    public class ReglagesTests
    {
        static UniversalRenderPipelineAsset PipelineParDefaut =>
            GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;

        [Test]
        public void Le_nom_de_l_application_est_Arpendo()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Arpendo"));
        }

        [Test]
        public void L_identifiant_de_l_application_est_com_arpendo_game()
        {
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.arpendo.game"));
        }

        [Test]
        public void Le_minSdk_est_l_API_26()
        {
            Assert.That(PlayerSettings.Android.minSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel26));
        }

        [Test]
        public void Le_targetSdk_est_l_API_36()
        {
            Assert.That(PlayerSettings.Android.targetSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel36));
        }

        [Test]
        public void Le_moteur_de_script_Android_est_IL2CPP()
        {
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
        }

        [Test]
        public void ARM64_est_la_seule_architecture_Android()
        {
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
        }

        [Test]
        public void Le_stripping_du_code_manage_est_Low()
        {
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android), Is.EqualTo(ManagedStrippingLevel.Low));
        }

        [Test]
        public void OpenGL_ES_3_est_la_seule_API_graphique_Android()
        {
            Assert.That(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), Is.False);
            Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.Android), Is.EqualTo(new[] { GraphicsDeviceType.OpenGLES3 }));
        }

        [Test]
        public void L_orientation_est_portrait()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
        }

        // Mesuré sur le téléphone le 27 décembre 2026 : il figeait l'application près d'une seconde au réveil du rendu.
        [Test]
        public void Le_frame_pacing_optimise_est_coupe()
        {
            Assert.That(PlayerSettings.Android.optimizedFramePacing, Is.False);
        }

        // Lu dans classes.jar et libunity.so d'Unity 6000.3.30f1 le 31 décembre 2026 : hors plein écran, la page s'arrête
        // au-dessus de la barre de navigation, et la barre d'état reste masquée.
        [Test]
        public void Le_rendu_va_bord_a_bord_sous_les_barres_du_systeme_et_l_encoche()
        {
            Assert.That((PlayerSettings.Android.startInFullscreen, PlayerSettings.Android.renderOutsideSafeArea), Is.EqualTo((true, true)));
        }

        // Le clair vers l'api du poste, en build de développement seulement (PR #184, auto-challenge,
        // point 3).
        [Test]
        public void UnityWebRequest_n_accepte_le_HTTP_en_clair_qu_en_build_de_developpement()
        {
            Assert.That(PlayerSettings.insecureHttpOption, Is.EqualTo(InsecureHttpOption.DevelopmentOnly));
        }

        // 1 : « Input System Package (New) » ; 0 serait l'Input Manager seul, 2 les deux
        // (EditorPlayerSettingHelpers de l'Input System 1.20.1). Aucune propriété publique ne le lit.
        [Test]
        public void Les_entrees_passent_par_l_Input_System_seul()
        {
            var joueur = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").OfType<PlayerSettings>().Single();
            Assert.That(new SerializedObject(joueur).FindProperty("activeInputHandler").intValue, Is.EqualTo(1));
        }

        [Test]
        public void Chaque_niveau_de_qualite_rend_par_le_pipeline_du_projet()
        {
            for (var niveau = 0; niveau < QualitySettings.count; niveau++)
            {
                var pipeline = QualitySettings.GetRenderPipelineAssetAt(niveau) ?? GraphicsSettings.defaultRenderPipeline;
                Assert.That(AssetDatabase.GetAssetPath(pipeline), Is.EqualTo("Assets/Settings/URP.asset"), QualitySettings.names[niveau]);
            }
        }

        [Test]
        public void Le_MSAA_est_en_4x()
        {
            Assert.That(PipelineParDefaut?.msaaSampleCount, Is.EqualTo(4));
        }

        // L'URP recopie son MSAA dans le niveau de qualité courant à sa création : un niveau qui ne
        // le porte pas encore serait réécrit à l'ouverture de l'éditeur.
        [Test]
        public void Chaque_niveau_de_qualite_porte_le_MSAA_4x()
        {
            var parNiveau = new List<string>();
            QualitySettings.ForEach((_, nom) => parNiveau.Add($"{nom} : {QualitySettings.antiAliasing}"));
            Assert.That(parNiveau, Is.Not.Empty);
            Assert.That(parNiveau, Is.All.EndsWith(" : 4"));
        }

        [Test]
        public void Le_HDR_est_coupe()
        {
            Assert.That(PipelineParDefaut?.supportsHDR, Is.False);
        }

        [Test]
        public void Les_ombres_sont_coupees()
        {
            Assert.That(PipelineParDefaut?.shadowDistance, Is.EqualTo(0f));
        }

        [Test]
        public void Les_reglages_globaux_URP_actifs_sont_ceux_du_projet()
        {
            var actifs = GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>();
            Assert.That(AssetDatabase.GetAssetPath(actifs), Is.EqualTo("Assets/Settings/URP_GlobalSettings.asset"));
        }

        [Test]
        public void Les_assets_sont_serialises_en_texte()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
        }

        [Test]
        public void Les_fichiers_meta_sont_visibles()
        {
            Assert.That(VersionControlSettings.mode, Is.EqualTo("Visible Meta Files"));
        }

        // La scène se recharge : le constructeur d'Amorce crée la caméra de la carte. EtatsStatiquesTests tient la
        // contrepartie, la remise à zéro des états statiques.
        [Test]
        public void L_entree_en_Play_Mode_recharge_la_scene_mais_pas_le_domaine()
        {
            Assert.That(EditorSettings.enterPlayModeOptionsEnabled, Is.True);
            Assert.That(EditorSettings.enterPlayModeOptions, Is.EqualTo(EnterPlayModeOptions.DisableDomainReload));
        }

        // Sans le SDK, le projet compile (ADR client-03, « Décision », point 3) : un paquet que lui seul tire
        // manquerait à toute assembly qui n'est pas derrière ARPENDO_MAPBOX.
        [Test]
        public void Chaque_paquet_reference_hors_de_la_carte_reste_sans_le_SDK_Mapbox()
        {
            var sansLeSdk = PackageInfo.GetAllRegisteredPackages()
                .Where(paquet => paquet.isDirectDependency && paquet.name != "com.mapbox.sdk")
                .SelectMany(paquet => paquet.resolvedDependencies.Select(tire => tire.name).Append(paquet.name))
                .ToHashSet();
            var references = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(assembly => assembly.name.StartsWith("Arpendo.") && !assembly.name.StartsWith("Arpendo.Carte"))
                .SelectMany(assembly => assembly.assemblyReferences)
                .Select(reference => PackageInfo.FindForAssetPath(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(reference.name)))
                .Where(paquet => paquet != null)
                .Select(paquet => paquet.name)
                .Distinct()
                .ToList();

            Assert.That(references, Is.Not.Empty);
            Assert.That(references, Is.SubsetOf(sansLeSdk));
        }
    }
}
