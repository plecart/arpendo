using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Où sont les doigts à cette image, lus sur l'écran tactile et non dans les événements du panneau.</summary>
    public static class EcranTactile
    {
        /// <summary>Lit un doigt.</summary>
        /// <param name="doigt">Son identifiant dans les événements d'UI Toolkit.</param>
        /// <returns>S'il est posé, et sa place en pixels, origine en haut à gauche ; <c>null</c> sans écran
        /// tactile, et pour tout autre pointeur, comme la souris de l'éditeur.</returns>
        public static (bool Pose, Vector2 Pixels)? Lire(int doigt)
        {
            var ecran = Touchscreen.current;
            // UI Toolkit numérote les touchers dans l'ordre de l'Input System, après la souris.
            var rang = doigt - PointerId.touchPointerIdBase;
            if (ecran == null || rang < 0 || rang >= ecran.touches.Count)
                return null;
            var toucher = ecran.touches[rang];
            var place = toucher.position.ReadValue();
            return (toucher.press.isPressed, new Vector2(place.x, Screen.height - place.y));
        }
    }
}
