using System.Collections.Generic;
using UnityEngine;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un hexagone, la pointe en haut (spec UX §1.3), sur tout son rectangle : la forme d'un joueur, et de ce qui se
    /// touche sur la carte. Seul l'hexagone est à lui : un doigt posé dans un coin du rectangle passe à côté (§1.4).
    /// </summary>
    public sealed class SurfaceHexagonale : Polygone
    {
        /// <param name="classe">La classe USS, qui donne sa taille et ses couleurs.</param>
        public SurfaceHexagonale(string classe) : base("hexagone", classe)
        {
        }

        /// <summary>
        /// Les six sommets, de la pointe haute dans le sens des aiguilles d'une montre, tous ses bords rentrés de
        /// <paramref name="retrait"/>. Fonction pure.
        /// </summary>
        /// <param name="taille">La taille du rectangle qui l'entoure, celle d'un hexagone régulier.</param>
        /// <param name="retrait">L'écart de chaque bord au bord de la surface.</param>
        public static Vector2[] Sommets(Vector2 taille, float retrait)
        {
            var centre = taille / 2f;
            // Le bord est à une demi-largeur du centre : l'en rapprocher réduit tout dans la même proportion.
            var (x, y) = (centre.x - retrait, centre.y * (1f - retrait / centre.x));
            return new[]
            {
                centre + new Vector2(0f, -y), centre + new Vector2(x, -y / 2f), centre + new Vector2(x, y / 2f),
                centre + new Vector2(0f, y), centre + new Vector2(-x, y / 2f), centre + new Vector2(-x, -y / 2f),
            };
        }

        /// <inheritdoc/>
        public override bool ContainsPoint(Vector2 localPoint)
        {
            // Du centre au bord, de 0 à 1 dans chaque sens : le bord oblique perd en hauteur la moitié de ce qu'il gagne en
            // largeur.
            var (demi, depuisLeCentre) = (layout.size / 2f, localPoint - layout.size / 2f);
            var (x, y) = (Mathf.Abs(depuisLeCentre.x) / demi.x, Mathf.Abs(depuisLeCentre.y) / demi.y);
            return x <= 1f && y <= 1f - x / 2f;
        }

        /// <inheritdoc/>
        protected override IReadOnlyList<Vector2> SommetsRentres(float retrait) => Sommets(contentRect.size, retrait);
    }
}
