using System;
using System.Collections.Generic;
using System.Globalization;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// La ligne de fin du bloc « Créer ta partie » (spec UX §5.1) : quand la partie finirait, si elle était
    /// créée maintenant.
    /// </summary>
    public static class LigneDeFin
    {
        /// <summary>
        /// La ligne de fin d'une durée. La partie dure des secondes, non des heures d'horloge : un changement
        /// d'heure d'ici là décale l'heure affichée. Le jour se compare en dates du fuseau, jamais en heures
        /// écoulées. Les mois viennent de <paramref name="textes"/>, jamais de la culture du système.
        /// </summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="duree">La durée choisie.</param>
        /// <param name="maintenant">L'instant présent.</param>
        /// <param name="fuseau">Le fuseau où la fin s'affiche : celui du téléphone.</param>
        /// <returns>La ligne, composée.</returns>
        /// <example>« fin aujourd'hui, 12 h 12 », « fin demain, 11 h 42 », « fin le 14 août, 18 h 42 ».</example>
        public static string Composer(IReadOnlyDictionary<string, string> textes, DureeDePartie duree, DateTimeOffset maintenant, TimeZoneInfo fuseau)
        {
            var fin = TimeZoneInfo.ConvertTime(maintenant.AddSeconds(duree.Secondes), fuseau);
            var cle = (fin.Date - TimeZoneInfo.ConvertTime(maintenant, fuseau).Date).Days switch
            {
                0 => "finAujourdHui",
                1 => "finDemain",
                _ => "finLe",
            };
            return string.Format(CultureInfo.InvariantCulture, textes[cle],
                fin.Hour,
                fin.Minute.ToString("00", CultureInfo.InvariantCulture),
                fin.Day == 1 ? textes["jourPremier"] : (object)fin.Day,
                textes["mois" + fin.Month]);
        }
    }
}
