using System;
using System.IO;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La racine du dépôt, pour les tests qui lisent un fichier versionné hors du domaine : une table
    /// de <c>contrats/</c>, une feuille USS, un <c>.uxml</c>. Ces tests vivent dans ce dossier, que
    /// seul <c>dotnet test</c> compile : Unity ignore <c>client/dotnet/</c>.
    /// </summary>
    static class Racine
    {
        /// <summary>
        /// Le chemin absolu de <paramref name="segments"/> sous la racine du dépôt, trouvée en remontant
        /// depuis le dossier de l'assembly de test : ni chemin écrit, ni répertoire courant.
        /// </summary>
        /// <param name="segments">Le chemin relatif à la racine, segment par segment.</param>
        /// <returns>Le chemin absolu, qu'il existe ou non.</returns>
        /// <exception cref="DirectoryNotFoundException">Aucun dossier parent n'est la racine du dépôt.</exception>
        /// <example><c>Racine.Chemin("contrats", "filtrage-sentry.json")</c></example>
        public static string Chemin(params string[] segments) =>
            Path.Combine(Trouver(AppContext.BaseDirectory), Path.Combine(segments));

        /// <summary>
        /// Le premier dossier, de <paramref name="depart"/> vers la racine du disque, qui porte à la
        /// fois <c>contrats/</c> et <c>client/</c> : la racine du dépôt, ou d'un de ses worktrees.
        /// </summary>
        /// <param name="depart">Le dossier d'où remonter.</param>
        /// <returns>Le chemin absolu de la racine.</returns>
        /// <exception cref="DirectoryNotFoundException">Aucun dossier de la remontée ne les porte.</exception>
        public static string Trouver(string depart)
        {
            for (var dossier = new DirectoryInfo(depart); dossier != null; dossier = dossier.Parent)
            {
                if (Directory.Exists(Path.Combine(dossier.FullName, "contrats")) && Directory.Exists(Path.Combine(dossier.FullName, "client")))
                {
                    return dossier.FullName;
                }
            }
            throw new DirectoryNotFoundException($"Aucun dossier, de {depart} à la racine du disque, ne porte contrats/ et client/.");
        }
    }
}
