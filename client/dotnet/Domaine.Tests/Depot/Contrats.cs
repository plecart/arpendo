using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// Les tables de <c>contrats/</c>, à la racine du dépôt, dans les formes que fixe
    /// <c>contrats/LISEZMOI.md</c> : <see cref="Lire"/> lit toute table ; <see cref="Noms"/> et
    /// <see cref="Cas"/>, une table de cas — une liste <c>cas</c>, chacun avec son <c>nom</c>, son
    /// <c>entree</c> et sa <c>sortie</c>. Les tests de ce dossier les appliquent au domaine.
    /// </summary>
    static class Contrats
    {
        /// <summary>La racine JSON de la table <paramref name="fichier"/>, détachée du document lu.</summary>
        /// <param name="fichier">Le nom du fichier, sous <c>contrats/</c>.</param>
        /// <returns>L'objet de premier niveau de la table.</returns>
        /// <exception cref="FileNotFoundException">La table n'existe pas.</exception>
        /// <exception cref="DirectoryNotFoundException">La racine du dépôt est introuvable (<see cref="Racine"/>).</exception>
        /// <example><c>Contrats.Lire("pseudo.json")</c></example>
        public static JsonElement Lire(string fichier)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Racine.Chemin("contrats", fichier)));
            return document.RootElement.Clone();
        }

        /// <summary>Le nom de chaque cas de <paramref name="table"/>, dans l'ordre de la table.</summary>
        /// <param name="table">Une table lue par <see cref="Lire"/>.</param>
        /// <returns>Les noms, doublons compris.</returns>
        public static List<string> Noms(JsonElement table) =>
            table.GetProperty("cas").EnumerateArray().Select(cas => cas.GetProperty("nom").GetString()).ToList();

        /// <summary>
        /// Les cas de la table <paramref name="fichier"/> en données de test, chacun nommé par son
        /// <c>nom</c>, son entrée et sa sortie converties par <paramref name="valeur"/>.
        /// </summary>
        /// <param name="fichier">Le nom du fichier, sous <c>contrats/</c>.</param>
        /// <param name="valeur">La lecture d'une entrée ou d'une sortie de la table.</param>
        /// <returns>Une donnée de test par cas, de deux arguments : l'entrée, puis la sortie.</returns>
        public static IEnumerable<TestCaseData> Cas(string fichier, Func<JsonElement, object> valeur) =>
            Lire(fichier).GetProperty("cas").EnumerateArray().Select(cas =>
                new TestCaseData(valeur(cas.GetProperty("entree")), valeur(cas.GetProperty("sortie")))
                    .SetName(cas.GetProperty("nom").GetString()));
    }
}
