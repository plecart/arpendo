using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// Le mot à écrire pour confirmer une action sans retour (spec UX §2.6), « supprimer » par exemple.
    /// </summary>
    public static class MotAConfirmer
    {
        /// <summary>
        /// Vrai si la saisie est le mot attendu, sans tenir compte de la casse, des accents ni des blancs du
        /// début et de la fin, que les claviers à suggestions ajoutent (issue #191, décision 8). La langue du
        /// téléphone n'y change rien.
        /// </summary>
        /// <param name="saisie">Ce que le joueur a écrit, ou <c>null</c>.</param>
        /// <param name="attendu">Le mot à écrire.</param>
        /// <returns>Faux pour toute autre saisie, <c>null</c> compris ; ne lève sur aucune.</returns>
        public static bool Correspond(string saisie, string attendu)
        {
            try
            {
                return saisie != null && string.Equals(Depouiller(saisie), Depouiller(attendu), StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                // Normalize refuse ce qui n'est pas de l'Unicode, un emoji coupé en deux par exemple.
                return false;
            }
        }

        static string Depouiller(string texte) =>
            string.Concat(texte.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).Trim();
    }
}
