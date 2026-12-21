using System.Text;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>Les échanges classés des tests, chacun lu d'un mot.</summary>
    static class Echanges
    {
        /// <summary>
        /// L'échange que nomme <paramref name="mot"/> : <c>sans-reseau</c>, <c>injoignable</c>,
        /// <c>delai</c> pour une panne ; un statut, <c>200</c>, <c>500</c>, pour une réponse au corps
        /// <c>{}</c> ; <c>429:5</c> pour un statut et son <c>Retry-After</c>.
        /// </summary>
        public static EchangeClasse De(string mot)
        {
            switch (mot)
            {
                case "sans-reseau": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false);
                case "injoignable": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: true);
                case "delai": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: true, reseauPresent: true);
            }
            var statut = mot.Split(':');
            var retryAfter = statut.Length > 1 ? statut[1] : null;
            return ClassificationDesEchanges.ClasserLaReponse(int.Parse(statut[0]), retryAfter, Encoding.UTF8.GetBytes("{}"));
        }
    }
}
