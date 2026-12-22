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

        static bool AnimationsCoupees => Systeme.Courant.EchelleDesAnimations == 0f;

        /// <summary>La durée d'une transition, en millisecondes : 0 quand le système coupe les animations.</summary>
        public static int Duree(int millisecondes) => AnimationsCoupees ? 0 : millisecondes;

        /// <summary>Fait suivre le système à <paramref name="racine"/>, tant qu'elle est dans un panneau.</summary>
        public static void Suivre(VisualElement racine) => Systeme.Suivre(racine, () =>
        {
            racine.EnableInClassList(ClasseSombre, Systeme.Courant.ModeSombre);
            racine.EnableInClassList(ClasseSansAnimation, AnimationsCoupees);
        });
    }
}
