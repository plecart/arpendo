using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un doigt sur un panneau : les événements d'un toucher, à la place de ceux de l'écran. Deux doigts à la
    /// fois se distinguent par leur numéro (<see cref="Touch.fingerId"/>).
    /// </summary>
    static class Doigt
    {
        /// <summary>Appuie et relâche au même endroit.</summary>
        public static void Toucher(IPanel panneau, Vector2 place)
        {
            Poser(panneau, place);
            Lever(panneau, place);
        }

        /// <summary>Appuie, bouge de point en point, et reste posé.</summary>
        public static void Glisser(IPanel panneau, Vector2 depart, params Vector2[] points)
        {
            Poser(panneau, depart);
            foreach (var point in points)
                Bouger(panneau, point);
        }

        public static void Poser(IPanel panneau, Vector2 place, int doigt = 0) => Envoyer(panneau, PointerDownEvent.GetPooled(Toucher(place, TouchPhase.Began, doigt)));

        public static void Bouger(IPanel panneau, Vector2 place, int doigt = 0) => Envoyer(panneau, PointerMoveEvent.GetPooled(Toucher(place, TouchPhase.Moved, doigt)));

        public static void Lever(IPanel panneau, Vector2 place, int doigt = 0) => Envoyer(panneau, PointerUpEvent.GetPooled(Toucher(place, TouchPhase.Ended, doigt)));

        /// <summary>Le système reprend le geste.</summary>
        public static void Reprendre(IPanel panneau, Vector2 place, int doigt = 0) => Envoyer(panneau, PointerCancelEvent.GetPooled(Toucher(place, TouchPhase.Canceled, doigt)));

        static Touch Toucher(Vector2 place, TouchPhase phase, int doigt) => new Touch { position = place, phase = phase, fingerId = doigt };

        static void Envoyer(IPanel panneau, EventBase evenement)
        {
            using (evenement)
                panneau.visualTree.SendEvent(evenement);
        }
    }
}
