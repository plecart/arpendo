using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Arpendo.Domaine.Rapports
{
    /// <summary>
    /// Ce qu'un événement Sentry perd avant de partir : les coordonnées voisines ou nommées, les jetons
    /// <c>Bearer</c> et les adresses e-mail, remplacés par <see cref="Marqueur"/> partout où ils
    /// logent (cadrage §12.3 ; ADR client-07, « Filtrage Sentry »).
    /// </summary>
    /// <remarks>
    /// <para>
    /// La règle est celle de <c>scrub</c>, dans <c>api/src/arpendo_api/core/sentry.py</c>, qui fait
    /// foi (ADR client-07, « Conséquences ») : mêmes motifs, même marqueur, même règle de la paire,
    /// mêmes bornes. Ce qu'est une position s'y lit dans <c>core/redaction.py</c>, commun aux journaux.
    /// Chaque code garde ses valeurs, et la table <c>contrats/filtrage-sentry.json</c> les épingle des
    /// deux côtés.
    /// </para>
    /// <para>
    /// L'événement est un arbre neutre, celui que le SDK Python passe à <c>before_send</c> après
    /// l'avoir sérialisé (<c>sentry_sdk/client.py</c>, 2.68.1) : des cartes à clés
    /// <see cref="string"/> (<see cref="IDictionary"/>), des listes (<see cref="IList"/>), des
    /// chaînes, des nombres (<see cref="int"/>, <see cref="long"/>, <see cref="double"/>), des
    /// booléens et <c>null</c>. Le branchement sur le SDK pour Unity y ramènera son événement ; aucun
    /// type Sentry n'entre ici.
    /// </para>
    /// <para>
    /// Écarts avec le serveur, qui tiennent au moteur d'expressions : .NET lit le texte en unités
    /// UTF-16, Python en points de code, et leurs classes Unicode diffèrent. Ce filtre laisse ce que le
    /// serveur retire : des chiffres hors du plan multilingue de base, un séparateur de onze émojis, un
    /// exposant (²) dans un jeton porteur ou une adresse e-mail (<c>\w</c> sans les catégories No et
    /// Nl), un séparateur d'information (<c>\x1c</c>–<c>\x1f</c>) après « Bearer » (<c>\s</c>). Il retire ce
    /// que le serveur laisse : une marque combinante (catégorie Mn, un « é » décomposé) dans une adresse
    /// e-mail. Les deux codes diffèrent donc aux marges d'Unicode, dans les deux sens (mesuré sous .NET 10
    /// contre Python le 15 décembre 2026). Au contact d'un nom de coordonnée (<c>lat</c>), le serveur
    /// retire seul après une marque combinante, et ce filtre après un exposant (mesuré de même le
    /// 27 décembre 2026).
    /// </para>
    /// </remarks>
    public static class FiltrageSentry
    {
        /// <summary>
        /// Ce qui remplace un motif retiré. Explicite : une valeur simplement absente se lit comme un
        /// bogue.
        /// </summary>
        public const string Marqueur = "[retiré]";

        // `PATTERNS`, recopiés caractère pour caractère, appliqués dans cet ordre : le jeton porteur,
        // qu'une position retirée en son milieu couperait en deux ; la suite de décimales fines ; la
        // décimale nommée ; l'adresse e-mail. Un nombre seul et sans nom reste : un horodatage porte la
        // même forme décimale. Le séparateur est large à dessein, tiret compris (docstrings de
        // `COORDINATE_RUN` et de `NAMED_COORDINATE`, `core/redaction.py`, comme les deux bornes qui
        // suivent).
        static readonly Regex[] Motifs =
        {
            new Regex(@"\bBearer\s+[\w\-._~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new Regex(@"-?\d{1,3}\.\d{4,}(?:[^\d]{1,20}-?\d{1,3}\.\d{4,})+"),
            new Regex(
                @"(?:latitude|longitude|(?<![^\W\d_])(?:lat|lon))(?![^\W\d_])[^\d]{1,20}\d{1,3}\.\d+",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new Regex(@"\b[\w.%+-]+@[\w.-]+\.[A-Za-z]{2,}\b"),
        };

        // `DEGREE_LIMIT` : au-delà, ce n'est pas une longitude.
        const double DegreMaximal = 180.0;

        // `DEGREE_PRECISION` : quatre décimales valent environ 11 m ; en dessous, la valeur ne
        // localise plus personne.
        const int DecimalesMinimales = 4;

        // Les conteneurs imbriqués qu'un événement peut porter, racine comprise. La borne tient le
        // parcours loin d'un débordement de pile, qui ne se rattrape pas en .NET et tue le processus.
        // Elle est large : avant `before_send`, le SDK Python coupe à 5 niveaux `extra` et chaque fil
        // d'Ariane, qu'il tient pour des sacs de données ; un contexte, non (`MAX_DATABAG_DEPTH` et
        // `_is_databag`, `sentry_sdk/serializer.py`, 2.68.1).
        const int ProfondeurMaximale = 64;

        /// <summary>
        /// Rend une copie assainie de cet événement, ou <c>null</c> pour l'abandonner : ce qu'elle ne
        /// sait pas filtrer ne part pas.
        /// </summary>
        /// <remarks>
        /// Chaque chaîne perd ses motifs (<see cref="AssainirTexte"/>). Dans chaque carte et chaque
        /// liste, un nombre de la forme d'un degré — un <see cref="double"/> d'au moins quatre
        /// décimales et d'au plus 180 en valeur absolue — est remplacé si le même conteneur en porte
        /// au moins deux : une position se reconnaît à la paire. Les décimales se comptent sur le
        /// nombre écrit comme Python l'écrit (<c>repr</c>) : <c>0.00001</c> s'écrit <c>1e-05</c>, sans
        /// décimale. Les clés ne sont pas lues, comme dans <c>scrub</c> ; le serveur les lit avant lui,
        /// dans <c>TokenScrubber</c>, que ce filtre n'a pas. L'événement reçu n'est pas modifié.
        /// <para>
        /// Elle ne lève jamais. Une feuille de type inconnu, plus de 64 conteneurs imbriqués — un
        /// cycle en fait partie — ou toute exception levée pendant le parcours abandonnent
        /// l'événement, comme le SDK Python abandonne celui dont le <c>before_send</c> lève.
        /// </para>
        /// </remarks>
        /// <param name="evenement">L'événement, en arbre neutre. Il n'est pas modifié.</param>
        /// <returns>Une copie neuve, ou <c>null</c> : l'événement est abandonné, ou il était absent.</returns>
        public static IReadOnlyDictionary<string, object> Assainir(IDictionary evenement)
        {
            try
            {
                return (IReadOnlyDictionary<string, object>)Assainie(evenement, ProfondeurMaximale);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Retire de ce texte chaque motif sensible : jeton porteur, position, adresse e-mail.</summary>
        /// <param name="texte">Le texte, ou <c>null</c>.</param>
        /// <returns>Le texte assaini, ou <c>null</c> s'il était absent.</returns>
        public static string AssainirTexte(string texte) =>
            texte == null ? null : Motifs.Aggregate(texte, (resultat, motif) => motif.Replace(resultat, Marqueur));

        // Lève sur ce qu'elle ne sait pas parcourir : `Assainir` en fait un abandon. `profondeur` est
        // le nombre de conteneurs que cette valeur peut encore ouvrir, elle comprise.
        static object Assainie(object valeur, int profondeur)
        {
            switch (valeur)
            {
                case string texte:
                    return AssainirTexte(texte);
                case null:
                case bool _:
                case int _:
                case long _:
                case double _:
                    return valeur;
                case IDictionary carte when profondeur > 0:
                    return CopieDeCarte(carte, profondeur - 1);
                case IList liste when profondeur > 0:
                    return CopieDeListe(liste, profondeur - 1);
                default:
                    throw new NotSupportedException("feuille de type inconnu, ou imbrication trop profonde");
            }
        }

        static Dictionary<string, object> CopieDeCarte(IDictionary carte, int profondeur)
        {
            var paire = FormeUnePaire(carte.Values.Cast<object>());
            var copie = new Dictionary<string, object>(carte.Count);
            foreach (DictionaryEntry entree in carte)
            {
                copie.Add((string)entree.Key, Enfant(entree.Value, paire, profondeur));
            }
            return copie;
        }

        static List<object> CopieDeListe(IList liste, int profondeur)
        {
            var paire = FormeUnePaire(liste.Cast<object>());
            return liste.Cast<object>().Select(element => Enfant(element, paire, profondeur)).ToList();
        }

        // La règle de la paire : un nombre n'est retiré que si ses voisins en portent un second de même
        // forme.
        static object Enfant(object valeur, bool dansUnePaire, int profondeur) =>
            dansUnePaire && ALaFormeDUnDegre(valeur) ? Marqueur : Assainie(valeur, profondeur);

        static bool FormeUnePaire(IEnumerable<object> voisins) => voisins.Count(ALaFormeDUnDegre) >= 2;

        // « R » écrit un nombre qui se relit à l'identique : 0.1 + 0.2 y garde ses dix-sept décimales,
        // comme sous `repr`, quand 15 chiffres significatifs (« G15 ») l'arrondiraient à « 0.3 ». Un
        // test le tient, sous .NET et sous Mono. La culture invariante garde le point d'un téléphone
        // français.
        static bool ALaFormeDUnDegre(object valeur)
        {
            if (!(valeur is double nombre) || Math.Abs(nombre) > DegreMaximal)
            {
                return false;
            }
            var ecriture = nombre.ToString("R", CultureInfo.InvariantCulture);
            var point = ecriture.IndexOf('.');
            return point >= 0 && ecriture.Length - point - 1 >= DecimalesMinimales;
        }
    }
}
