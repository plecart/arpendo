using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le mode clair ou sombre et les animations, qui suivent les réglages du système et rien d'autre
    /// (spec UX §1.5, §1.6), et le palier de largeur de l'écran (§1.2). Chacun est une classe sur la racine
    /// de l'interface, que sa feuille de jetons attend : les vues, qui ne lisent que des variables, changent
    /// sans être recréées.
    /// </summary>
    public static class Apparence
    {
        /// <summary>La classe du mode sombre, celle de <c>Jetons/Sombre.uss</c>.</summary>
        public const string ClasseSombre = "sombre";

        /// <summary>La classe des animations coupées, celle de <c>Jetons/SansAnimation.uss</c>.</summary>
        public const string ClasseSansAnimation = "sans-animation";

        /// <summary>La classe d'un écran large, celle de <c>Jetons/GrandPalier.uss</c>.</summary>
        public const string ClasseGrandPalier = "grand-palier";

        /// <summary>La largeur, en dp, où commence le grand palier (spec UX §1.2).</summary>
        public const float LargeurDuGrandPalier = 410f;

        static bool AnimationsCoupees => Systeme.Courant.EchelleDesAnimations == 0f;

        /// <summary>La durée d'une transition, en millisecondes : 0 quand le système coupe les animations.</summary>
        public static int Duree(int millisecondes) => AnimationsCoupees ? 0 : millisecondes;

        /// <summary>
        /// Fait suivre le système et la largeur de l'écran à <paramref name="racine"/>, qui le remplit, tant
        /// qu'elle est dans un panneau.
        /// </summary>
        public static void Suivre(VisualElement racine)
        {
            Systeme.Suivre(racine, () =>
            {
                racine.EnableInClassList(ClasseSombre, Systeme.Courant.ModeSombre);
                racine.EnableInClassList(ClasseSansAnimation, AnimationsCoupees);
            });
            racine.RegisterCallback<GeometryChangedEvent>(_ => racine.EnableInClassList(ClasseGrandPalier, racine.layout.width >= LargeurDuGrandPalier));
        }
    }
}
