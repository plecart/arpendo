using System;
using System.Globalization;

namespace Arpendo.Domaine.Reseau
{
    /// <summary>
    /// La date d'un en-tête HTTP, <c>Date</c> par exemple : la forme courante de la RFC 9110, §5.6.7,
    /// <c>Tue, 01 Dec 2026 23:10:09 GMT</c>, celle qu'émet uvicorn. Les deux formes obsolètes de ce
    /// paragraphe ne se lisent pas.
    /// </summary>
    public static class DateHttp
    {
        // Le modèle RFC 1123 de .NET : GMT exigé, le jour de la semaine vérifié contre la date.
        const string Modele = "r";

        /// <summary>Lit une date.</summary>
        /// <param name="valeur">La valeur de l'en-tête, ou <c>null</c>.</param>
        /// <returns>La date, en temps universel ; <c>null</c> si elle est absente ou illisible.</returns>
        public static DateTimeOffset? Lire(string valeur) =>
            DateTimeOffset.TryParseExact(valeur, Modele, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : (DateTimeOffset?)null;
    }
}
