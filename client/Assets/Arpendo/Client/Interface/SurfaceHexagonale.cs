using System.Collections.Generic;
using UnityEngine;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un hexagone dessiné (<see cref="Hexagone"/>), à la largeur de son rectangle et en son milieu : la forme d'un
    /// joueur, de ce qui se touche sur la carte, et d'une puce. Seul l'hexagone est à lui : un doigt posé dans un coin du rectangle
    /// passe à côté (spec UX §1.4).
    /// </summary>
    public sealed class SurfaceHexagonale : Polygone
    {
        /// <param name="classe">La classe USS, qui donne sa taille et ses couleurs.</param>
        public SurfaceHexagonale(string classe) : base("hexagone", classe)
        {
        }

        /// <inheritdoc/>
        public override bool ContainsPoint(Vector2 localPoint) => Hexagone.Contient(localPoint - new Vector2(0f, Haut(layout.size, 0f).y), layout.width);

        /// <inheritdoc/>
        protected override IReadOnlyList<Vector2> SommetsRentres(float retrait) => Sommets(contentRect.size, retrait);

        /// <summary>Ses six sommets, ses bords rentrés d'autant. Fonction pure.</summary>
        /// <param name="taille">La taille du rectangle qui l'entoure.</param>
        /// <param name="retrait">L'écart de chaque bord au bord de la surface.</param>
        public static Vector2[] Sommets(Vector2 taille, float retrait) => Hexagone.Sommets(Haut(taille, retrait), taille.x - 2f * retrait);

        // Sa pointe haute. La spec arrondit les hauteurs au dp, 62 pour 54 : régulier, il finit à moins de 0,2 dp du rectangle.
        static Vector2 Haut(Vector2 taille, float retrait) => taille / 2f + (taille.x / 2f - retrait) * Hexagone.Hauteur * Vector2.down;
    }
}
