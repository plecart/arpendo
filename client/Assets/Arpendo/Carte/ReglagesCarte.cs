using System.Collections.Generic;
using Mapbox.VectorModule.Unity;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// Les réglages de la carte du SDK : des instances de ses types et des matériaux, assets du
    /// projet produits par <c>ProductionDeLaCarte.Produire()</c>, jamais copiés du SDK (issue #156,
    /// décision 6), et une référence à son logo. <see cref="CarteMapbox"/> les lit par <c>Resources.Load</c>.
    /// </summary>
    public sealed class ReglagesCarte : ScriptableObject
    {
        /// <summary>Le matériau des tuiles du fond de carte.</summary>
        public Material Sol;

        /// <summary>Les couches vectorielles : routes, eau et bâti.</summary>
        public List<LayerVisualizerConstructor> Couches;

        /// <summary>Les matériaux d'un paquet de tuiles : celui des tuiles à prendre, puis, pour les tuiles possédées, un par
        /// aplat, dans l'ordre d'<see cref="Domaine.Carte.AplatDeTuile"/>.</summary>
        public Material[] Tuiles;

        /// <summary>Ceux de la tuile capturée le temps de son animation, dans le même ordre.</summary>
        public Material[] TuileCapturee;

        /// <summary>Le logo de l'attribution, celui du paquet du SDK (spec UX §7.0).</summary>
        public Texture2D Logo;
    }
}
