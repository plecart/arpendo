using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Arpendo.Client
{
    /// <summary>
    /// Le rythme du rendu, une fois la carte ouverte : 30 images par seconde tant que l'écran change, une par
    /// seconde après une seconde sans changement, pour la batterie. L'application, elle, tourne toujours à 30.
    /// </summary>
    /// <remarks>
    /// Il s'éveille de lui-même au doigt, à la caméra, à une transition d'interface, à un texte qui change et à
    /// la relecture du système, dont le retour au premier plan. Tout autre changement à l'écran appelle
    /// <see cref="Reveiller"/> ; oublié, il se voit en une seconde au pire.
    /// </remarks>
    public sealed class RythmeDuRendu : MonoBehaviour
    {
        const int ImagesParSeconde = 30;
        const double DelaiDuRepos = 1;

        // L'horloge réelle : celle de l'image n'aurait pas encore compté une mise en arrière-plan au réveil.
        static double _dernierReveil;

        int _cadenceDAvant;
        VisualElement _racine;

        /// <summary>L'écran change : il se rend à chaque image, encore une seconde. Sans effet avant l'ouverture
        /// de la carte.</summary>
        public static void Reveiller() => _dernierReveil = Time.realtimeSinceStartupAsDouble;

        /// <summary>Suit ce qui change à l'écran. À appeler une fois.</summary>
        /// <param name="racine">La racine de l'interface.</param>
        /// <param name="camera">La caméra de la carte.</param>
        public void Suivre(VisualElement racine, CameraDeCarte camera)
        {
            _racine = racine;
            // En descente : un élément qui arrête l'événement ne le cache pas à la racine. Celui d'une transition
            // ne fait que remonter.
            racine.RegisterCallback<PointerDownEvent>(_ => Reveiller(), TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerMoveEvent>(_ => Reveiller(), TrickleDown.TrickleDown);
            racine.RegisterCallback<ChangeEvent<string>>(_ => Reveiller(), TrickleDown.TrickleDown);
            racine.RegisterCallback<TransitionRunEvent>(_ => Reveiller());
            camera.Changee += Reveiller;
            Systeme.Suivre(racine, Reveiller);
        }

        void Awake()
        {
            _cadenceDAvant = Application.targetFrameRate;
            Application.targetFrameRate = ImagesParSeconde;
            Reveiller();
        }

        void Update()
        {
            if (UnDoigtEstCapture())
                Reveiller();
            var auRepos = Time.realtimeSinceStartupAsDouble - _dernierReveil > DelaiDuRepos;
            OnDemandRendering.renderFrameInterval = auRepos ? ImagesParSeconde : 1;
        }

        // L'élément qui capture un doigt reçoit seul ses mouvements : la racine ne les voit pas passer.
        bool UnDoigtEstCapture()
        {
            for (var doigt = 0; doigt < PointerId.maxPointers; doigt++)
                if (_racine.panel?.GetCapturingElement(doigt) != null)
                    return true;
            return false;
        }

        void OnDestroy()
        {
            Application.targetFrameRate = _cadenceDAvant;
            OnDemandRendering.renderFrameInterval = 1;
        }
    }
}
