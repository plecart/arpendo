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

        /// <summary>Le mur d'un bâtiment, sur toute tuile.</summary>
        Mur,

        /// <summary>Les routes et les chemins.</summary>
        Route,
    }

    /// <summary>
    /// Les couleurs du fond de carte, par surface et par mode, recopiées de la table de la spec UX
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
            SurfaceDuFond.Sol => sombre ? "#191D1A" : "#E9E7E1",
            SurfaceDuFond.Eau => sombre ? "#10161C" : "#DCE2E8",
            SurfaceDuFond.ToitLibre => sombre ? "#232722" : "#E3E0D7",
            SurfaceDuFond.Mur => sombre ? "#2E332D" : "#D9D5CA",
            SurfaceDuFond.Route => sombre ? "#3C403C" : "#FFFFFF",
            _ => throw new ArgumentOutOfRangeException(nameof(surface), surface, "Cette surface n'a pas de couleur."),
        };
    }
}
