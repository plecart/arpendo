using System;
using System.Collections.Generic;
using System.Globalization;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// L'encart du bloc « Créer une partie » (spec UX §5.1) : la fin de la partie, si elle était créée
    /// maintenant, et son verrou de vol.
    /// </summary>
    public static class EncartDeLaDuree
    {
        /// <summary>
        /// L'encart d'une durée. La partie dure des secondes, non des heures d'horloge : un changement d'heure
        /// d'ici là décale l'heure affichée. Les mois viennent de <paramref name="textes"/>, jamais de la
        /// culture du système.
        /// </summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="duree">La durée choisie.</param>
        /// <param name="maintenant">L'instant présent.</param>
        /// <param name="fuseau">Le fuseau où la fin s'affiche : celui du téléphone.</param>
        /// <returns>L'encart, composé.</returns>
        /// <example>« La partie démarre tout de suite et se termine le 14 août à 18 h 42. Tu peux voler une
        /// tuile au même joueur toutes les 3 min. »</example>
        public static string Composer(IReadOnlyDictionary<string, string> textes, DureeDePartie duree, DateTimeOffset maintenant, TimeZoneInfo fuseau)
        {
            var fin = TimeZoneInfo.ConvertTime(maintenant.AddSeconds(duree.Secondes), fuseau);
            return string.Format(CultureInfo.InvariantCulture, textes["creerEncart"],
                fin.Day == 1 ? textes["jourPremier"] : (object)fin.Day,
                textes["mois" + fin.Month],
                fin.Hour,
                fin.Minute.ToString("00", CultureInfo.InvariantCulture),
                TimeSpan.FromSeconds(duree.VerrouSecondes).TotalMinutes);
        }
    }
}
