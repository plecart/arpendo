using System.IO;
using System.Text.Json;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// Les tables de cas de <c>contrats/</c>, à la racine du dépôt (<c>contrats/LISEZMOI.md</c>), que
    /// les tests de ce dossier appliquent au domaine.
    /// </summary>
    static class Contrats
    {
        /// <summary>La racine JSON de la table <paramref name="fichier"/>, détachée du document lu.</summary>
        /// <param name="fichier">Le nom du fichier, sous <c>contrats/</c>.</param>
        /// <returns>L'objet de premier niveau de la table.</returns>
        /// <exception cref="FileNotFoundException">La table n'existe pas.</exception>
        /// <example><c>Contrats.Lire("pseudo.json")</c></example>
        public static JsonElement Lire(string fichier)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Racine.Chemin("contrats", fichier)));
            return document.RootElement.Clone();
        }
    }
}
