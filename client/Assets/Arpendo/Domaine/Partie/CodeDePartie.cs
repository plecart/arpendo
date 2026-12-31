using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// Le code de partie, tel que le champ le filtre à la frappe et le trouve dans un texte collé (spec UX
    /// §1.7) : six caractères d'un alphabet qui écarte toute paire de glyphes confondables. Le serveur
    /// génère les codes dans le même alphabet, que la table <c>contrats/code-partie.json</c> épingle des
    /// deux côtés.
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
            var filtree = Filtrer(saisie);
            return filtree.Length > Longueur ? filtree.Substring(0, Longueur) : filtree;
        }

        /// <summary>
        /// Le code après un changement du champ : <paramref name="saisie"/> normalisée, sauf quand elle
        /// allonge un code déjà complet. Un code complet refuse alors la frappe et reste
        /// <paramref name="precedent"/> : sinon, la coupe à <see cref="Longueur"/> retirerait en
        /// silence son dernier caractère (mesure du banc et décision du mainteneur, 18 décembre 2026).
        /// </summary>
        /// <remarks>
        /// La saisie allonge le code quand, filtrée, elle dépasse <see cref="Longueur"/> et garde
        /// <paramref name="precedent"/> dans l'ordre, caractère inséré mis à part. Un collage qui
        /// remplace le code ne le garde pas : il est normalisé, coupé à six.
        /// </remarks>
        /// <param name="precedent">Le code affiché avant le changement, déjà normalisé.</param>
        /// <param name="saisie">Le texte du champ après le changement.</param>
        /// <returns>Le code à afficher.</returns>
        /// <exception cref="ArgumentNullException">Un argument est <c>null</c>.</exception>
        /// <example><c>CodeDePartie.Saisir("K7MP2Q", "K7XMP2Q")</c> rend « K7MP2Q ».</example>
        public static string Saisir(string precedent, string saisie)
        {
            if (precedent == null)
            {
                throw new ArgumentNullException(nameof(precedent));
            }

            var filtree = Filtrer(saisie);
            var allonge = precedent.Length == Longueur && filtree.Length > Longueur && GardeDansLOrdre(filtree, precedent);
            return allonge ? precedent : Normaliser(saisie);
        }

        /// <summary>
        /// Les caractères de <paramref name="saisie"/> qui, en majuscules invariantes, sont dans
        /// <see cref="Alphabet"/>, dans leur ordre et sans coupe : <see cref="Normaliser"/> avant la
        /// coupe à <see cref="Longueur"/>.
        /// </summary>
        /// <param name="saisie">Le texte saisi ou collé dans le champ.</param>
        /// <returns>Les caractères retenus, de toute longueur.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="saisie"/> est <c>null</c>.</exception>
        /// <example><c>CodeDePartie.Filtrer("k7m-p2qx")</c> rend « K7MP2QX ».</example>
        public static string Filtrer(string saisie)
        {
            if (saisie == null)
            {
                throw new ArgumentNullException(nameof(saisie));
            }

            return new string(saisie.ToUpperInvariant().Where(caractere => Alphabet.Contains(caractere)).ToArray());
        }

        /// <summary>
        /// Le code que porte un texte collé, ou <c>null</c>. Le texte entier d'abord, ses blancs et ses tirets
        /// ôtés, casse ignorée ; sinon son premier mot — lettres et chiffres d'un seul tenant — qui est un code
        /// en majuscules. Tout autre caractère reste : un texte qui n'est pas un code n'en donne pas un, là où
        /// <see cref="Normaliser"/> tirerait « REJNMA » du message de partage (spec UX §7.4).
        /// </summary>
        /// <param name="texte">Le texte du presse-papiers ; <c>null</c> n'en porte pas.</param>
        /// <returns>Un code complet, ou <c>null</c>.</returns>
        /// <example><c>CodeDePartie.Trouver("Le code est K7MP2Q.")</c> rend « K7MP2Q ».</example>
        public static string Trouver(string texte)
        {
            if (texte == null)
            {
                return null;
            }

            var serre = new string(texte.Where(caractere => !EstUnSeparateur(caractere)).ToArray()).ToUpperInvariant();
            return EstUnCode(serre) ? serre : Regex.Matches(texte, @"[\p{L}\p{Nd}]+").Select(mot => mot.Value).FirstOrDefault(EstUnCode);
        }

        static bool EstUnCode(string texte) => texte.Length == Longueur && texte.All(caractere => Alphabet.Contains(caractere));

        // Un blanc d'Unicode, insécables comprises, ou un tiret, quelle que soit sa longueur.
        static bool EstUnSeparateur(char caractere) =>
            char.IsWhiteSpace(caractere) || char.GetUnicodeCategory(caractere) == UnicodeCategory.DashPunctuation;

        // Vrai si chaque caractère de `partie` se retrouve dans `texte`, dans le même ordre.
        static bool GardeDansLOrdre(string texte, string partie)
        {
            var indice = 0;
            foreach (var caractere in texte)
            {
                if (indice < partie.Length && caractere == partie[indice])
                {
                    indice++;
                }
            }

            return indice == partie.Length;
        }
    }
}
