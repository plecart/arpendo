using System;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Garde ce qui vient de paraître d'un appui destiné à ce qu'il remplace, à la même place : le second d'un double
    /// appui. Le lecteur d'écran, qui active un élément qu'il a lu, n'attend pas.
    /// </summary>
    static class DoubleAppui
    {
        // Au-dessus du délai de double appui d'Android, 300 ms (ViewConfiguration.DOUBLE_TAP_TIMEOUT).
        const int SurditeMs = 500;

        /// <summary>
        /// Rend <paramref name="element"/>, et tout ce qu'il porte, sourd aux doigts les 500 ms qui suivent chacune de ses
        /// entrées dans un panneau. Un doigt déjà posé ne l'appuie pas non plus. Son aspect ne change pas.
        /// </summary>
        /// <returns>De quoi recommencer : son contenu vient d'être remplacé.</returns>
        public static Action Ignorer(VisualElement element)
        {
            var sourd = false;
            IVisualElementScheduledItem fin = null;
            void Commencer()
            {
                sourd = true;
                fin?.Pause();
                // Par le planificateur : une image qui dure retarde la fin d'autant, et l'appui qu'elle a fait attendre passe
                // avant elle.
                (fin = element.schedule.Execute(() => sourd = false)).ExecuteLater(SurditeMs);
            }

            element.RegisterCallback<AttachToPanelEvent>(_ => Commencer());
            element.RegisterCallback<PointerDownEvent>(appui =>
            {
                if (!sourd)
                    return;
                appui.StopImmediatePropagation();
                element.focusController.IgnoreEvent(appui);
            }, TrickleDown.TrickleDown);
            return Commencer;
        }
    }
}
