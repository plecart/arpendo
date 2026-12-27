using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Ce que les doigts touchent de la carte (spec UX §7.2) : tout l'écran, sous le reste de l'interface. Elle
    /// les donne à la <see cref="CameraDeCarte"/>, avec sa hauteur et le temps qui passe. Un doigt posé sur un
    /// élément qui capte le toucher ne lui parvient que s'il le cède (<see cref="CessionDuDoigt"/>). Ni tap, ni double
    /// tap, ni appui long : rien ne leur répond.
    /// </summary>
    public sealed class SurfaceDeLaCarte : VisualElement
    {
        readonly CameraDeCarte _camera;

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
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                Application.focusChanged -= SurLeFocus;
                LeverTous();
            });
            // À chaque image, retour en cours ou non : le premier pas d'un retour ne compte que la sienne.
            schedule.Execute(temps => _camera.Avancer(temps.deltaTime)).Every(0);
        }

        /// <summary>
        /// Prend à un contrôle, qui en perd la capture, le doigt qui y a glissé de
        /// <see cref="CameraDeCarte.SeuilDeGlissement"/> : la carte le suit à partir de là.
        /// </summary>
        /// <param name="geste">Le mouvement qui passe le seuil.</param>
        internal void Prendre(PointerMoveEvent geste)
        {
            this.CapturePointer(geste.pointerId);
            var (x, y) = DepuisLeCentre(geste);
            _camera.PoserEnGlissant(geste.pointerId, x, y);
        }

        void Poser(PointerDownEvent appui)
        {
            this.CapturePointer(appui.pointerId);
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
            this.ReleasePointer(doigt);
            _camera.Lever(doigt);
        }

        // Ceux des contrôles compris : un doigt oublié y mènerait le tap suivant.
        void LeverTous()
        {
            for (var doigt = 0; doigt < PointerId.maxPointers; doigt++)
                panel.ReleasePointer(doigt);
            _camera.LeverTous();
        }

        // L'Input System oublie alors ses doigts sans envoyer leur levée (InputSystemProvider.OnFocusChanged).
        void SurLeFocus(bool auPremierPlan)
        {
            if (!auPremierPlan)
                LeverTous();
        }

        // La caméra refuse 0 et NaN, les hauteurs d'avant la mise en page et d'un élément masqué.
        void SuivreLaHauteur()
        {
            if (layout.height > 0f)
                _camera.Hauteur = layout.height;
        }

        // Une unité du panneau vaut 1 dp (client/README.md, « La scène »). La position dans le panneau : celle
        // qu'un événement donne dans l'élément est dans le contrôle, quand le doigt en vient.
        (double X, double Y) DepuisLeCentre(IPointerEvent geste)
        {
            var place = this.WorldToLocal((Vector2)geste.position) - layout.size / 2f;
            return (place.x, place.y);
        }
    }
}
