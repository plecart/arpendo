using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Où sont les doigts à cette image, lus sur l'écran tactile et non dans les événements du panneau.</summary>
    public static class EcranTactile
    {
        /// <summary>Lit un doigt.</summary>
        /// <param name="doigt">Son identifiant dans les événements d'UI Toolkit.</param>
        /// <param name="panneau">Le panneau où dire ses places.</param>
        /// <returns>Quand son dernier toucher a commencé, qui le distingue du précédent : le système peut réemployer
        /// un <see cref="TouchControl.touchId"/> ; s'il est posé ; où ce toucher a commencé, et où il est, ou s'est
        /// levé. <c>null</c> sans écran tactile, et pour tout autre pointeur, comme la souris de l'éditeur.</returns>
        public static (double Debut, bool Pose, Vector2 Depart, Vector2 Place)? Lire(int doigt, IPanel panneau)
        {
            var ecran = Touchscreen.current;
            // UI Toolkit numérote les touchers dans l'ordre de l'Input System, après la souris.
            var rang = doigt - PointerId.touchPointerIdBase;
            if (ecran == null || rang < 0 || rang >= ecran.touches.Count)
                return null;
            var toucher = ecran.touches[rang];
            return (
                toucher.startTime.ReadValue(),
                toucher.press.isPressed,
                DansLePanneau(toucher.startPosition, panneau),
                DansLePanneau(toucher.position, panneau));
        }

        /// <summary>Où est le doigt d'un événement : sur l'écran tactile, sinon là où le dit l'événement.</summary>
        /// <param name="geste">L'événement.</param>
        /// <param name="panneau">Le panneau qui l'a reçu.</param>
        public static Vector2 Place(IPointerEvent geste, IPanel panneau) => Lire(geste.pointerId, panneau)?.Place ?? (Vector2)geste.position;

        static Vector2 DansLePanneau(Vector2Control place, IPanel panneau)
        {
            var pixels = place.ReadValue();
            return RuntimePanelUtils.ScreenToPanel(panneau, new Vector2(pixels.x, Screen.height - pixels.y));
        }
    }
}
