using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Ce que les doigts touchent de la carte (spec UX §7.2) : tout l'écran, sous le reste de l'interface. Elle
    /// les donne à la <see cref="CameraDeCarte"/>, avec sa hauteur et le temps qui passe. Un doigt posé sur un
    /// élément qui capte le toucher ne lui parvient pas. Ni tap, ni double tap, ni appui long : rien ne leur
    /// répond.
    /// </summary>
    public sealed class SurfaceDeLaCarte : VisualElement
    {
        readonly CameraDeCarte _camera;
        readonly HashSet<int> _doigts = new HashSet<int>();

        /// <summary>La surface de cette caméra, qu'elle mène tant qu'elle est dans un panneau.</summary>
        public SurfaceDeLaCarte(CameraDeCarte camera)
        {
            _camera = camera;
            AddToClassList("calque");
            RegisterCallback<PointerDownEvent>(Poser);
            RegisterCallback<PointerMoveEvent>(Bouger);
            // Leur position est ignorée : l'Input System y met celle du dernier doigt qui a bougé
            // (InputSystemProvider.OnClickPerformed, Input System 1.20.1).
            RegisterCallback<PointerUpEvent>(levee => Lever(levee.pointerId));
            RegisterCallback<PointerCancelEvent>(reprise => Lever(reprise.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(perte => Lever(perte.pointerId));
            RegisterCallback<GeometryChangedEvent>(_ => SuivreLaHauteur());
            RegisterCallback<AttachToPanelEvent>(_ => Application.focusChanged += SurLeFocus);
            RegisterCallback<DetachFromPanelEvent>(_ => Application.focusChanged -= SurLeFocus);
            // À chaque image, retour en cours ou non : le premier pas d'un retour ne compte que la sienne.
            schedule.Execute(temps => _camera.Avancer(temps.deltaTime)).Every(0);
        }

        void Poser(PointerDownEvent appui)
        {
            this.CapturePointer(appui.pointerId);
            _doigts.Add(appui.pointerId);
            var (x, y) = DepuisLeCentre(appui);
            _camera.Poser(appui.pointerId, x, y);
        }

        void Bouger(PointerMoveEvent geste)
        {
            var (x, y) = DepuisLeCentre(geste);
            _camera.Bouger(geste.pointerId, x, y);
        }

        void Lever(int doigt)
        {
            if (!_doigts.Remove(doigt))
                return;
            this.ReleasePointer(doigt);
            _camera.Lever(doigt);
        }

        // L'Input System oublie alors ses doigts sans envoyer leur levée (InputSystemProvider.OnFocusChanged) :
        // resté posé, l'un d'eux ferait un pincement du prochain glissement.
        void SurLeFocus(bool auPremierPlan)
        {
            if (auPremierPlan)
                return;
            foreach (var doigt in _doigts.ToArray())
                Lever(doigt);
        }

        // La caméra refuse 0 et NaN, les hauteurs d'avant la mise en page et d'un élément masqué.
        void SuivreLaHauteur()
        {
            if (layout.height > 0f)
                _camera.Hauteur = layout.height;
        }

        // Une unité du panneau vaut 1 dp (client/README.md, « La scène »).
        (double X, double Y) DepuisLeCentre(IPointerEvent geste)
        {
            var place = (Vector2)geste.localPosition - layout.size / 2f;
            return (place.x, place.y);
        }
    }
}
