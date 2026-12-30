using System;
using System.Collections.Generic;
using System.Linq;
using H3;
using H3.Algorithms;
using H3.Extensions;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// La grille H3, par <c>pocketken.H3</c> : le contour d'une tuile et ses voisines, rien d'autre. Seul fichier qui
    /// référence la bibliothèque (ADR client-11, « Décision », point 1).
    /// </summary>
    internal static class GrilleH3
    {
        // La résolution des tuiles (cadrage §4.1).
        const int Resolution = 10;

        /// <summary>Les sommets d'une tuile, dans l'ordre du contour : six, ou cinq pour un pentagone.</summary>
        /// <param name="tuile">L'index de la tuile.</param>
        /// <returns>Les sommets, en degrés.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tuile"/> n'est pas l'index d'une cellule de
        /// résolution 10.</exception>
        public static IReadOnlyList<PointDeCarte> Contour(ulong tuile) => Cellule(tuile).GetCellBoundaryVertices()
            .Select(sommet => new PointDeCarte(sommet.LatitudeDegrees, sommet.LongitudeDegrees)).ToArray();

        /// <summary>Les tuiles qui touchent une tuile, sans elle : six, ou cinq autour d'un pentagone.</summary>
        /// <param name="tuile">L'index de la tuile.</param>
        /// <returns>Leurs index, sans ordre.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="tuile"/> n'est pas l'index d'une cellule de
        /// résolution 10.</exception>
        public static IReadOnlyList<ulong> Voisines(ulong tuile)
        {
            Span<H3Index> disque = stackalloc H3Index[Rings.MaxGridDiskSize(1)];
            var nombre = Cellule(tuile).GridDisk(1, disque);
            var voisines = new List<ulong>(nombre - 1);
            foreach (var cellule in disque.Slice(0, nombre))
            {
                if ((ulong)cellule != tuile)
                    voisines.Add((ulong)cellule);
            }
            return voisines;
        }

        static H3Index Cellule(ulong tuile)
        {
            var cellule = new H3Index(tuile);
            return cellule.IsValidCell && cellule.Resolution == Resolution
                ? cellule
                : throw new ArgumentOutOfRangeException(nameof(tuile), tuile, "L'index d'une tuile est celui d'une cellule H3 de résolution 10.");
        }
    }
}
