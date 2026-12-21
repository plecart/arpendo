using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'étape de version, la première de la séquence de démarrage, avant tout appel authentifié
    /// (spec UX §2.1, étape 1 ; cadrage §14.1) : <c>GET /version</c>, dont le corps n'est pas lu,
    /// puis <see cref="ControleDeVersion.ApresLaReponse"/>.
    /// </summary>
    public sealed class EtapeDeVersion : IEtapeDeDemarrage
    {
        // À la racine de l'api, sans /v1 (`create_app`, dans l'api).
        const string Chemin = "/version";

        readonly ClientHttp client;
        readonly string url;

        /// <summary>Une étape de version.</summary>
        /// <param name="client">Le client HTTP du processus : il porte <c>X-Client-Build</c>, et
        /// reprend le réseau absent.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public EtapeDeVersion(ClientHttp client, string racineApi)
        {
            this.client = client;
            url = racineApi.TrimEnd('/') + Chemin;
        }

        /// <inheritdoc/>
        /// <returns><c>null</c> si la version est acceptée ; l'arrêt sur la mise à jour sur une
        /// 426 ; l'arrêt sur le serveur injoignable sinon.</returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            var echange = await client.Obtenir(url);
            return ControleDeVersion.ApresLaReponse(echange.Echange.Issue) switch
            {
                EtatDuDemarrage.VersionAcceptee => null,
                EtatDuDemarrage.MiseAJourRequise => ArretDuDemarrage.MiseAJour,
                _ => ArretDuDemarrage.ServeurInjoignable,
            };
        }
    }
}
