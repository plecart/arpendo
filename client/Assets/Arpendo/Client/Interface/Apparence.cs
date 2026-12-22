using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le mode clair ou sombre et les animations, qui suivent les réglages du système et rien d'autre
    /// (spec UX §1.5, §1.6). Chacun est une classe sur la racine de l'interface, que sa feuille de
    /// jetons attend : les vues, qui ne lisent que des variables, changent sans être recréées.
    /// </summary>
    public static class Apparence
    {
        /// <summary>La classe du mode sombre, celle de <c>Jetons/Sombre.uss</c>.</summary>
        public const string ClasseSombre = "sombre";

        /// <summary>La classe des animations coupées, celle de <c>Jetons/SansAnimation.uss</c>.</summary>
        public const string ClasseSansAnimation = "sans-animation";

        // Configuration.UI_MODE_NIGHT_MASK et UI_MODE_NIGHT_YES :
        // https://developer.android.com/reference/android/content/res/Configuration
        const int MasqueDeNuit = 0x30;
        const int Nuit = 0x20;

        static bool AnimationsCoupees => Systeme.Courant.EchelleDesAnimations == 0f;

        /// <summary>Vrai si <paramref name="uiMode"/> demande le mode sombre ; un mode non défini est clair.</summary>
        public static bool EstSombre(int uiMode) => (uiMode & MasqueDeNuit) == Nuit;

        /// <summary>La durée d'une transition, en millisecondes : 0 quand le système coupe les animations.</summary>
        public static int Duree(int millisecondes) => AnimationsCoupees ? 0 : millisecondes;

        /// <summary>Fait suivre le système à <paramref name="racine"/>, tant qu'elle est dans un panneau.</summary>
        public static void Suivre(VisualElement racine) => Systeme.Suivre(racine, () =>
        {
            racine.EnableInClassList(ClasseSombre, EstSombre(Systeme.Courant.UiMode));
            racine.EnableInClassList(ClasseSansAnimation, AnimationsCoupees);
        });
    }
}
