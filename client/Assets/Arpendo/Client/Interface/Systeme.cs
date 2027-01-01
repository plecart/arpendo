using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.Android;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que l'interface lit du système, tel qu'il le donne : elle en décide ailleurs ; et ce qu'elle y
    /// règle, ses barres.</summary>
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
        /// La zone de l'écran hors des encoches et des barres du système, si elles sont visibles, en pixels, origine en
        /// bas à gauche.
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
        /// Montre la barre d'état et la barre de navigation, par-dessus les fonds, ou les masque. <see cref="ZoneSure"/> le
        /// suit aussitôt. Le système peut l'oublier hors de l'application : qui les pose le redemande à chaque relecture.
        /// </summary>
        /// <param name="visibles">Vrai pour les montrer.</param>
        /// <param name="heureFoncee">Vrai pour foncer l'heure et les icônes de la barre d'état, sur un fond clair ; faux
        /// pour les rendre claires.</param>
        /// <param name="boutonsFonces">De même pour les boutons de la barre de navigation.</param>
        void PoserLesBarres(bool visibles, bool heureFoncee, bool boutonsFonces);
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

        /// <summary>Fait relire le système à toute l'interface.</summary>
        internal static void Relire() => Relu?.Invoke();

#if UNITY_EDITOR
        // L'éditeur entre en Play Mode sans recharger le domaine (client/README.md, « Réglages du projet »). Les
        // abonnements du constructeur statique restent : il ne se rejoue pas.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreAZero()
        {
            _courant = new SystemeDuTelephone();
            Relu = null;
        }
#endif
    }

    /// <summary>
    /// Le système du téléphone. Unity 6000.3 n'expose ni le réglage des animations, ni la hauteur du
    /// clavier, ni les coins de l'écran, ni les barres du système : c'est par JNI. Hors d'Android, le mode clair, les
    /// animations, aucun clavier, des coins inconnus, et pas de barres.
    /// </summary>
    public sealed class SystemeDuTelephone : ISysteme
    {
        ClavierDAndroid _clavier;
        bool _barresVisibles;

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
        public Rect ZoneSure => _barresVisibles
            ? Interface.ZoneSure.HorsDesBarres(Screen.safeArea, TailleDeLEcran, FenetreDAndroid.EpaisseurDesBarres())
            : Screen.safeArea;

        /// <inheritdoc/>
        public float HauteurDuClavier =>
            Application.platform == RuntimePlatform.Android ? (_clavier ??= new ClavierDAndroid()).Hauteur : 0f;

        /// <inheritdoc/>
        public float? RayonDesCoins =>
            Application.platform == RuntimePlatform.Android ? CoinsDAndroid.PlusGrandRayon() : null;

        /// <inheritdoc/>
        public void PoserLesBarres(bool visibles, bool heureFoncee, bool boutonsFonces)
        {
            if (Application.platform != RuntimePlatform.Android)
                return;
            _barresVisibles = visibles;
            FenetreDAndroid.PoserLesBarres(visibles, heureFoncee, boutonsFonces);
        }
    }
}
