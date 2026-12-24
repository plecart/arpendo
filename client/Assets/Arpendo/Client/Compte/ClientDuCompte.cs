using System;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le compte du joueur vu du serveur, et le choix de son pseudo : les routes <c>/v1/compte</c>
    /// (<c>api/README.md</c>, « Authentification »), par <see cref="ClientAuthentifie"/>.
    /// </summary>
    public sealed class ClientDuCompte : ICompteDuJoueur
    {
        const string Chemin = "/v1/compte";
        const string CheminDuPseudo = Chemin + "/pseudo";

        readonly ClientAuthentifie client;

        /// <summary>Un client du compte.</summary>
        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public ClientDuCompte(IRelaisDeSession relais, ClientHttp client, string racineApi)
        {
            this.client = new ClientAuthentifie(relais, client, racineApi);
        }

        /// <inheritdoc/>
        public async Task<ReponseDuCompte> MonCompte()
        {
            var (issue, compte, _) = await client.Obtenir<Corps>(Chemin);
            // Un pseudo vide vaut aucun pseudo : un pseudo a 3 à 16 caractères.
            return compte?.id is { Length: > 0 }
                ? new ReponseDuCompte(issue, compte.id, string.IsNullOrEmpty(compte.pseudo) ? null : compte.pseudo)
                : new ReponseDuCompte(issue);
        }

        /// <inheritdoc/>
        public async Task<ReponseDeDisponibilite> Disponibilite(string pseudo)
        {
            var (issue, corps, _) = await client.Obtenir<CorpsDeDisponibilite>(CheminDuPseudo + "/disponibilite?pseudo=" + Uri.EscapeDataString(pseudo));
            return corps == null
                ? new ReponseDeDisponibilite(issue)
                : new ReponseDeDisponibilite(issue, corps.disponible, string.IsNullOrEmpty(corps.motif) ? null : corps.motif);
        }

        /// <inheritdoc/>
        public Task<IssueAuthentifiee> ChoisirLePseudo(string pseudo) => client.Envoyer(CheminDuPseudo, new CorpsDuPseudo { pseudo = pseudo });

        [Serializable]
        sealed class Corps
        {
            public string id;
            public string pseudo;
        }

        [Serializable]
        sealed class CorpsDeDisponibilite
        {
            public bool disponible;
            public string motif;
        }

        [Serializable]
        sealed class CorpsDuPseudo
        {
            public string pseudo;
        }
    }
}
