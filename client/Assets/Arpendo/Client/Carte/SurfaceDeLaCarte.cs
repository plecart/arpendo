using System.Collections.Generic;
using Arpendo.Client.Interface;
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
        // Les doigts à la surface, et le début du toucher de chacun sur l'écran tactile, null sans lui : un doigt reposé en
        // commence un autre.
        readonly Dictionary<int, double?> _suivis = new Dictionary<int, double?>();
        // Par doigt, le début du dernier toucher que l'écran a dit levé, à une image précédente.
        readonly double?[] _leves = new double?[PointerId.maxPointers];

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
            schedule.Execute(temps =>
            {
                SuivreLesDoigts();
                _camera.Avancer(temps.deltaTime);
            }).Every(0);
        }

        /// <summary>
        /// Prend à un contrôle, qui en perd la capture, le doigt qui y a glissé de
        /// <see cref="CameraDeCarte.SeuilDeGlissement"/> : la carte le suit à partir de là.
        /// </summary>
        /// <param name="geste">Le mouvement qui passe le seuil.</param>
        internal void Prendre(PointerMoveEvent geste)
        {
            var (x, y) = Accueillir(geste);
            _camera.PoserEnGlissant(geste.pointerId, x, y);
        }

        void Poser(PointerDownEvent appui)
        {
            var (x, y) = Accueillir(appui);
            _camera.Poser(appui.pointerId, x, y);
        }

        // Rend la place du doigt. Celle de l'événement n'est pas sûre : l'appui d'un doigt reposé où il s'était levé
        // porte celle du dernier doigt qui a bougé (InputSystemProvider.OnClickPerformed).
        (double X, double Y) Accueillir(IPointerEvent geste)
        {
            MettreEnPlace();
            this.CapturePointer(geste.pointerId);
            _suivis[geste.pointerId] = EcranTactile.Lire(geste.pointerId, panel)?.Debut;
            return DepuisLeCentre(EcranTactile.Place(geste, panel));
        }

        void Bouger(PointerMoveEvent geste)
        {
            // SuivreLesDoigts le mène.
            if (EcranTactile.Lire(geste.pointerId, panel) != null)
                return;
            var (x, y) = DepuisLeCentre(geste.position);
            _camera.Bouger(geste.pointerId, x, y);
        }

        // Les événements disent à qui est un doigt, l'écran tactile où il est et s'il est encore posé : quand une
        // image traîne, l'Input System mélange ceux qu'elle a accumulés, par un tri instable
        // (InputSystemProvider.Update, Input System 1.20.1), et la carte zoomait à fond.
        void SuivreLesDoigts()
        {
            MettreEnPlace();
            for (var doigt = 0; doigt < PointerId.maxPointers; doigt++)
            {
                if (!(EcranTactile.Lire(doigt, panel) is (var debut, false, _, _)))
                    continue;
                if (_suivis.ContainsKey(doigt))
                    Lever(doigt);
                // Un contrôle qui a reçu la levée avant l'appui le garderait. Une image de plus : la levée d'un tap peut
                // n'arriver qu'à la suivante.
                else if (debut == _leves[doigt])
                    panel.ReleasePointer(doigt);
                _leves[doigt] = debut;
            }
        }

        // Avant tout doigt qui arrive ou s'en va : la caméra commence alors un geste neuf, qu'une place de l'image
        // précédente fausserait.
        void MettreEnPlace()
        {
            var places = new List<(int, double, double)>();
            foreach (var (doigt, suivi) in _suivis)
            {
                if (!(EcranTactile.Lire(doigt, panel) is (var debut, _, _, var place)) || debut != suivi)
                    continue;
                var (x, y) = DepuisLeCentre(place);
                places.Add((doigt, x, y));
            }
            _camera.Bouger(places);
        }

        void Lever(int doigt)
        {
            MettreEnPlace();
            _suivis.Remove(doigt);
            this.ReleasePointer(doigt);
            _camera.Lever(doigt);
        }

        // Ceux des contrôles compris : un doigt oublié y mènerait le tap suivant.
        void LeverTous()
        {
            for (var doigt = 0; doigt < PointerId.maxPointers; doigt++)
                panel.ReleasePointer(doigt);
            _suivis.Clear();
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
        (double X, double Y) DepuisLeCentre(Vector2 dansLePanneau)
        {
            var place = this.WorldToLocal(dansLePanneau) - layout.size / 2f;
            return (place.x, place.y);
        }
    }
}
