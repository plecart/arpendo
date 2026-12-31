using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Domaine.Partie
{
    /// <summary>La partie active du joueur, et sa participation (<c>api/README.md</c>, « Partie »).</summary>
    public sealed class PartieActive
    {
        /// <summary>Une partie active.</summary>
        /// <param name="id">L'identifiant de la partie.</param>
        /// <param name="code">Son code.</param>
        /// <param name="endsAt">Son terme.</param>
        /// <param name="verrouSecondes">Son verrou de vol, en secondes.</param>
        /// <param name="colorId">La couleur du joueur.</param>
        /// <param name="patternId">Le motif du joueur.</param>
        public PartieActive(string id, string code, DateTimeOffset endsAt, int verrouSecondes, int colorId, string patternId)
        {
            Id = id;
            Code = code;
            EndsAt = endsAt;
            VerrouSecondes = verrouSecondes;
            ColorId = colorId;
            PatternId = patternId;
        }

        /// <summary>L'identifiant de la partie.</summary>
        public string Id { get; }

        /// <summary>Le code de partie, à donner à qui veut la rejoindre.</summary>
        public string Code { get; }

        /// <summary>Le terme de la partie, à l'heure du téléphone : il se compare à son horloge, même fausse.</summary>
        public DateTimeOffset EndsAt { get; }

        /// <summary>Le verrou de vol, en secondes, figé à la création de la partie.</summary>
        public int VerrouSecondes { get; }

        /// <summary>La couleur du joueur, dans <see cref="PaletteDesJoueurs"/>.</summary>
        public int ColorId { get; }

        /// <summary>Le motif du joueur : <c>plein</c> au MVP.</summary>
        public string PatternId { get; }
    }

    /// <summary>La réponse de <c>GET /v1/partie</c>, et l'issue de l'échange.</summary>
    public sealed class ReponseDeMaPartie
    {
        /// <summary>Une réponse sans lecture : un échec, ou un succès dont le corps ne se lit pas.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        public ReponseDeMaPartie(IssueAuthentifiee issue)
        {
            Issue = issue;
        }

        /// <summary>Une réponse lue.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        /// <param name="partie">La partie active, ou <c>null</c> : le joueur n'en a pas.</param>
        /// <param name="avertissementLu">Vrai si le joueur a lu l'avertissement « Joue prudemment ».</param>
        public ReponseDeMaPartie(IssueAuthentifiee issue, PartieActive partie, bool avertissementLu)
            : this(issue)
        {
            Lue = true;
            Partie = partie;
            AvertissementLu = avertissementLu;
        }

        /// <summary>L'issue de l'échange authentifié.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>
        /// Vrai si le serveur a dit si le joueur a une partie active. Faux, <see cref="Partie"/> ne dit
        /// rien : son absence n'est pas « aucune partie » (spec UX §2.1).
        /// </summary>
        public bool Lue { get; }

        /// <summary>La partie active ; <c>null</c> si le joueur n'en a pas, ou sans lecture.</summary>
        public PartieActive Partie { get; }

        /// <summary>Vrai si le joueur a lu l'avertissement « Joue prudemment » ; faux sans lecture.</summary>
        public bool AvertissementLu { get; }
    }

    /// <summary>La réponse de <c>GET /v1/invitation</c>, et l'issue de l'échange.</summary>
    public sealed class ReponseDInvitation
    {
        /// <summary>Une réponse.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        /// <param name="couleursPrises">Les <c>color_id</c> pris, ou <c>null</c>.</param>
        public ReponseDInvitation(IssueAuthentifiee issue, IReadOnlyList<int> couleursPrises = null)
        {
            Issue = issue;
            CouleursPrises = couleursPrises;
        }

        /// <summary>L'issue de l'échange authentifié ; sur un refus, son code est dans
        /// <c>Echange.Raison</c>.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>Les <c>color_id</c> déjà pris dans la partie du code, sur un succès dont le corps les
        /// porte ; <c>null</c> sinon.</summary>
        public IReadOnlyList<int> CouleursPrises { get; }
    }

    /// <summary>La réponse de <c>POST /v1/partie</c> et de <c>POST /v1/invitation</c>, et l'issue de
    /// l'échange.</summary>
    public sealed class ReponseDeParticipation
    {
        /// <summary>Une réponse.</summary>
        /// <param name="issue">L'issue de l'échange authentifié.</param>
        /// <param name="partie">La partie, ou <c>null</c>.</param>
        public ReponseDeParticipation(IssueAuthentifiee issue, PartieActive partie = null)
        {
            Issue = issue;
            Partie = partie;
        }

        /// <summary>L'issue de l'échange authentifié ; sur un refus, son code est dans
        /// <c>Echange.Raison</c>.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>
        /// La partie créée ou rejointe ; <c>null</c> sur un échec, et sur un succès dont le corps ne se lit
        /// pas : le joueur est alors dans la partie, que <see cref="IPartieDuJoueur.MaPartie"/> relit.
        /// </summary>
        public PartieActive Partie { get; }
    }

    /// <summary>
    /// La partie active du joueur vue du serveur, en créer une et en rejoindre une (<c>api/README.md</c>,
    /// « Partie »). Un refus ou une panne est une issue, jamais une exception. Une lecture que lance un geste
    /// du joueur n'a qu'une tentative : hors ligne, son échec se rend aussitôt.
    /// </summary>
    public interface IPartieDuJoueur
    {
        /// <summary>La partie active du joueur, ou son absence, <c>GET /v1/partie</c>.</summary>
        /// <param name="avecReprises">Vrai au démarrage : le réseau absent est repris sans fin. Faux sur un
        /// geste du joueur, qui attend sa réponse : une seule tentative (spec UX §5.1).</param>
        /// <returns>La partie et la lecture de l'avertissement sur un succès, et l'issue dans tous les
        /// cas.</returns>
        Task<ReponseDeMaPartie> MaPartie(bool avecReprises);

        /// <summary>
        /// Vérifie un code sans rien réserver, <c>GET /v1/invitation</c>. Sans reprise : hors ligne, la
        /// vérification échoue (spec UX §5.2).
        /// </summary>
        /// <param name="code">Le code, complet et normalisé (<see cref="CodeDePartie"/>).</param>
        /// <returns>Les couleurs prises sur un succès, et l'issue dans tous les cas.</returns>
        Task<ReponseDInvitation> VerifierLeCode(string code);

        /// <summary>
        /// Crée une partie et y entre, <c>POST /v1/partie</c>, sans reprise : seul un 401, qui précède
        /// l'écriture, rejoue l'envoi, une fois (<see cref="EchangeAuthentifie"/>).
        /// </summary>
        /// <param name="duree">La durée de la partie.</param>
        /// <param name="colorId">La couleur du joueur, dans <see cref="PaletteDesJoueurs"/>.</param>
        /// <returns>La partie sur un succès, et l'issue dans tous les cas.</returns>
        Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId);

        /// <summary>Rejoint la partie d'un code, <c>POST /v1/invitation</c>, sans reprise, comme
        /// <see cref="Creer"/>.</summary>
        /// <param name="code">Le code, complet et normalisé (<see cref="CodeDePartie"/>).</param>
        /// <param name="colorId">La couleur du joueur, dans <see cref="PaletteDesJoueurs"/>.</param>
        /// <returns>La partie sur un succès, et l'issue dans tous les cas.</returns>
        Task<ReponseDeParticipation> Rejoindre(string code, int colorId);

        /// <summary>
        /// Date la lecture de l'avertissement « Joue prudemment », <c>PUT /v1/compte/avertissement</c>,
        /// sans reprise : le serveur garde la première date.
        /// </summary>
        /// <returns>L'issue.</returns>
        Task<IssueAuthentifiee> DaterLAvertissement();
    }
}
