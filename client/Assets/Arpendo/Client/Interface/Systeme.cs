using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.Android;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que l'interface lit du système, tel qu'il le donne : elle en décide ailleurs ; et ce qu'elle y
    /// règle, la barre d'état.</summary>
    public interface ISysteme
    {
        /// <summary>Vrai si le système demande le mode sombre ; un mode non défini est clair.</summary>
        bool ModeSombre { get; }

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

        /// <summary>
        /// Les pixels que le clavier logiciel couvre en bas de l'écran, barre de navigation comprise ; 0
        /// clavier fermé. Unity ne signale pas son changement : qui la suit la relit.
        /// </summary>
        float HauteurDuClavier { get; }

        /// <summary>
        /// Le plus grand rayon des quatre coins de l'écran, en pixels ; <c>null</c> si le système ne le donne pas.
        /// </summary>
        float? RayonDesCoins { get; }

        /// <summary>
        /// Fonce l'heure et les icônes de la barre d'état, pour un fond clair, ou les rend claires. Le système peut
        /// l'oublier hors de l'application : qui les fonce le redemande à chaque relecture.
        /// </summary>
        void FoncerLaBarreDEtat(bool foncee);
    }

    /// <summary>
    /// Le système que lit l'interface, celui du téléphone hors d'un test. Un réglage se change hors de
    /// l'application : tout se relit à chaque retour au premier plan, et quand le mode ou l'échelle de
    /// police change.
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
            // Le mode bascule aussi l'application ouverte. Unity lève l'événement sur son fil principal.
            AndroidApplication.onConfigurationChanged += _ => Relire();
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
    /// Le système du téléphone. Unity 6000.3 n'expose ni le réglage des animations, ni la hauteur du
    /// clavier, ni les coins de l'écran : ils se lisent par JNI. Hors d'Android, le mode clair, les animations,
    /// aucun clavier, des coins inconnus, et pas de barre d'état.
    /// </summary>
    public sealed class SystemeDuTelephone : ISysteme
    {
        ClavierDAndroid _clavier;

        /// <inheritdoc/>
        public bool ModeSombre => AndroidApplication.currentConfiguration?.uiModeNight == AndroidUIModeNight.Yes;

        /// <inheritdoc/>
        public float EchelleDesAnimations
        {
            get
            {
                if (Application.platform != RuntimePlatform.Android)
                    return 1f;
                using var joueur = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activite = joueur.GetStatic<AndroidJavaObject>("currentActivity");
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

        /// <inheritdoc/>
        public float HauteurDuClavier =>
            Application.platform == RuntimePlatform.Android ? (_clavier ??= new ClavierDAndroid()).Hauteur : 0f;

        /// <inheritdoc/>
        public float? RayonDesCoins =>
            Application.platform == RuntimePlatform.Android ? CoinsDAndroid.PlusGrandRayon() : null;

        /// <inheritdoc/>
        public void FoncerLaBarreDEtat(bool foncee)
        {
            if (Application.platform == RuntimePlatform.Android)
                FenetreDAndroid.FoncerLaBarreDEtat(foncee);
        }
    }
}
