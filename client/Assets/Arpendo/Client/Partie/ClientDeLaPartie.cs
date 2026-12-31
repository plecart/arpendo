using System;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// La partie active du joueur vue du serveur, en créer une et en rejoindre une : les routes
    /// <c>/v1/partie</c>, <c>/v1/invitation</c> et <c>/v1/compte/avertissement</c> (<c>api/README.md</c>,
    /// « Partie »), par <see cref="ClientAuthentifie"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un corps auquel manque un champ, ou dont un champ est hors de ses valeurs, n'est pas lu : la partie
    /// n'est ni rendue, ni tenue pour absente (spec UX §2.1).
    /// </para>
    /// <para>
    /// ponytail: <c>JsonUtility</c> rend le même objet, aux champs jamais posés, pour une clé
    /// <c>partie</c> à <c>null</c>, absente, d'un autre type qu'un objet, ou d'un objet sans aucun des
    /// champs attendus (mesuré sous Unity 6000.3.30f1 le 27 décembre 2026). La clé voisine,
    /// <c>avertissement_lu</c>, que la route rend toujours, écarte un corps venu d'ailleurs ; une route
    /// qui la garderait en perdant <c>partie</c> passerait pour « aucune partie ». Un analyseur qui
    /// distingue ces cas prendra la place de <c>JsonUtility</c> ici le jour où ce contrat bouge.
    /// </para>
    /// </remarks>
    public sealed class ClientDeLaPartie : IPartieDuJoueur
    {
        const string Chemin = "/v1/partie";
        const string CheminDeLInvitation = "/v1/invitation";
        const string CheminDeLAvertissement = "/v1/compte/avertissement";

        readonly ClientAuthentifie client;

        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public ClientDeLaPartie(IRelaisDeSession relais, ClientHttp client, string racineApi)
        {
            this.client = new ClientAuthentifie(relais, client, racineApi);
        }

        /// <inheritdoc/>
        public async Task<ReponseDeMaPartie> MaPartie(bool avecReprises)
        {
            var (issue, corps, avanceDuTelephone) = await client.Obtenir<CorpsDeMaPartie>(Chemin, avecReprises);
            if (!bool.TryParse(corps?.avertissement_lu, out var avertissementLu))
                return new ReponseDeMaPartie(issue);
            var partie = corps.partie.Lire(avanceDuTelephone);
            return partie != null || corps.partie.JamaisPose
                ? new ReponseDeMaPartie(issue, partie, avertissementLu)
                : new ReponseDeMaPartie(issue);
        }

        /// <inheritdoc/>
        public async Task<ReponseDInvitation> VerifierLeCode(string code)
        {
            var (issue, corps, _) = await client.Obtenir<CorpsDInvitation>(CheminDeLInvitation + "?code=" + Uri.EscapeDataString(code), avecReprises: false);
            var prises = corps?.couleurs_prises;
            return new ReponseDInvitation(issue, prises != null && prises.All(PaletteDesJoueurs.Contient) ? prises : null);
        }

        /// <inheritdoc/>
        public Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId) =>
            Participer(Chemin, new DemandeDeCreation { duration_seconds = duree.Secondes, color_id = colorId });

        /// <inheritdoc/>
        public Task<ReponseDeParticipation> Rejoindre(string code, int colorId) =>
            Participer(CheminDeLInvitation, new DemandeDeParticipation { code = code, color_id = colorId });

        /// <inheritdoc/>
        public Task<IssueAuthentifiee> DaterLAvertissement() =>
            // La route ne lit aucun corps : un objet vide.
            client.Envoyer(CheminDeLAvertissement, new object());

        async Task<ReponseDeParticipation> Participer(string chemin, object demande)
        {
            var (issue, corps, avanceDuTelephone) = await client.Poster<CorpsDePartie>(chemin, demande);
            return new ReponseDeParticipation(issue, corps?.Lire(avanceDuTelephone));
        }

        [Serializable]
        sealed class CorpsDeMaPartie
        {
            public CorpsDePartie partie;

            // Un booléen JSON, lu en texte : une clé absente laisse null, là où un bool rendrait faux.
            public string avertissement_lu;
        }

        [Serializable]
        sealed class CorpsDePartie
        {
            public string id;
            public string code;
            public string ends_at;
            public int steal_cooldown_seconds;
            public int color_id;
            public string pattern_id;

            // Vrai si le JSON n'a posé aucun champ : JsonUtility rend cet objet pour une partie à null. Un
            // champ présent mais à null y devient une chaîne vide.
            public bool JamaisPose =>
                id == null && code == null && ends_at == null && pattern_id == null && steal_cooldown_seconds == 0 && color_id == 0;

            // La partie, ou null si un champ manque ou sort de ses valeurs.
            public PartieActive Lire(TimeSpan? avanceDuTelephone) =>
                string.IsNullOrEmpty(id) || string.IsNullOrEmpty(code) || string.IsNullOrEmpty(pattern_id)
                || steal_cooldown_seconds <= 0 || !PaletteDesJoueurs.Contient(color_id)
                || !(ClientAuthentifie.LireLaDate(ends_at, avanceDuTelephone) is { } terme)
                    ? null
                    : new PartieActive(id, code, terme, steal_cooldown_seconds, color_id, pattern_id);
        }

        [Serializable]
        sealed class CorpsDInvitation
        {
            public int[] couleurs_prises;
        }

        [Serializable]
        sealed class DemandeDeCreation
        {
            public int duration_seconds;
            public int color_id;
        }

        [Serializable]
        sealed class DemandeDeParticipation
        {
            public string code;
            public int color_id;
        }
    }
}
