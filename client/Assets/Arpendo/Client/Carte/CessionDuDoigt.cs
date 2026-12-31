using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Un contrôle posé sur la carte ne garde que le tap (spec UX §7.2.1, « Le geste ») : un doigt qui y glisse
    /// de <see cref="CameraDeCarte.SeuilDeGlissement"/> passe à la <see cref="SurfaceDeLaCarte"/>, et le contrôle
    /// ne s'actionne pas. Un enfant qui capture ses doigts, comme un bouton, prend la sienne. Sous le contrôle, ce n'est
    /// pas toujours la carte : la mention Mapbox reste au-dessus du voile d'une boîte modale, et garde alors le doigt.
    /// </summary>
    public sealed class CessionDuDoigt : Manipulator
    {
        readonly SurfaceDeLaCarte _surface;
        // Où chaque doigt s'est posé en dernier ; seule la capture dit s'il est encore au contrôle.
        readonly Dictionary<int, Vector2> _poses = new Dictionary<int, Vector2>();

        /// <param name="surface">La surface qui prend les doigts.</param>
        public CessionDuDoigt(SurfaceDeLaCarte surface) => _surface = surface;

        /// <inheritdoc/>
        protected override void RegisterCallbacksOnTarget()
        {
            // En descente : un bouton arrête l'appui sur lui-même.
            target.RegisterCallback<PointerDownEvent>(Prendre, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(Suivre);
            target.RegisterCallback<PointerUpEvent>(Relacher);
        }

        /// <inheritdoc/>
        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(Prendre, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(Suivre);
            target.UnregisterCallback<PointerUpEvent>(Relacher);
        }

        // La capture, pour suivre le doigt hors du contrôle. Un enfant qui la prend, après lui, garde le doigt.
        void Prendre(PointerDownEvent appui)
        {
            _poses[appui.pointerId] = EcranTactile.Lire(appui.pointerId, target.panel)?.Depart ?? (Vector2)appui.position;
            target.CapturePointer(appui.pointerId);
        }

        void Suivre(PointerMoveEvent geste)
        {
            if (target.HasPointerCapture(geste.pointerId)
                && Vector2.Distance(EcranTactile.Place(geste, target.panel), _poses[geste.pointerId]) >= CameraDeCarte.SeuilDeGlissement
                && LaCarteEstDessous(_poses[geste.pointerId]))
                _surface.Prendre(geste);
        }

        bool LaCarteEstDessous(Vector2 place)
        {
            var calque = target;
            while (calque.parent != null && !(calque.parent is Calques))
                calque = calque.parent;
            var touches = new List<VisualElement>();
            target.panel.PickAll(place, touches);
            // Du dessus au dessous : le premier qui n'est pas du calque du contrôle.
            return touches.FirstOrDefault(element => !calque.Contains(element)) == _surface;
        }

        // Le panneau relâche de lui-même un doigt levé, pas la souris de l'éditeur.
        void Relacher(PointerUpEvent levee) => target.ReleasePointer(levee.pointerId);
    }
}
