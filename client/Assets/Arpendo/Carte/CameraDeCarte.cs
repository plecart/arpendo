using Mapbox.BaseModule.Utilities;
using Mapbox.Example.Scripts.MapInput;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La caméra 3D du SDK, qui place la caméra sur la vue de la carte puis la déplace au doigt.
    /// <c>Moving3dCameraBehaviour</c> ne laisse régler son cœur que par l'inspecteur (champ privé) :
    /// cette sous-classe le reçoit du code.
    /// </summary>
    public sealed class CameraDeCarte : MapCameraBehaviour<Moving3dCamera>
    {
        Moving3dCamera _coeur;

        /// <inheritdoc />
        public override Moving3dCamera Core => _coeur;

        /// <summary>
        /// Règle la caméra. À appeler sur un objet inactif : <c>Awake</c> s'abonne à la carte.
        /// </summary>
        /// <param name="carte">La carte dont la caméra suit la vue.</param>
        /// <param name="camera">La caméra à placer.</param>
        /// <param name="distance">La distance de la caméra au centre de la vue selon le zoom.</param>
        internal void Regler(MapBehaviourCore carte, Camera camera, AnimationCurveContainer distance)
        {
            MapBehaviour = carte;
            Camera = camera;
            _coeur = new Moving3dCamera { CameraCurve = distance };
        }
    }
}
