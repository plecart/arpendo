using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Les doigts posés sur une vue qui ne répond pas : elle vient de paraître, elle se ferme, ou une autre la couvre.</summary>
    static class DoigtsPoses
    {
        /// <summary>
        /// Tant que <paramref name="sourde"/> rend vrai, un doigt qui se pose sur <paramref name="vue"/> ou sur ce qu'elle
        /// contient n'y fait rien, et ne lui donne pas le focus.
        /// </summary>
        public static void Ignorer(VisualElement vue, Func<bool> sourde) => vue.RegisterCallback<PointerDownEvent>(appui =>
        {
            if (!sourde())
                return;
            appui.StopImmediatePropagation();
            vue.focusController.IgnoreEvent(appui);
        }, TrickleDown.TrickleDown);

        /// <summary>
        /// Annule le geste des doigts posés sur <paramref name="vue"/> et sur ce qu'elle contient, comme le système qui
        /// le reprend : en se levant, aucun n'appuiera.
        /// </summary>
        /// <remarks>
        /// Un bouton garde son doigt jusqu'au bout, même intouchable, et <c>ReleasePointer</c> n'agit qu'à l'événement
        /// suivant, le doigt levé compris : l'appui part encore (mesuré le 1er janvier 2027, Unity 6000.3.30f1).
        /// </remarks>
        public static void Annuler(VisualElement vue)
        {
            for (var doigt = 0; doigt < PointerId.touchPointerCount; doigt++)
            {
                if (!(vue.panel?.GetCapturingElement(PointerId.touchPointerIdBase + doigt) is VisualElement tenu) || !vue.Contains(tenu))
                    continue;
                using var annulation = PointerCancelEvent.GetPooled(new Touch { fingerId = doigt, phase = TouchPhase.Canceled });
                annulation.target = tenu;
                tenu.SendEvent(annulation);
            }
        }
    }
}
