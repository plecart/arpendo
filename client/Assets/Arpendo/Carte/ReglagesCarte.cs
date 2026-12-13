using System.Collections.Generic;
using Mapbox.VectorModule.Unity;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// Les réglages de la carte du SDK : des instances de ses types et des matériaux, assets du
    /// projet produits par <c>ProductionDeLaCarte.Produire()</c>, jamais copiés du SDK (issue #156,
    /// décision 6). <see cref="CarteMapbox"/> les lit par <c>Resources.Load</c>.
    /// </summary>
    public sealed class ReglagesCarte : ScriptableObject
    {
        /// <summary>Le matériau des tuiles du fond de carte.</summary>
        public Material Sol;

        /// <summary>Les couches vectorielles de l'essai : routes, zones et bâti.</summary>
        public List<LayerVisualizerConstructor> Couches;

        /// <summary>
        /// Selon le zoom, la largeur d'une tuile web en mètres, d'où la caméra du SDK tire sa
        /// distance au centre de la vue.
        /// </summary>
        public AnimationCurveContainer DistanceDeLaCamera;
    }
}
