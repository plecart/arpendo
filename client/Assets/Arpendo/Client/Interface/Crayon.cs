using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que les dessins de l'interface ajoutent au <see cref="Painter2D"/>.</summary>
    static class Crayon
    {
        /// <summary>Trace un contour fermé, à remplir ou à suivre d'un trait.</summary>
        public static void TracerLeContour(this Painter2D crayon, IReadOnlyList<Vector2> sommets)
        {
            crayon.BeginPath();
            crayon.MoveTo(sommets[0]);
            for (var rang = 1; rang < sommets.Count; rang++)
                crayon.LineTo(sommets[rang]);
            crayon.ClosePath();
        }
    }
}
