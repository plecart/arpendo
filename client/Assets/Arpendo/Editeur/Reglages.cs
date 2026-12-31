using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Arpendo.Editeur
{
    /// <summary>
    /// Source des réglages du projet : joueur, Android, entrées, graphismes, URP, sérialisation et entrée en Play
    /// Mode (ADR client-02, décision 4.8). Le YAML de <c>ProjectSettings/</c> en est la conséquence, pas la
    /// source : un réglage se change ici, puis se rejoue.
    /// </summary>
    public static class Reglages
    {
        const string DossierGraphismes = "Assets/Settings";
        const string CheminPipeline = DossierGraphismes + "/URP.asset";
        const string CheminRendu = DossierGraphismes + "/URP_Renderer.asset";
        const string CheminReglagesGlobaux = DossierGraphismes + "/URP_GlobalSettings.asset";

        // « Input System Package (New) » dans activeInputHandler ; 0 est l'Input Manager seul, 2 les
        // deux (EditorPlayerSettingHelpers.InputHandler, Input System 1.20.1).
        const int InputSystemSeul = 1;

        /// <summary>
        /// Pose tous les réglages du projet, puis enregistre les assets modifiés. Idempotent : le
        /// rejouer sur un projet déjà réglé ne change rien. Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.Reglages.Appliquer</c>.
        /// </summary>
        /// <remarks>
        /// Effets de bord : écrit les réglages du joueur et de l'éditeur ; crée, s'ils manquent,
        /// l'asset du pipeline URP, son renderer et l'asset des réglages globaux URP sous
        /// <c>Assets/Settings/</c>, et les désigne comme ceux du projet ; retire de chaque niveau de
        /// qualité tout pipeline qui masquerait celui du projet, et y pose son MSAA.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// L'asset des réglages globaux du projet est à créer, et URP n'en a encore enregistré aucun
        /// dont lire le type.
        /// </exception>
        public static void Appliquer()
        {
            AppliquerJoueur();
            AppliquerEntrees();
            AppliquerGraphismes();
            AppliquerSerialisation();
            AppliquerEntreeEnPlayMode();
            AssetDatabase.SaveAssets();
        }

        // Cadrage §1 et issue #156, décision 7 ; Managed Stripping à Low : « primary tested
        // target » du README du SDK Mapbox ; OpenGL ES 3 : la seule API mesurée sur le téléphone.
        static void AppliquerJoueur()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Arpendo";
            PlayerSettings.SetApplicationIdentifier(android, "com.arpendo.game");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            // En OpenGL ES, il vise 20, 30 ou 60 images par seconde (doc Unity, « OnDemandRendering ») : il figeait
            // l'application au réveil d'un rendu à une image par seconde (RythmeDuRendu).
            PlayerSettings.Android.optimizedFramePacing = false;
            // Le rendu bord à bord. Les barres du système se montrent par-dessus, page par page (Calques) : démarré hors plein
            // écran, Unity laisserait la barre d'état masquée et arrêterait la page au-dessus de la barre de navigation
            // (FenetreDAndroid).
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            // Le clair vers l'api du poste, pour UnityWebRequest et en build de développement
            // seulement ; celui de :capture passe par le manifeste (ConfigurationDeBuild).
            PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
        }

        // L'Input System seul : l'Input Manager est marqué pour dépréciation (journal d'Unity
        // 6000.3.30f1), et sans l'Input System actif, son paquet propose à chaque ouverture de
        // l'éditeur de l'activer en gardant l'Input Manager (InputSystemEditorInitializer, 1.20.1).
        // Aucune propriété publique ne le pose : l'API de sérialisation, sur l'asset des réglages du
        // joueur, comme le fait ce paquet.
        static void AppliquerEntrees()
        {
            var joueur = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").OfType<PlayerSettings>().Single();
            var reglages = new SerializedObject(joueur);
            reglages.FindProperty("activeInputHandler").intValue = InputSystemSeul;
            reglages.ApplyModifiedPropertiesWithoutUndo();
        }

        // L'URP écrit deux de ces réglages dans l'éditeur qui rend : il recopie son MSAA dans le
        // niveau de qualité courant à sa création, et active la température de couleur des lumières
        // à chaque rendu (UniversalRenderPipeline). Posés ici, l'ouverture de l'éditeur ne les
        // réécrit pas.
        static void AppliquerGraphismes()
        {
            var pipeline = PipelineDuProjet();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            GraphicsSettings.lightsUseColorTemperature = true;
            // Un niveau de qualité sans pipeline propre rend par le pipeline par défaut : vider ceux
            // qui en portent un suffit à n'en laisser qu'un, sans le désigner deux fois.
            QualitySettings.ForEach(() =>
            {
                QualitySettings.renderPipeline = null;
                QualitySettings.antiAliasing = pipeline.msaaSampleCount;
            });
            EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<UniversalRenderPipeline>(ReglagesGlobauxDuProjet());
        }

        // Étude 03 §1 (« Retirés ») et essai 3 : MSAA 4x, ni HDR ni ombres. Une distance d'ombre
        // nulle coupe celles de toutes les lumières : URP n'en rend aucune quand la distance
        // retenue pour la caméra est nulle (UniversalRenderPipeline.cs, cameraRenderShadows). Le
        // support des ombres reste déclaré (setter interne) : leurs variantes de shader ne sont pas
        // retirées.
        static UniversalRenderPipelineAsset PipelineDuProjet()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(CheminPipeline);
            if (pipeline == null)
            {
                CoreUtils.EnsureFolderTreeInAssetFilePath(CheminPipeline);
                var rendu = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendu, CheminRendu);
                pipeline = UniversalRenderPipelineAsset.Create(rendu);
                AssetDatabase.CreateAsset(pipeline, CheminPipeline);
            }

            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = false;
            pipeline.shadowDistance = 0f;
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        // Sans asset enregistré, URP prend le premier asset de réglages globaux trouvé, paquets
        // compris : celui du SDK Mapbox, qu'il migre alors en Compatibility Mode, refusé à la
        // build (essai 1 ; UniversalRenderPipelineGlobalSettings.Ensure, RenderPipelineGlobalSettingsUtils.TryEnsure).
        // Le type de ces réglages est interne à URP : on le lit sur l'instance qu'URP enregistre
        // d'office après chaque rechargement du domaine, et on le passe à la fabrique publique.
        static RenderPipelineGlobalSettings ReglagesGlobauxDuProjet()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<RenderPipelineGlobalSettings>(CheminReglagesGlobaux);
            if (reglages != null)
                return reglages;

            var enregistres = GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>();
            if (enregistres == null)
                throw new InvalidOperationException(
                    "URP n'a enregistré aucun asset de réglages globaux : impossible d'en lire le type. " +
                    "Rouvrir le projet pour qu'URP en enregistre un, puis rejouer Reglages.Appliquer().");
            return RenderPipelineGlobalSettingsUtils.Create(enregistres.GetType(), CheminReglagesGlobaux);
        }

        // ADR client-01, décision 4.
        static void AppliquerSerialisation()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        // Sans recharger le domaine, le gros du temps d'entrée : nos états statiques se remettent à zéro d'eux-mêmes
        // (EtatsStatiquesTests). La scène, elle, se recharge : sans cela Unity ne rappelle pas les constructeurs (doc
        // 6000.3, « Enter Play mode with scene reload disabled »), et Amorce y crée sa caméra.
        static void AppliquerEntreeEnPlayMode()
        {
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        }
    }
}
