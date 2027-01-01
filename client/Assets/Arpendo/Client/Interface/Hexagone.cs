using System.Collections.Generic;
using UnityEngine;

namespace Arpendo.Client.Interface
{
    /// <summary>L'hexagone régulier de l'interface, la pointe en haut (spec UX §1.3) : sa géométrie, en fonctions pures.</summary>
    public static class Hexagone
    {
        /// <summary>Sa hauteur, pour une largeur de 1.</summary>
        public const float Hauteur = 1.1547005f;

        /// <summary>
        /// Ses six sommets, de sa pointe haute, dans le sens des aiguilles d'une montre.
        /// </summary>
        /// <param name="haut">Sa pointe haute.</param>
        /// <param name="largeur">Sa largeur.</param>
        /// <param name="allongement">Ce dont ses deux côtés verticaux s'allongent, vers le bas.</param>
        public static Vector2[] Sommets(Vector2 haut, float largeur, float allongement = 0f)
        {
            var (demi, quart) = (largeur / 2f, largeur * Hauteur / 4f);
            var bas = 3f * quart + allongement;
            return new[]
            {
                haut, haut + new Vector2(demi, quart), haut + new Vector2(demi, bas),
                haut + new Vector2(0f, bas + quart), haut + new Vector2(-demi, bas), haut + new Vector2(-demi, quart),
            };
        }

        /// <summary>Vrai si un point est dedans, ou sur son bord.</summary>
        /// <param name="point">Le point, compté du coin haut gauche du rectangle qui l'entoure.</param>
        /// <param name="largeur">Sa largeur.</param>
        public static bool Contient(Vector2 point, float largeur)
        {
            var (x, y) = (Mathf.Abs(point.x - largeur / 2f), Mathf.Abs(point.y - largeur * Hauteur / 2f));
            // Du haut de la pointe à l'épaule, un quart de la hauteur sur une demi-largeur.
            return x <= largeur / 2f && y <= largeur * Hauteur / 2f - x * Hauteur / 2f;
        }

        /// <summary>Ce qui reste d'un polygone convexe du côté d'une droite d'où l'on en sort.</summary>
        /// <param name="polygone">Ses sommets, dans l'ordre.</param>
        /// <param name="sortie">Le sens où l'on sort, perpendiculaire à la droite.</param>
        /// <param name="seuil">La place de la droite, comptée de l'origine dans ce sens.</param>
        /// <returns>Ses sommets ; moins de trois s'il n'en reste rien.</returns>
        public static List<Vector2> Couper(IReadOnlyList<Vector2> polygone, Vector2 sortie, float seuil)
        {
            var reste = new List<Vector2>();
            for (var rang = 0; rang < polygone.Count; rang++)
            {
                var (ici, suivant) = (polygone[rang], polygone[(rang + 1) % polygone.Count]);
                var (dehors, dehorsApres) = (Vector2.Dot(ici, sortie) - seuil, Vector2.Dot(suivant, sortie) - seuil);
                if (dehors <= 0f)
                    reste.Add(ici);
                if (dehors < 0f && dehorsApres > 0f || dehors > 0f && dehorsApres < 0f)
                    reste.Add(Vector2.Lerp(ici, suivant, dehors / (dehors - dehorsApres)));
            }
            return reste;
        }
    }
}
