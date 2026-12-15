using System;
using System.Linq;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// Le code de partie, tel que le champ le filtre à la frappe (spec UX §1.7) : six caractères d'un
    /// alphabet qui écarte toute paire de glyphes confondables. La génération du serveur portera le
    /// même alphabet, que la table <c>contrats/code-partie.json</c> épingle.
    /// </summary>
    public static class CodeDePartie
    {
        /// <summary>
        /// Les 28 caractères d'un code (spec UX §1.7) : ni <c>O</c>, <c>I</c>, <c>0</c>, <c>1</c>, ni
        /// <c>S</c>, <c>B</c>, <c>Z</c>, <c>G</c>, qui se confondent avec <c>5</c>, <c>8</c>,
        /// <c>2</c>, <c>6</c>.
        /// </summary>
        public const string Alphabet = "ACDEFHJKLMNPQRTUVWXY23456789";

        /// <summary>Le nombre de caractères d'un code.</summary>
        public const int Longueur = 6;

        /// <summary>
        /// Le code que donne <paramref name="saisie"/> : mise en majuscules invariantes, chaque
        /// caractère hors de <see cref="Alphabet"/> ignoré sans message (spec UX §1.7), puis coupée
        /// à <see cref="Longueur"/> caractères. Un code incomplet reste tel quel.
        /// </summary>
        /// <remarks>
        /// Le filtre va caractère par caractère : de « é » décomposé, « e » devient <c>E</c> et
        /// l'accent combinant part ; une lettre sans majuscule simple, comme la ligature fi (U+FB01),
        /// part entière.
        /// </remarks>
        /// <param name="saisie">Le texte saisi ou collé dans le champ.</param>
        /// <returns>Le code normalisé, de 0 à <see cref="Longueur"/> caractères de l'alphabet.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="saisie"/> est <c>null</c>.</exception>
        /// <example><c>CodeDePartie.Normaliser("k7m-p2q")</c> rend « K7MP2Q ».</example>
        public static string Normaliser(string saisie)
        {
            if (saisie == null)
            {
                throw new ArgumentNullException(nameof(saisie));
            }

            var retenus = saisie.ToUpperInvariant().Where(caractere => Alphabet.Contains(caractere));
            return new string(retenus.Take(Longueur).ToArray());
        }
    }
}
