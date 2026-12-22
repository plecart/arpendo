using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le passage des unités d'un panneau aux pixels de l'écran, origine en haut à gauche dans les
    /// deux : celle de <see cref="VisualElement.worldBound"/> et du cadre d'un nœud d'accessibilité.
    /// </summary>
    public static class Ecran
    {
        /// <summary>
        /// Les pixels d'écran par unité du panneau de <paramref name="element"/>, ou 0 s'il n'est
        /// pas dans un panneau mis en page.
        /// </summary>
        public static float PixelsParUnite(VisualElement element)
        {
            var largeur = element.panel?.visualTree.layout.width ?? 0f;
            return largeur > 0f ? Systeme.Courant.TailleDeLEcran.x / largeur : 0f;
        }

        /// <summary>
        /// Le cadre de <paramref name="element"/> en pixels d'écran ; <see cref="Rect.zero"/> s'il
        /// n'est pas dans un panneau mis en page, ou s'il est masqué, par lui-même ou par un parent.
        /// </summary>
        public static Rect CadreALEcran(VisualElement element)
        {
            var pixelsParUnite = PixelsParUnite(element);
            return pixelsParUnite > 0f && EstAffiche(element)
                ? VersLEcran(element.worldBound, pixelsParUnite)
                : Rect.zero;
        }

        static bool EstAffiche(VisualElement element) =>
            element == null || (element.resolvedStyle.display != DisplayStyle.None && EstAffiche(element.hierarchy.parent));

        /// <summary>Un cadre du panneau, en pixels d'écran. Fonction pure.</summary>
        public static Rect VersLEcran(Rect cadre, float pixelsParUnite) =>
            new Rect(cadre.x * pixelsParUnite, cadre.y * pixelsParUnite, cadre.width * pixelsParUnite, cadre.height * pixelsParUnite);
    }
}
