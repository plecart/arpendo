using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que l'interface lit du système, tel qu'il le donne : elle en décide ailleurs.</summary>
    public interface ISysteme
    {
        /// <summary>Le <c>Configuration.uiMode</c> d'Android (<see cref="Apparence.EstSombre"/>).</summary>
        int UiMode { get; }

        /// <summary>
        /// Le réglage <c>animator_duration_scale</c> d'Android, 0 quand il coupe les animations.
        /// </summary>
        float EchelleDesAnimations { get; }

        /// <summary>L'échelle de police, 1 pour 100 %.</summary>
        float EchelleDePolice { get; }

        /// <summary>La taille de l'écran, en pixels.</summary>
        Vector2 TailleDeLEcran { get; }

        /// <summary>
        /// La zone de l'écran hors des encoches et des barres du système, en pixels, origine en bas à
        /// gauche.
        /// </summary>
        Rect ZoneSure { get; }
    }

    /// <summary>
    /// Le système que lit l'interface, celui du téléphone hors d'un test. Un réglage se change hors de
    /// l'application : tout se relit à chaque retour au premier plan, et quand l'échelle de police change.
    /// </summary>
    public static class Systeme
    {
        static ISysteme _courant = new SystemeDuTelephone();

        static Systeme()
        {
            Application.focusChanged += auPremierPlan =>
            {
                if (auPremierPlan)
                    Relire();
            };
            AccessibilitySettings.fontScaleChanged += _ => Relire();
        }

        static event Action Relu;

        /// <summary>Le système lu. Le remplacer fait relire toute l'interface, à chaud.</summary>
        public static ISysteme Courant
        {
            get => _courant;
            set
            {
                _courant = value;
                Relire();
            }
        }

        /// <summary>
        /// Appelle <paramref name="appliquer"/> quand <paramref name="element"/> entre dans un panneau,
        /// aussitôt s'il y est, puis à chaque relecture du système tant qu'il y reste.
        /// </summary>
        public static void Suivre(VisualElement element, Action appliquer)
        {
            void Rattacher()
            {
                Relu += appliquer;
                appliquer();
            }

            element.RegisterCallback<AttachToPanelEvent>(_ => Rattacher());
            element.RegisterCallback<DetachFromPanelEvent>(_ => Relu -= appliquer);
            if (element.panel != null)
                Rattacher();
        }

        static void Relire() => Relu?.Invoke();
    }

    /// <summary>
    /// Le système du téléphone. Unity 6000.3 n'expose pas le réglage des animations : il se lit par JNI,
    /// comme le mode. Hors d'Android, le mode clair et les animations.
    /// </summary>
    public sealed class SystemeDuTelephone : ISysteme
    {
        static bool SurAndroid => Application.platform == RuntimePlatform.Android;

        /// <inheritdoc/>
        public int UiMode
        {
            get
            {
                if (!SurAndroid)
                    return 0;
                using var activite = Activite();
                using var ressources = activite.Call<AndroidJavaObject>("getResources");
                using var configuration = ressources.Call<AndroidJavaObject>("getConfiguration");
                return configuration.Get<int>("uiMode");
            }
        }

        /// <inheritdoc/>
        public float EchelleDesAnimations
        {
            get
            {
                if (!SurAndroid)
                    return 1f;
                using var activite = Activite();
                using var resolveur = activite.Call<AndroidJavaObject>("getContentResolver");
                using var reglages = new AndroidJavaClass("android.provider.Settings$Global");
                return reglages.CallStatic<float>("getFloat", resolveur, "animator_duration_scale", 1f);
            }
        }

        /// <inheritdoc/>
        public float EchelleDePolice => AccessibilitySettings.fontScale;

        /// <inheritdoc/>
        public Vector2 TailleDeLEcran => new Vector2(Screen.width, Screen.height);

        /// <inheritdoc/>
        public Rect ZoneSure => Screen.safeArea;

        static AndroidJavaObject Activite()
        {
            using var joueur = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return joueur.GetStatic<AndroidJavaObject>("currentActivity");
        }
    }
}
