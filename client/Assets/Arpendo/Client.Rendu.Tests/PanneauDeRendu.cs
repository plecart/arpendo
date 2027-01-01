using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un panneau au thème du jeu, rendu dans une texture de 360 × 800 à 1 px pour 1 dp : l'écran de
    /// référence de la spec UX §0, qu'un test peut redimensionner, et dont il peut avancer l'horloge.
    /// </summary>
    public sealed class PanneauDeRendu : IDisposable
    {
        public const int Largeur = 360, Hauteur = 800;

        /// <summary>La part de l'écran du Nothing Phone que couvre son clavier, barre de navigation comprise (PR
        /// #208, mesure du 24 décembre 2026).</summary>
        public const float Clavier = Hauteur * 788f / 2400f;

        readonly GameObject _objet = new GameObject(nameof(PanneauDeRendu));
        readonly PanelSettings _reglages = ScriptableObject.CreateInstance<PanelSettings>();
        double _avance;

        public PanneauDeRendu()
        {
            Texture = new RenderTexture(Largeur, Hauteur, 24);
            _reglages.targetTexture = Texture;
            _reglages.scaleMode = PanelScaleMode.ConstantPixelSize;
#if UNITY_EDITOR
            _reglages.themeStyleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Arpendo/Client/Interface/Theme.tss");
#endif
            var document = _objet.AddComponent<UIDocument>();
            document.panelSettings = _reglages;
            Racine = document.rootVisualElement;
            PoserLHorloge();
        }

        public RenderTexture Texture { get; }

        public VisualElement Racine { get; }

        /// <summary>Change la taille de l'écran, en pixels ; la mise en page suivante la suit.</summary>
        public void Redimensionner(Vector2Int taille, float pixelsParDp)
        {
            _reglages.scale = pixelsParDp;
            Texture.Release();
            (Texture.width, Texture.height) = (taille.x, taille.y);
        }

        /// <summary>Avance l'horloge du panneau, celle de ses transitions et de son planificateur, sans attendre.
        /// Celle des événements et de <see cref="Time"/> reste la réelle.</summary>
        public void Avancer(float secondes) => _avance += secondes;

        /// <summary>L'heure du panneau, en secondes : la réelle, plus ce dont elle a avancé.</summary>
        public double Heure => Time.realtimeSinceStartupAsDouble + _avance;

        double LireLHeure() => Heure;

        // Unity ne publie ce réglage que par son paquet com.unity.ui.test-framework, qui le pose de même.
        void PoserLHorloge()
        {
            var horloge = Racine.panel.GetType().GetProperty("TimeSinceStartupFunc", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            horloge.SetValue(Racine.panel, Delegate.CreateDelegate(horloge.PropertyType, this, ((Func<double>)LireLHeure).Method));
        }

        public void Dispose()
        {
            Object.DestroyImmediate(_objet);
            Object.DestroyImmediate(_reglages);
            Object.DestroyImmediate(Texture);
        }
    }
}
