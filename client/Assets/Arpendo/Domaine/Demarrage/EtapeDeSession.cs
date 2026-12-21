using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'étape de session de la séquence de démarrage (spec UX §2.1, étape 2) : le jeton d'accès du
    /// relais, <c>JetonAcces(false)</c>, ou l'écran où mène son absence.
    /// </summary>
    public sealed class EtapeDeSession : IEtapeDeDemarrage
    {
        // Ce que les reprises lisent d'un jeton indisponible faute de réseau. Un 429 n'y est pas :
        // :capture attend déjà son Retry-After (ADR backend-11, « Décision », point 4).
        static readonly EchangeClasse SansReseau = ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false);

        readonly IRelaisDeSession relais;
        readonly Reprises reprises;

        /// <summary>Une étape de session.</summary>
        /// <param name="relais">Le relais de la session.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        public EtapeDeSession(IRelaisDeSession relais, Reprises reprises)
        {
            this.relais = relais;
            this.reprises = reprises;
        }

        /// <inheritdoc/>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><see cref="Jeton"/> : <c>null</c>, l'étape suivante ;</description></item>
        /// <item><description><see cref="AucuneSession"/> : l'écran Connexion, sans bandeau — la
        /// déconnexion volontaire en est une ;</description></item>
        /// <item><description><see cref="SessionPerdue"/> : l'écran Connexion, avec la modale du
        /// compte banni ou le bandeau de priorité 4 de sa cause
        /// (<see cref="ArretDuDemarrage.ApresUnePerte"/>) ;</description></item>
        /// <item><description><see cref="MiseAJourRequise"/> : l'écran de mise à jour ;</description></item>
        /// <item><description><see cref="JetonIndisponible"/> faute de réseau : repris par
        /// <see cref="Reprises"/>, jusqu'à une autre réponse ;</description></item>
        /// <item><description>toute autre réponse — <see cref="JetonIndisponible"/> d'une autre
        /// issue, <see cref="Echec"/>, une réponse hors du contrat de <c>JetonAcces</c> — : le
        /// serveur injoignable et « Réessayer » (décision 4 de l'issue #188).</description></item>
        /// </list>
        /// </returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            var reponse = await reprises.Mener(
                () => relais.JetonAcces(forcer: false),
                rendue => rendue is JetonIndisponible { Issue: IssueDEchange.PasDeReseau } ? SansReseau : null);
            return reponse switch
            {
                Jeton _ => null,
                AucuneSession _ => ArretDuDemarrage.Connexion,
                SessionPerdue perdue => ArretDuDemarrage.ApresUnePerte(perdue.Cause),
                MiseAJourRequise _ => ArretDuDemarrage.MiseAJour,
                _ => ArretDuDemarrage.ServeurInjoignable,
            };
        }
    }
}
