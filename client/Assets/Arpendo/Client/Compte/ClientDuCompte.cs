using System;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Compte
{
    /// <summary>La réponse de <c>GET /v1/compte</c> : le compte, et l'issue de l'échange.</summary>
    public sealed class ReponseDuCompte
    {
        internal ReponseDuCompte(IssueAuthentifiee issue, string id = null, string pseudo = null)
        {
            Issue = issue;
            Id = id;
            Pseudo = pseudo;
        }

        /// <summary>L'issue de l'échange authentifié.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>L'identifiant du compte, sur un succès dont le corps le porte ; <c>null</c> sinon.</summary>
        public string Id { get; }

        /// <summary>Le pseudo du compte, <c>null</c> tant que le joueur n'en a pas choisi, ou sans compte lu.</summary>
        public string Pseudo { get; }
    }

    /// <summary>
    /// Le compte du joueur vu du serveur : <c>GET /v1/compte</c>, la première requête REST du C#
    /// (<c>api/README.md</c>, « Authentification »), par <see cref="ClientAuthentifie"/>.
    /// </summary>
    public sealed class ClientDuCompte
    {
        const string Chemin = "/v1/compte";

        readonly ClientAuthentifie client;

        /// <summary>Un client du compte.</summary>
        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public ClientDuCompte(IRelaisDeSession relais, ClientHttp client, string racineApi)
        {
            this.client = new ClientAuthentifie(relais, client, racineApi);
        }

        /// <summary>Le compte du joueur.</summary>
        /// <returns>L'identifiant et le pseudo sur un succès, et l'issue dans tous les cas.</returns>
        public async Task<ReponseDuCompte> MonCompte()
        {
            var (issue, compte, _) = await client.Obtenir<Corps>(Chemin);
            // Un pseudo vide vaut aucun pseudo : un pseudo a 3 à 16 caractères.
            return compte?.id is { Length: > 0 }
                ? new ReponseDuCompte(issue, compte.id, string.IsNullOrEmpty(compte.pseudo) ? null : compte.pseudo)
                : new ReponseDuCompte(issue);
        }

        [Serializable]
        sealed class Corps
        {
            public string id;
            public string pseudo;
        }
    }
}
