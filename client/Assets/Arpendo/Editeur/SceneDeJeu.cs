using System;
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
        const string CheminDuTheme = "Assets/Arpendo/Client/Interface/Theme.tss";

        // La densité de référence d'Android : un dp y vaut un pixel.
        const float DpiDuDp = 160f;

        /// <summary>
        /// Recrée <c>Jeu.unity</c> de zéro : la caméra principale et la racine <c>Amorce</c>, qui
        /// porte <see cref="Amorce"/> et un <see cref="UIDocument"/> sur les <see cref="PanelSettings"/>
        /// du projet, sans UXML tant qu'aucune vue n'existe. La carte n'y est pas : <see cref="Amorce"/>
        /// la crée au démarrage. Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.SceneDeJeu.Produire</c>.
        /// </summary>
        /// <remarks>
        /// Effets de bord : remplace la scène ouverte ; écrit <c>Assets/Scenes/Jeu.unity</c> ; crée
        /// <c>Assets/Interface/Panneau.asset</c> s'il manque, et y pose le thème
        /// <c>Assets/Arpendo/Client/Interface/Theme.tss</c> et la taille physique constante à 160 dpi
        /// de référence ; remplace la liste de build.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Le thème est introuvable.</exception>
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

        // Le panneau du projet, créé s'il manque, sur le thème du client et en taille physique
        // constante à 160 dpi de référence, où 1 px d'USS vaut 1 dp Android, l'unité de la spec UX.
        static PanelSettings PanneauDuProjet()
        {
            var panneau = AssetDatabase.LoadAssetAtPath<PanelSettings>(CheminDuPanneau);
            if (panneau == null)
            {
                CoreUtils.EnsureFolderTreeInAssetFilePath(CheminDuPanneau);
                panneau = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panneau, CheminDuPanneau);
            }

            panneau.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(CheminDuTheme)
                ?? throw new InvalidOperationException(CheminDuTheme + " est introuvable : le panneau resterait sans thème.");
            panneau.scaleMode = PanelScaleMode.ConstantPhysicalSize;
            panneau.referenceDpi = DpiDuDp;
            panneau.fallbackDpi = DpiDuDp;
            EditorUtility.SetDirty(panneau);
            AssetDatabase.SaveAssetIfDirty(panneau);
            return panneau;
        }
    }
}
