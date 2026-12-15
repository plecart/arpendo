using System;
using System.Collections.Generic;
using System.Linq;

namespace Arpendo.Domaine.Interface
{
    /// <summary>
    /// La locale de test <c>fr-XA</c> : une table de textes allongée de 30 %, à injecter dans les
    /// vues pour vérifier que tout conteneur absorbe cet allongement sans tronquer (spec UX §0,
    /// « Tolérance de longueur » ; ADR client-07, « <c>fr-XA</c> »). Une transformation de test,
    /// sans fichier : rien n'est écrit sur le disque.
    /// </summary>
    public static class LocaleAllongee
    {
        // La règle d'`allonger_arb.dart`, du socle Flutter retiré (lisible dans l'historique git),
        // reprise telle quelle.
        const char MarqueurDebut = '⟦';
        const char MarqueurFin = '⟧';
        const char Remplissage = '·';
        const double Allongement = 0.3; // les +30 % de la spec UX §0

        /// <summary>
        /// La table allongée de <paramref name="table"/> : les mêmes clés, ni perdue ni ajoutée,
        /// et chaque texte encadré de <c>⟦</c> et <c>⟧</c>, suivi de ⌈0,3 × n⌉ fois <c>·</c>, n
        /// étant sa longueur en unités UTF-16 (<see cref="string.Length"/>, comme
        /// <c>String.length</c> en Dart).
        /// </summary>
        /// <remarks>
        /// Le remplissage suit le texte, jamais ne s'y insère, et les marqueurs montrent à l'œil
        /// qu'un texte affiché vient entier de la table. Un texte vide rend les deux marqueurs
        /// seuls ; un caractère hors du plan multilingue de base compte deux unités, comme en Dart.
        /// </remarks>
        /// <param name="table">Une table de textes, par exemple <see cref="Textes.Fr"/>. Elle
        /// n'est pas modifiée.</param>
        /// <returns>Une table neuve.</returns>
        /// <example>« Réessayer », 9 unités, devient « ⟦Réessayer···⟧ » : ⌈2,7⌉ = 3 points.</example>
        public static IReadOnlyDictionary<string, string> Deriver(IReadOnlyDictionary<string, string> table) =>
            table.ToDictionary(entree => entree.Key, entree => Allonger(entree.Value));

        static string Allonger(string texte)
        {
            var remplissage = new string(Remplissage, (int)Math.Ceiling(texte.Length * Allongement));
            return MarqueurDebut + texte + remplissage + MarqueurFin;
        }
    }
}
