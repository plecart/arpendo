using System;
using System.Collections.Generic;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// Les dix couleurs des joueurs, recopiées de la table de la spec UX §3.1 : leur seule table en C#.
    /// Un <c>color_id</c> va de 1 à 10, dans l'ordre invariable du sélecteur.
    /// </summary>
    public static class PaletteDesJoueurs
    {
        /// <summary>Les couleurs, sous la forme <c>#RRVVBB</c>, dans l'ordre des <c>color_id</c> : la
        /// première est celle du 1.</summary>
        public static readonly IReadOnlyList<string> Hexadecimales = Array.AsReadOnly(new[]
        {
            "#E9878A",
            "#BD3216",
            "#A6841D",
            "#97C425",
            "#007559",
            "#56C4CA",
            "#3B6DF4",
            "#BE85F9",
            "#773B95",
            "#EB31A5",
        });

        /// <summary>Vrai si la palette a cette couleur.</summary>
        /// <param name="colorId">Un <c>color_id</c>.</param>
        /// <returns>Vrai de 1 à 10.</returns>
        public static bool Contient(int colorId) => colorId >= 1 && colorId <= Hexadecimales.Count;

        // Un color_id reçu : lui-même, ou null s'il est absent ou hors de la palette.
        internal static int? Reconnaitre(int? colorId) => colorId is int recu && Contient(recu) ? colorId : null;

        /// <summary>La couleur d'un <c>color_id</c>.</summary>
        /// <param name="colorId">Un <c>color_id</c>, de 1 à 10.</param>
        /// <returns>La couleur, sous la forme <c>#RRVVBB</c>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="colorId"/> n'est pas dans la
        /// palette.</exception>
        public static string Hexadecimale(int colorId) => Contient(colorId)
            ? Hexadecimales[colorId - 1]
            : throw new ArgumentOutOfRangeException(nameof(colorId), colorId, "Un color_id va de 1 à 10.");
    }
}
