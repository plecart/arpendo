using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace Arpendo.Domaine.Reseau
{
    /// <summary>Un échange HTTP classé, les octets de son corps, et l'avance du téléphone sur le
    /// serveur.</summary>
    public sealed class EchangeHttp
    {
        /// <summary>Un échange et son corps.</summary>
        /// <param name="echange">L'échange, classé par <see cref="ClassificationDesEchanges"/>.</param>
        /// <param name="corps">Les octets du corps, ou <c>null</c> : une panne n'en a pas.</param>
        /// <param name="avanceDuTelephone">L'avance du téléphone sur le serveur, ou <c>null</c> : une
        /// panne n'en a pas.</param>
        public EchangeHttp(EchangeClasse echange, byte[] corps, TimeSpan? avanceDuTelephone = null)
        {
            Echange = echange;
            Corps = corps;
            AvanceDuTelephone = avanceDuTelephone;
        }

        /// <summary>L'échange classé.</summary>
        public EchangeClasse Echange { get; }

        /// <summary>Les octets du corps, ou <c>null</c>.</summary>
        public byte[] Corps { get; }

        /// <summary>
        /// L'avance de l'horloge du téléphone sur celle du serveur, négative si elle retarde : l'heure
        /// du téléphone juste avant l'envoi de la tentative, moins l'en-tête <c>Date</c> de la réponse,
        /// lu par <see cref="DateHttp"/>. <c>null</c> pour une panne, et si l'en-tête est absent ou
        /// illisible.
        /// </summary>
        /// <remarks>
        /// Le trajet et l'attente de la réponse la diminuent : l'expiration qu'elle ramène à l'heure du
        /// téléphone vient trop tôt plutôt que trop tard. Seul l'âge de <c>Date</c> joue dans l'autre
        /// sens, de l'ordre de deux secondes : elle est à la seconde entière, et uvicorn la rafraîchit
        /// une fois par seconde. L'heure du téléphone lue après la réponse y ajouterait tout le temps que
        /// l'application passe suspendue avant de la lire.
        /// </remarks>
        public TimeSpan? AvanceDuTelephone { get; }
    }

    /// <summary>
    /// Une seule tentative d'échange HTTP, sans reprise : la frontière entre le client du domaine et
    /// le moteur réseau, derrière laquelle un test met un faux serveur.
    /// </summary>
    /// <remarks>
    /// Elle classe elle-même ce qu'elle obtient, par <see cref="ClassificationDesEchanges"/> : la
    /// réponse, ou la panne et l'état du réseau au moment de l'échec, que seul le moteur connaît. Un
    /// corps coupé en route est une panne, jamais une réponse.
    /// </remarks>
    public interface ITentativeHttp
    {
        /// <summary>Envoie un <c>GET</c>, puis classe son échange.</summary>
        /// <param name="url">L'URL complète.</param>
        /// <param name="entetes">Les en-têtes de la requête, par nom.</param>
        /// <param name="delaiSecondes">Le délai au-delà duquel la tentative est abandonnée, en
        /// <see cref="IssueDEchange.DelaiDepasse"/> — ou en <see cref="IssueDEchange.PasDeReseau"/>
        /// si le réseau est alors absent.</param>
        /// <returns>L'échange classé et son corps ; une panne est un échange, jamais une exception.</returns>
        Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes);

        /// <summary>Envoie un corps, puis classe son échange comme <see cref="Obtenir"/>.</summary>
        /// <param name="methode">La méthode HTTP : <c>PUT</c> ou <c>POST</c>.</param>
        /// <param name="url">L'URL complète.</param>
        /// <param name="entetes">Les en-têtes de la requête, par nom, <c>Content-Type</c> compris.</param>
        /// <param name="corps">Les octets du corps.</param>
        /// <param name="delaiSecondes">Le délai, comme pour <see cref="Obtenir"/>.</param>
        /// <returns>L'échange classé et son corps ; une panne est un échange, jamais une exception.</returns>
        Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes);
    }

    /// <summary>
    /// Le client HTTP unique du processus Unity (story 21 ; ADR client-03, « Décision » : le contrat
    /// REST est dans le domaine). Chaque requête porte <c>X-Client-Build</c>, chaque tentative est
    /// bornée à 10 s, un <c>GET</c> reprend le réseau absent et un 429 à court délai par
    /// <see cref="Reprises"/>, sauf si l'appelant s'en passe, un <c>PUT</c> et un <c>POST</c> ne
    /// reprennent rien, et une 426 arrête tout échange pour la vie du processus.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Il ne détient aucun jeton (ADR backend-11, « Décision », point 2) : une route à jeton passe
    /// par <c>EchangeAuthentifie</c>, qui pose l'en-tête <c>Authorization</c> et l'appelle.
    /// </para>
    /// <para>
    /// Le serveur injoignable — injoignable, délai dépassé, 5xx — est rendu dès la première
    /// tentative : au démarrage, il mène à « Réessayer » (spec UX §2.1 ; décision 4 de l'issue
    /// #188).
    /// </para>
    /// </remarks>
    public sealed class ClientHttp
    {
        /// <summary>
        /// Le délai d'une tentative, en secondes : il borne l'écran d'attente sans indicateur de
        /// progression (spec UX §2.1, « 10 s par tentative »).
        /// </summary>
        public const int DelaiDeTentativeSecondes = 10;

        /// <summary>
        /// L'en-tête du numéro de build, que lit le contrôle de version du serveur
        /// (<c>api/src/arpendo_api/core/version.py</c>).
        /// </summary>
        public const string EnTeteDeBuild = "X-Client-Build";

        readonly ITentativeHttp tentative;
        readonly Reprises reprises;
        readonly string numeroDeBuild;

        /// <summary>Un client HTTP.</summary>
        /// <param name="tentative">Une tentative d'échange.</param>
        /// <param name="reprises">Les reprises du processus.</param>
        /// <param name="numeroDeBuild">Le <c>versionCode</c> de l'application, 1 ou plus.</param>
        /// <exception cref="ArgumentNullException"><paramref name="tentative"/> ou
        /// <paramref name="reprises"/> est <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="numeroDeBuild"/> est sous 1 :
        /// la numérotation des builds commence à 1, et le serveur refuserait chaque requête.</exception>
        public ClientHttp(ITentativeHttp tentative, Reprises reprises, long numeroDeBuild)
        {
            if (numeroDeBuild < 1)
                throw new ArgumentOutOfRangeException(nameof(numeroDeBuild), numeroDeBuild, "La numérotation des builds commence à 1.");
            this.tentative = tentative ?? throw new ArgumentNullException(nameof(tentative));
            this.reprises = reprises ?? throw new ArgumentNullException(nameof(reprises));
            this.numeroDeBuild = numeroDeBuild.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Vrai dès qu'une 426 a été reçue, de quelque route que ce soit, et pour toute la vie du
        /// processus : l'écran bloquant « Mise à jour nécessaire » (cadrage §14.1 ; spec UX §11.2).
        /// </summary>
        public bool MiseAJourRequise { get; private set; }

        /// <summary>Signalé une seule fois, quand <see cref="MiseAJourRequise"/> devient vrai.</summary>
        public event Action MiseAJourRequiseConstatee;

        /// <summary>
        /// Envoie un <c>GET</c> : une tentative, reprise tant que le réseau est absent ou que le
        /// serveur demande d'attendre, dans la limite de 10 s (<see cref="Reprises.Mener{T}"/>).
        /// </summary>
        /// <param name="url">L'URL complète.</param>
        /// <param name="entetes">Les en-têtes de l'appelant, ou <c>null</c>. Ils sont portés tels
        /// quels, sans être modifiés, sauf <c>X-Client-Build</c> : le nom d'un en-tête ne tenant pas
        /// compte de la casse (RFC 9110, §5.1), celui de l'appelant, en toute casse, cède la place au
        /// numéro de build du processus.</param>
        /// <param name="avecReprises">Faux pour une seule tentative, comme <see cref="Envoyer"/> : un
        /// geste du joueur qui échoue hors ligne, au lieu d'attendre le réseau (spec UX §5.2).</param>
        /// <returns>
        /// L'échange de la tentative qui passe ; après une 426, un échange
        /// <see cref="IssueDEchange.MiseAJourRequise"/> sans corps, et sans tentative — y compris pour
        /// une requête dont la reprise attendait. Les continuations reprennent sur le contexte de
        /// l'appelant : le fil d'Unity, d'où <c>UnityWebRequest</c> doit partir.
        /// </returns>
        public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes = null, bool avecReprises = true)
        {
            var avecBuild = AvecBuild(entetes);
            Task<EchangeHttp> UneFois() => Tenter(() => tentative.Obtenir(url, avecBuild, DelaiDeTentativeSecondes));
            return avecReprises ? reprises.Mener(UneFois, echange => echange.Echange) : UneFois();
        }

        /// <summary>
        /// Envoie un corps JSON : une seule tentative, sans <see cref="Reprises"/>. Une écriture
        /// irréversible ne repart pas d'elle-même, ni sur le réseau absent ni sur un 429
        /// (décision 4 de l'issue #189) : l'appelant reçoit l'échange, quel qu'il soit, et
        /// <see cref="Reprises.ReseauAbsent"/> n'en dit rien.
        /// </summary>
        /// <param name="methode">La méthode HTTP : <c>PUT</c> ou <c>POST</c>.</param>
        /// <param name="url">L'URL complète.</param>
        /// <param name="corps">Les octets du corps, du JSON : <c>Content-Type</c> le dit, à la place de
        /// celui de l'appelant.</param>
        /// <param name="entetes">Les en-têtes de l'appelant, ou <c>null</c>, portés comme par
        /// <see cref="Obtenir"/>.</param>
        /// <returns>L'échange de la tentative ; après une 426, celui que rend <see cref="Obtenir"/>, sans
        /// tentative.</returns>
        public Task<EchangeHttp> Envoyer(string methode, string url, byte[] corps, IReadOnlyDictionary<string, string> entetes = null)
        {
            var completes = AvecBuild(entetes);
            completes["Content-Type"] = "application/json";
            return Tenter(() => tentative.Envoyer(methode, url, completes, corps, DelaiDeTentativeSecondes));
        }

        // Une copie des en-têtes de l'appelant, sans casse dans les noms, et le numéro de build. Le
        // retrait puis l'ajout donnent au nom de l'en-tête de build sa casse canonique.
        Dictionary<string, string> AvecBuild(IReadOnlyDictionary<string, string> entetes)
        {
            var copie = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entete in entetes ?? new Dictionary<string, string>())
                copie[entete.Key] = entete.Value;
            copie.Remove(EnTeteDeBuild);
            copie.Add(EnTeteDeBuild, numeroDeBuild);
            return copie;
        }

        // Une tentative, sauf après une 426, et le constat de celle qu'elle reçoit.
        async Task<EchangeHttp> Tenter(Func<Task<EchangeHttp>> envoi)
        {
            if (MiseAJourRequise)
                return new EchangeHttp(new EchangeClasse(IssueDEchange.MiseAJourRequise), null);
            var echange = await envoi();
            // Une autre requête en vol a pu constater la 426 pendant cette tentative.
            if (echange.Echange.Issue == IssueDEchange.MiseAJourRequise && !MiseAJourRequise)
            {
                MiseAJourRequise = true;
                MiseAJourRequiseConstatee?.Invoke();
            }
            return echange;
        }
    }
}
