using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Une surface du fond de carte (spec UX §3.2).</summary>
    public enum SurfaceDuFond
    {
        /// <summary>Le sol, parcs compris.</summary>
        Sol,

        /// <summary>L'eau.</summary>
        Eau,

        /// <summary>Le toit d'un bâtiment, sur une tuile libre.</summary>
        ToitLibre,

        /// <summary>Le mur d'un bâtiment, sur une tuile libre.</summary>
        Mur,

        /// <summary>Les routes et les chemins, hors de tout territoire.</summary>
        Route,
    }

    /// <summary>
    /// Les couleurs du fond de carte, hors de tout territoire, par surface et par mode, recopiées de la table de la spec UX
    /// §3.2 : leur seule table en C#.
    /// </summary>
    public static class CouleursDuFond
    {
        /// <summary>La couleur d'une surface.</summary>
        /// <param name="surface">La surface.</param>
        /// <param name="sombre">Vrai pour le mode sombre.</param>
        /// <returns>La couleur, sous la forme <c>#RRVVBB</c>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="surface"/> n'a pas de
        /// couleur.</exception>
        public static string Hexadecimale(SurfaceDuFond surface, bool sombre) => surface switch
        {
            SurfaceDuFond.Sol => sombre ? "#1B201B" : "#EAE5D8",
            SurfaceDuFond.Eau => sombre ? "#142F3D" : "#CCDCE4",
            SurfaceDuFond.ToitLibre => sombre ? "#2A302A" : "#E3E0D7",
            SurfaceDuFond.Mur => sombre ? "#171B17" : "#D7D2C5",
            SurfaceDuFond.Route => sombre ? "#3C433C" : "#FDFBF6",
            _ => throw new ArgumentOutOfRangeException(nameof(surface), surface, "Cette surface n'a pas de couleur."),
        };
    }
}
