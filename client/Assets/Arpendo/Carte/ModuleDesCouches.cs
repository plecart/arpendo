using System.Collections.Generic;
using System.Linq;
using Mapbox.BaseModule.Data.Interfaces;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using Mapbox.VectorModule.ComponentSystem;
using Mapbox.VectorModule.Unity;

namespace Arpendo.Carte
{
    /// <summary>
    /// Le module vectoriel de la carte, sur les couches de <see cref="ReglagesCarte"/>.
    /// <c>MapboxComponentsModuleScript</c> ne laisse choisir ses couches que par l'inspecteur (champ
    /// privé) : cette sous-classe les reçoit du code, puis construit le module par la méthode du SDK.
    /// </summary>
    public sealed class ModuleDesCouches : MapboxComponentsModuleScript
    {
        /// <summary>Les couches à dessiner. À poser avant le démarrage de la carte.</summary>
        internal IReadOnlyList<LayerVisualizerConstructor> Couches;

        /// <inheritdoc />
        public override ILayerModule ConstructModule(MapService service, IMapInformation mapInformation, UnityContext unityContext)
        {
            var parCoucheVectorielle = Couches
                .Select(couche => couche.ConstructLayerVisualizer(mapInformation, unityContext))
                .GroupBy(visualiseur => visualiseur.VectorLayerName)
                .ToDictionary(groupe => groupe.Key, groupe => groupe.ToList());
            ModuleImplementation = GetVectorLayerModule(mapInformation, unityContext, service, parCoucheVectorielle);
            return ModuleImplementation;
        }
    }
}
