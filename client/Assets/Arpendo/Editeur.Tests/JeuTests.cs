using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// <c>Jeu.unity</c> telle qu'elle est commitée (ADR client-02, décision 4.3) : la seule scène de
    /// la liste de build, la caméra et la racine <c>Amorce</c>, rien d'autre. Les populations sont
    /// comparées par égalité, jamais par inclusion : un objet ou un composant en plus rougit autant
    /// qu'un objet en moins.
    /// </summary>
    public class JeuTests
    {
        const string CheminDeJeu = "Assets/Scenes/Jeu.unity";

        Scene _jeu;

        [OneTimeSetUp]
        public void OuvrirJeu() => _jeu = EditorSceneManager.OpenScene(CheminDeJeu, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void FermerJeu() => EditorSceneManager.CloseScene(_jeu, removeScene: true);

        [Test]
        public void Jeu_unity_est_la_seule_scene_de_la_liste_de_build()
        {
            var liste = EditorBuildSettings.scenes.Select(scene => $"{scene.path} ({(scene.enabled ? "active" : "inactive")})").ToArray();
            Assert.That(liste, Is.EqualTo(new[] { CheminDeJeu + " (active)" }));
        }

        [Test]
        public void Jeu_unity_contient_la_camera_et_la_racine_Amorce_et_rien_d_autre()
        {
            Assert.That(Composition(_jeu), Is.EqualTo(new[]
            {
                "Amorce : Amorce, Transform, UIDocument",
                "Caméra : Camera, Transform, UniversalAdditionalCameraData",
            }));
        }

        [Test]
        public void La_camera_de_Jeu_unity_est_la_camera_principale()
        {
            Assert.That(Racine("Caméra").CompareTag("MainCamera"), Is.True);
        }

        [Test]
        public void L_UIDocument_porte_les_PanelSettings_du_projet_et_aucun_UXML()
        {
            var document = Racine("Amorce").GetComponent<UIDocument>();
            Assert.That(AssetDatabase.GetAssetPath(document.panelSettings), Is.EqualTo("Assets/Interface/Panneau.asset"));
            Assert.That(document.visualTreeAsset, Is.Null);
        }

        // Le thème et l'échelle du panneau (client/README.md, « L'interface ») : à 160 dpi de
        // référence en taille physique constante, 1 px d'USS vaut 1 dp.
        [Test]
        public void Le_panneau_porte_le_theme_du_client_en_taille_physique_a_160_dpi()
        {
            var panneau = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Interface/Panneau.asset");
            Assert.That(AssetDatabase.GetAssetPath(panneau.themeStyleSheet), Is.EqualTo("Assets/Arpendo/Client/Interface/Theme.tss"));
            Assert.That(panneau.scaleMode, Is.EqualTo(PanelScaleMode.ConstantPhysicalSize));
            Assert.That(panneau.referenceDpi, Is.EqualTo(160f));
            Assert.That(panneau.fallbackDpi, Is.EqualTo(160f));
        }

        GameObject Racine(string nom) => _jeu.GetRootGameObjects().Single(racine => racine.name == nom);

        // Chaque objet de la scène, racines et descendants : « chemin : composants triés ».
        static string[] Composition(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(racine => racine.GetComponentsInChildren<Transform>(includeInactive: true))
            .Select(objet => $"{Chemin(objet)} : {string.Join(", ", objet.GetComponents<Component>().Select(NomDuType).OrderBy(nom => nom, StringComparer.Ordinal))}")
            .OrderBy(ligne => ligne, StringComparer.Ordinal)
            .ToArray();

        static string Chemin(Transform objet) => objet.parent == null ? objet.name : Chemin(objet.parent) + "/" + objet.name;

        static string NomDuType(Component composant) => composant == null ? "(script manquant)" : composant.GetType().Name;
    }
}
