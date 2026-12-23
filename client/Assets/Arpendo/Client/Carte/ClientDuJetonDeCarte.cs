using System;
using System.Globalization;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Le jeton Mapbox temporaire vu du serveur : <c>GET /v1/map-token</c> (<c>api/README.md</c>,
    /// « Jeton Mapbox »), par <see cref="ClientAuthentifie"/>. Le jeton n'entre dans aucun message
    /// d'exception.
    /// </summary>
    public sealed class ClientDuJetonDeCarte
    {
        const string Chemin = "/v1/map-token";

        readonly ClientAuthentifie client;

        /// <summary>Un client du jeton de carte.</summary>
        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public ClientDuJetonDeCarte(IRelaisDeSession relais, ClientHttp client, string racineApi)
        {
            this.client = new ClientAuthentifie(relais, client, racineApi);
        }

        /// <summary>Une demande de jeton, à passer à <see cref="JetonDeCarte"/>.</summary>
        /// <returns>
        /// Sur un succès, le jeton et son expiration ramenée à l'heure du téléphone par
        /// <see cref="EchangeHttp.AvanceDuTelephone"/>, plus tôt du temps de l'échange : une horloge fausse
        /// ne change pas la durée du jeton. Sans heure du serveur dans la réponse, l'expiration est prise
        /// telle quelle. L'issue de l'échange sinon.
        /// </returns>
        /// <exception cref="FormatException">Un succès sans jeton, ou sans expiration lisible.</exception>
        public async Task<ReponseDeJeton> Demander()
        {
            var (issue, corps, avanceDuTelephone) = await client.Obtenir<Corps>(Chemin);
            if (issue.Echange?.Issue != IssueDEchange.Succes)
                return new ReponseDeJeton(issue);
            // Le serveur donne le décalage ; sans lui, la date serait en temps universel, et non à
            // l'heure locale du téléphone.
            if (string.IsNullOrEmpty(corps?.token)
                || !DateTimeOffset.TryParse(corps.expires_at, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiration))
                throw new FormatException("La réponse de " + Chemin + " n'a pas de jeton, ou pas d'expiration lisible.");
            return new ReponseDeJeton(corps.token, expiration + (avanceDuTelephone ?? TimeSpan.Zero));
        }

        [Serializable]
        sealed class Corps
        {
            public string token;
            public string expires_at;
        }
    }
}
