using System;
using System.Globalization;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// La nature du verdict sur le format d'un pseudo (spec UX §4.1, « États du champ »).
    /// </summary>
    public enum NatureDuVerdict
    {
        /// <summary>
        /// Le pseudo a le format voulu. Reste au serveur de le dire autorisé et disponible.
        /// </summary>
        Valide,

        /// <summary>
        /// Moins de <see cref="Pseudo.LongueurMinimale"/> caractères, tous du jeu : « Il faut au moins
        /// 3 caractères. »
        /// </summary>
        TropCourt,

        /// <summary>
        /// Plus de <see cref="Pseudo.LongueurMaximale"/> caractères, tous du jeu. La spec UX §4.1 n'en a
        /// pas de message : le champ n'en laissera pas saisir davantage.
        /// </summary>
        TropLong,

        /// <summary>
        /// Un élément hors du jeu de caractères, quelle que soit la longueur : « Pas de é dans un
        /// pseudo. », l'élément dans le message.
        /// </summary>
        HorsDuJeu,
    }

    /// <summary>Le verdict sur le format d'un pseudo : sa nature, et l'élément qui le fait refuser.</summary>
    public sealed class VerdictDuPseudo
    {
        internal VerdictDuPseudo(NatureDuVerdict nature, string elementFautif = null)
        {
            Nature = nature;
            ElementFautif = elementFautif;
        }

        /// <summary>La nature du verdict.</summary>
        public NatureDuVerdict Nature { get; }

        /// <summary>
        /// Sur <see cref="NatureDuVerdict.HorsDuJeu"/>, le premier élément textuel hors du jeu, entier
        /// (<see cref="StringInfo"/>) : un « é » décomposé, « e » et l'accent combinant U+0301, ou un
        /// caractère hors du plan multilingue de base, deux unités UTF-16. <c>null</c> sinon.
        /// </summary>
        public string ElementFautif { get; }
    }

    /// <summary>
    /// Le format du pseudo, seule règle que le client vérifie : de 3 à 16 caractères, <c>A-Z</c>,
    /// <c>a-z</c>, <c>0-9</c>, tiret et souligné, ASCII seul — la contrainte <c>CHECK</c> de
    /// <c>account.pseudo</c> (ADR backend-10) et la règle de la spec UX §4.1. Le filtre de
    /// grossièretés et la disponibilité restent au serveur.
    /// </summary>
    public static class Pseudo
    {
        /// <summary>Le nombre minimal de caractères d'un pseudo.</summary>
        public const int LongueurMinimale = 3;

        /// <summary>Le nombre maximal de caractères d'un pseudo.</summary>
        public const int LongueurMaximale = 16;

        /// <summary>
        /// Le verdict sur le format de <paramref name="pseudo"/>. Un élément hors du jeu l'emporte
        /// sur la longueur, qui ne se compte donc que sur de l'ASCII : « aé » est hors du jeu, pas
        /// trop court.
        /// </summary>
        /// <remarks>
        /// Aucune expression régulière : <c>$</c> y accepte un saut de ligne final, en .NET comme en
        /// Python, et « abc » suivi d'un saut de ligne passerait.
        /// </remarks>
        /// <param name="pseudo">Le pseudo saisi, tel quel.</param>
        /// <returns>Le verdict.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pseudo"/> est <c>null</c>.</exception>
        /// <example><c>Pseudo.Valider("Élodie")</c> rend <see cref="NatureDuVerdict.HorsDuJeu"/> et « É ».</example>
        public static VerdictDuPseudo Valider(string pseudo)
        {
            if (pseudo == null)
            {
                throw new ArgumentNullException(nameof(pseudo));
            }

            var elements = StringInfo.GetTextElementEnumerator(pseudo);
            while (elements.MoveNext())
            {
                var element = elements.GetTextElement();
                if (element.Length != 1 || !DansLeJeu(element[0]))
                {
                    return new VerdictDuPseudo(NatureDuVerdict.HorsDuJeu, element);
                }
            }

            return new VerdictDuPseudo(pseudo.Length switch
            {
                < LongueurMinimale => NatureDuVerdict.TropCourt,
                > LongueurMaximale => NatureDuVerdict.TropLong,
                _ => NatureDuVerdict.Valide,
            });
        }

        static bool DansLeJeu(char caractere) =>
            caractere is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_';
    }
}
