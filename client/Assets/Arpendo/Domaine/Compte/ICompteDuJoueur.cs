using System.Threading.Tasks;

namespace Arpendo.Domaine.Compte
{
    /// <summary>La réponse de <c>GET /v1/compte</c> : le compte, et l'issue de l'échange.</summary>
    public sealed class ReponseDuCompte
    {
        /// <summary>Une réponse.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        /// <param name="id">L'identifiant du compte, ou <c>null</c> si aucun compte n'a été lu.</param>
        /// <param name="pseudo">Son pseudo, ou <c>null</c>.</param>
        public ReponseDuCompte(IssueAuthentifiee issue, string id = null, string pseudo = null)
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
    /// La réponse de <c>GET /v1/compte/pseudo/disponibilite</c> : le pseudo se choisirait-il, sans rien
    /// réserver, et l'issue de l'échange.
    /// </summary>
    public sealed class ReponseDeDisponibilite
    {
        /// <summary>Une réponse.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        /// <param name="disponible">Vrai si le pseudo se choisirait.</param>
        /// <param name="motif">Le code du refus, ou <c>null</c>.</param>
        public ReponseDeDisponibilite(IssueAuthentifiee issue, bool disponible = false, string motif = null)
        {
            Issue = issue;
            Disponible = disponible;
            Motif = motif;
        }

        /// <summary>L'issue de l'échange authentifié.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>Vrai si le pseudo se choisirait ; faux aussi sans réponse lue.</summary>
        public bool Disponible { get; }

        /// <summary>
        /// Le code que rendrait <c>PUT /v1/compte/pseudo</c> : <c>pseudo_indisponible</c>,
        /// <c>pseudo_refuse</c>, <c>pseudo_format</c> ; <c>null</c> si le pseudo est disponible, ou sans
        /// réponse lue.
        /// </summary>
        public string Motif { get; }
    }

    /// <summary>
    /// Le compte du joueur vu du serveur, et le choix de son pseudo (ADR backend-09, « Décision »,
    /// point 4). Un refus ou une panne est une issue, jamais une exception.
    /// </summary>
    public interface ICompteDuJoueur
    {
        /// <summary>Le compte du joueur, <c>GET /v1/compte</c>.</summary>
        /// <returns>L'identifiant et le pseudo sur un succès, et l'issue dans tous les cas.</returns>
        Task<ReponseDuCompte> MonCompte();

        /// <summary>Dit si un pseudo se choisirait, <c>GET /v1/compte/pseudo/disponibilite</c>.</summary>
        /// <param name="pseudo">Le pseudo, au format.</param>
        /// <returns>La disponibilité et le motif d'un refus, et l'issue dans tous les cas.</returns>
        Task<ReponseDeDisponibilite> Disponibilite(string pseudo);

        /// <summary>
        /// Enregistre le pseudo du compte, <c>PUT /v1/compte/pseudo</c> : une seule fois dans la vie du
        /// compte, et sans reprise. Seul un 401, qui précède l'écriture, rejoue l'envoi, une fois
        /// (<see cref="EchangeAuthentifie"/>).
        /// </summary>
        /// <param name="pseudo">Le pseudo choisi.</param>
        /// <returns>L'issue ; sur un refus, son code est dans <c>Echange.Raison</c>.</returns>
        Task<IssueAuthentifiee> ChoisirLePseudo(string pseudo);
    }
}
