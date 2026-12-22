using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le cadre où vit tout ce qui se lit ou se touche, hors des encoches et des barres du système (spec
    /// UX §2.3) : il remplit son parent, et ses marges intérieures en écartent son contenu.
    /// </summary>
    public sealed class ZoneSure : VisualElement
    {
        /// <summary>Un cadre vide.</summary>
        public ZoneSure()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("zone-sure");
            RegisterCallback<GeometryChangedEvent>(_ => Appliquer());
            Systeme.Suivre(this, Appliquer);
        }

        /// <summary>Les marges qui ramènent l'écran à sa zone sûre, en unités du panneau. Fonction pure.</summary>
        /// <param name="zone">La zone sûre en pixels, origine en bas à gauche (<see cref="Screen.safeArea"/>).</param>
        /// <param name="ecran">La taille de l'écran, en pixels.</param>
        /// <param name="pixelsParUnite">Les pixels par unité du panneau, au-dessus de 0.</param>
        public static (float Haut, float Droite, float Bas, float Gauche) Marges(Rect zone, Vector2 ecran, float pixelsParUnite) =>
            ((ecran.y - zone.yMax) / pixelsParUnite, (ecran.x - zone.xMax) / pixelsParUnite, zone.yMin / pixelsParUnite, zone.xMin / pixelsParUnite);

        void Appliquer()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            if (pixelsParUnite <= 0f)
                return;
            var systeme = Systeme.Courant;
            (style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft) =
                Marges(systeme.ZoneSure, systeme.TailleDeLEcran, pixelsParUnite);
        }
    }
}
