using Arpendo.Domaine.Partie;
using UnityEngine;

namespace Arpendo.Client.Partie
{
    /// <summary>Une couleur de <see cref="PaletteDesJoueurs"/>, telle que l'interface la pose.</summary>
    static class CouleurDuJoueur
    {
        // Entre celle de l'ocre, la plus claire qui porte un dessin crème, et celle du rouge clair, la moins claire qui en
        // porte un à l'encre (spec UX §1.5).
        const float LuminanceMediane = 0.3f;

        /// <summary>La couleur d'un <c>color_id</c>, de 1 à 10.</summary>
        public static Color Lire(int colorId) =>
            ColorUtility.TryParseHtmlString(PaletteDesJoueurs.Hexadecimale(colorId), out var couleur) ? couleur : default;

        /// <summary>Vrai si le dessin posé dessus est à l'encre, faux s'il est crème (luminance relative de WCAG 2).</summary>
        public static bool EstClaire(Color couleur)
        {
            var lineaire = couleur.linear;
            return 0.2126f * lineaire.r + 0.7152f * lineaire.g + 0.0722f * lineaire.b > LuminanceMediane;
        }
    }
}
