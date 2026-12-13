using Arpendo.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Arpendo.Editeur
{
    /// <summary>
    /// Produit <c>Jeu.unity</c>, la seule scène du projet (ADR client-02, décision 4.3), et en fait
    /// la seule scène de la liste de build. La scène est la conséquence de ce script, jamais écrite à
    /// la main : elle se change ici, puis se rejoue.
    /// </summary>
    public static class SceneDeJeu
    {
        const string CheminDeJeu = "Assets/Scenes/Jeu.unity";
        const string CheminDuPanneau = "Assets/Interface/Panneau.asset";

        /// <summary>
        /// Recrée <c>Jeu.unity</c> de zéro : la caméra principale et la racine <c>Amorce</c>, qui
        /// porte <see cref="Amorce"/> et un <see cref="UIDocument"/> sur les <see cref="PanelSettings"/>
        /// du projet, sans UXML tant qu'aucune vue n'existe. La carte n'y est pas : <see cref="Amorce"/>
        /// la crée au démarrage. Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.SceneDeJeu.Produire</c>.
        /// </summary>
        /// <remarks>
        /// Effets de bord : remplace la scène ouverte ; écrit <c>Assets/Scenes/Jeu.unity</c> ; crée
        /// <c>Assets/Interface/Panneau.asset</c> s'il manque ; remplace la liste de build.
        /// </remarks>
        public static void Produire()
        {
            var jeu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Caméra", typeof(Camera), typeof(UniversalAdditionalCameraData));
            camera.tag = "MainCamera";

            var amorce = new GameObject(nameof(Amorce), typeof(Amorce), typeof(UIDocument));
            amorce.GetComponent<UIDocument>().panelSettings = PanneauDuProjet();

            CoreUtils.EnsureFolderTreeInAssetFilePath(CheminDeJeu);
            EditorSceneManager.SaveScene(jeu, CheminDeJeu);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CheminDeJeu, true) };
        }

        static PanelSettings PanneauDuProjet()
        {
            var panneau = AssetDatabase.LoadAssetAtPath<PanelSettings>(CheminDuPanneau);
            if (panneau != null)
                return panneau;

            CoreUtils.EnsureFolderTreeInAssetFilePath(CheminDuPanneau);
            panneau = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panneau, CheminDuPanneau);
            return panneau;
        }
    }
}
