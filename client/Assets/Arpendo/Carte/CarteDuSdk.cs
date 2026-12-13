using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using Mapbox.Example.Scripts.Map;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La carte du SDK, réglée par le code avant son démarrage. <c>MapboxMapBehaviour</c> ne laisse
    /// renseigner son matériau de tuile que par l'inspecteur (champ protégé) : cette sous-classe
    /// l'ouvre à <see cref="CarteMapbox"/>.
    /// </summary>
    public sealed class CarteDuSdk : MapboxMapBehaviour
    {
        /// <summary>
        /// Règle la carte. À appeler avant son <c>Start</c>, qui l'initialise sur ces réglages.
        /// </summary>
        /// <param name="vue">Le centre, le zoom, l'inclinaison et l'échelle de départ.</param>
        /// <param name="sol">Le matériau des tuiles du fond de carte.</param>
        internal void Regler(MapInformation vue, Material sol)
        {
            MapInformation = vue;
            UnityContext = new UnityContext { MapRoot = transform };
            _defaultTileMaterial = sol;
        }
    }
}
