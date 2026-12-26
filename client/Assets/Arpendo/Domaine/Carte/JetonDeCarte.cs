using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// La réponse à une demande de jeton Mapbox temporaire, <c>GET /v1/map-token</c> : un jeton et son
    /// expiration, ou l'échec. Exactement l'un des deux est renseigné.
    /// </summary>
    public sealed class ReponseDeJeton
    {
        /// <summary>Un jeton reçu.</summary>
        /// <param name="jeton">Le jeton, à garder en mémoire seulement : ni disque ni journal.</param>
        /// <param name="expiration">Son expiration, à l'heure du téléphone, celle que reçoit
        /// <see cref="JetonDeCarte.Tic"/> : le serveur la rend à la sienne.</param>
        /// <exception cref="ArgumentException"><paramref name="jeton"/> est <c>null</c> ou vide.</exception>
        public ReponseDeJeton(string jeton, DateTimeOffset expiration)
        {
            if (string.IsNullOrEmpty(jeton))
                throw new ArgumentException("Une réponse sans échec porte un jeton.", nameof(jeton));
            Jeton = jeton;
            Expiration = expiration;
        }

        /// <summary>Une demande sans jeton.</summary>
        /// <param name="echec">L'issue de l'échange qui n'en a pas rendu.</param>
        /// <exception cref="ArgumentNullException"><paramref name="echec"/> est <c>null</c>.</exception>
        public ReponseDeJeton(IssueAuthentifiee echec)
        {
            Echec = echec ?? throw new ArgumentNullException(nameof(echec));
        }

        /// <summary>Le jeton ; <c>null</c> si <see cref="Echec"/> est renseigné.</summary>
        public string Jeton { get; }

        /// <summary>L'expiration de <see cref="Jeton"/> ; sans objet s'il est <c>null</c>.</summary>
        public DateTimeOffset Expiration { get; }

        /// <summary>L'échec ; <c>null</c> si <see cref="Jeton"/> est renseigné.</summary>
        public IssueAuthentifiee Echec { get; }
    }

    /// <summary>
    /// Le jeton Mapbox temporaire de la carte, gardé en mémoire seulement : quand le demander, quand le
    /// renouveler, et lequel rendre à la source de tuiles. L'heure lui arrive par <see cref="Tic"/>, à
    /// chaque image ; il ne tient ni minuterie ni horloge.
    /// </summary>
    /// <remarks>
    /// <para>
    /// La première demande part au premier <see cref="Tic"/>, la suivante 4 minutes avant l'expiration
    /// du jeton : à 5 minutes, le serveur servirait encore le même (<c>documents/setup/mapbox.md</c>,
    /// §3). Au retour au premier plan, un jeton expiré est redemandé de même, au premier <see cref="Tic"/>.
    /// </para>
    /// <para>
    /// Un essai manqué est un échec, quel qu'il soit, une exception, ou un jeton qu'il fallait déjà
    /// renouveler quand sa demande est partie. Il est suivi d'une attente de 30 s, puis 1, 2, 4, 8 et
    /// 15 min aux suivants, ou du délai d'un 429 s'il est plus long : une panne qui dure reste sous les
    /// 10 demandes par heure et par compte de la route. Un jeton qui n'est pas dans ce cas remet le
    /// compte à zéro. Un essai manqué ne retire pas un jeton encore valide.
    /// </para>
    /// <para>
    /// La fin d'une demande n'est connue qu'au <see cref="Tic"/> suivant, qui date le début de
    /// l'attente : elle s'allonge du temps passé sans <see cref="Tic"/>, l'arrière-plan compris.
    /// </para>
    /// <para>
    /// L'expiration est à l'heure du téléphone, comme <see cref="Tic"/> : une horloge fausse ne change
    /// rien. Limite : une horloge changée après l'envoi de la demande fait renouveler ce jeton trop tôt
    /// ou trop tard, et rendre dans le second cas un jeton déjà expiré ; le suivant est de nouveau juste.
    /// </para>
    /// <para>
    /// Limite : une réponse sans l'heure du serveur laisse l'expiration à cette heure, et une horloge
    /// fausse de plus que la marge a alors cet effet à chaque jeton. En avance d'environ une demi-heure à
    /// trois quarts d'heure, elle peut faire partir 11 ou 12 demandes en une heure (mesuré le 22 décembre
    /// 2026 sur un faux serveur) : le 429 de la route les arrête, et son délai est attendu. En avance de
    /// toute la durée du jeton, elle n'en laisse aucun, et le bandeau n'en dit rien.
    /// </para>
    /// </remarks>
    public sealed class JetonDeCarte
    {
        static readonly TimeSpan Marge = TimeSpan.FromMinutes(4);

        // L'attente après le n-ième essai manqué de suite ; la dernière est le plafond.
        static readonly TimeSpan[] Attentes =
        {
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(2),
            TimeSpan.FromMinutes(4),
            TimeSpan.FromMinutes(8),
            TimeSpan.FromMinutes(15),
        };

        readonly Func<Task<ReponseDeJeton>> demander;
        string jeton;
        DateTimeOffset expiration;
        bool enVol;

        // Les essais manqués de suite, l'attente qui suit le dernier, et son début ; null : à dater au
        // prochain Tic.
        int manques;
        TimeSpan attente;
        DateTimeOffset? debutDAttente;

        /// <summary>Aucun jeton, et la première demande due.</summary>
        /// <param name="demander">Une demande au serveur.</param>
        /// <exception cref="ArgumentNullException"><paramref name="demander"/> est <c>null</c>.</exception>
        public JetonDeCarte(Func<Task<ReponseDeJeton>> demander)
        {
            this.demander = demander ?? throw new ArgumentNullException(nameof(demander));
        }

        /// <summary>
        /// Le dernier échec rendu par une demande, à journaliser ; <c>null</c> avant lui, et dès qu'un
        /// jeton est reçu. Une exception n'y change rien : elle remonte par <see cref="Tic"/>, et
        /// <see cref="DemandeEnException"/> la retient.
        /// </summary>
        public IssueAuthentifiee DernierEchec { get; private set; }

        /// <summary>
        /// Vrai si la dernière demande finie l'a été par une exception ; faux avant elle, et dès la
        /// réponse suivante, échec compris.
        /// </summary>
        public bool DemandeEnException { get; private set; }

        /// <summary>Lance une demande si elle est due et qu'aucune n'est en vol.</summary>
        /// <param name="maintenant">L'heure du téléphone.</param>
        /// <returns>La demande lancée, une tâche terminée sinon. Une exception de la demande remonte par
        /// elle.</returns>
        public Task Tic(DateTimeOffset maintenant) =>
            enVol || !ARenouveler(maintenant) || EnAttente(maintenant)
                ? Task.CompletedTask
                : Demander(maintenant);

        /// <summary>Le jeton que la source de tuiles emploie.</summary>
        /// <param name="maintenant">L'heure du téléphone.</param>
        /// <returns>Le dernier jeton reçu ; <c>null</c> si aucun ne l'a été, ou s'il a expiré.</returns>
        public string Courant(DateTimeOffset maintenant) => maintenant < expiration ? jeton : null;

        // Vrai aussi avant le premier jeton : l'expiration est alors la plus ancienne des dates.
        bool ARenouveler(DateTimeOffset maintenant) => expiration - maintenant <= Marge;

        bool EnAttente(DateTimeOffset maintenant)
        {
            if (manques == 0)
                return false;
            // Une horloge corrigée en arrière fait repartir l'attente, au lieu de la geler jusqu'à ce
            // qu'elle rattrape son début.
            if (debutDAttente == null || maintenant < debutDAttente)
                debutDAttente = maintenant;
            return maintenant - debutDAttente < attente;
        }

        async Task Demander(DateTimeOffset maintenant)
        {
            enVol = true;
            // Manqué jusqu'à preuve du contraire : une exception n'a rien d'autre à noter.
            attente = Attentes[Math.Min(manques, Attentes.Length - 1)];
            manques++;
            debutDAttente = null;
            try
            {
                var reponse = await demander();
                DernierEchec = reponse.Echec;
                DemandeEnException = false;
                if (reponse.Echec == null)
                {
                    jeton = reponse.Jeton;
                    expiration = reponse.Expiration;
                    if (!ARenouveler(maintenant))
                        manques = 0;
                }
                else if (reponse.Echec.Echange?.DelaiSecondes is int secondes && secondes > attente.TotalSeconds)
                {
                    attente = TimeSpan.FromSeconds(secondes);
                }
            }
            catch
            {
                DemandeEnException = true;
                throw;
            }
            finally
            {
                enVol = false;
            }
        }
    }
}
