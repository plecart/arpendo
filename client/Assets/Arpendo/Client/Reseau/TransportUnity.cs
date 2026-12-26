using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;
using UnityEngine;
using UnityEngine.Networking;

namespace Arpendo.Client.Reseau
{
    /// <summary>
    /// La tentative HTTP par <c>UnityWebRequest</c>, seul transport des requêtes REST du processus — le
    /// flux SSE a le sien, sous <c>Flux/</c> —, derrière le <see cref="ClientHttp"/> du domaine, qui
    /// décide des reprises : un <c>GET</c>, un <c>PUT</c> ou un <c>POST</c>, classé par
    /// <see cref="ClassificationDesEchanges"/> — la réponse, ou la panne et l'état du réseau au moment de
    /// l'échec (<see cref="ReseauPresent"/>). À appeler depuis le fil d'Unity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Seuls <c>Success</c> et <c>ProtocolError</c> portent une réponse HTTP (doc Unity 6000.3,
    /// <c>UnityWebRequest.Result</c>). Tout autre résultat est une panne : <c>ConnectionError</c>, dont
    /// un corps coupé en route (<c>TransportUnityTests</c>), et <c>DataProcessingError</c>, le serveur
    /// joint mais des données qui ne se traitent pas.
    /// </para>
    /// <para>
    /// Un envoi sans <c>Content-Type</c> de l'appelant part sous celui du moteur, en général
    /// <c>application/octet-stream</c> (doc Unity 6000.3, <c>UploadHandler.contentType</c>).
    /// </para>
    /// <para>
    /// Les redirections ne sont pas suivies, comme par le client HTTP de <c>:capture</c> : une route
    /// redirigée pourrait emporter ailleurs l'en-tête <c>Authorization</c>. <c>UnityWebRequest</c>
    /// arrête alors la requête sur une erreur (doc Unity 6000.3, <c>redirectLimit</c>). Aucun
    /// <c>certificateHandler</c> : la plateforme valide le certificat contre son magasin d'autorités
    /// (doc Unity 6000.3, <c>certificateHandler</c>).
    /// </para>
    /// </remarks>
    public sealed class TransportUnity : ITentativeHttp
    {
        // Le texte d'UnityWebRequest.error quand le délai expire (doc Unity 6000.3, « timeout »).
        const string ErreurDeDelai = "Request timeout";

        readonly Func<DateTimeOffset> maintenant;

        /// <summary>Un transport.</summary>
        /// <param name="maintenant">L'heure du téléphone, lue avant l'envoi de chaque tentative ; par
        /// défaut, <see cref="DateTimeOffset.UtcNow"/>.</param>
        public TransportUnity(Func<DateTimeOffset> maintenant = null)
        {
            this.maintenant = maintenant ?? (() => DateTimeOffset.UtcNow);
        }

        /// <summary>Vrai si le téléphone a un réseau, joignable ou non au-delà.</summary>
        public static bool ReseauPresent => Application.internetReachability != NetworkReachability.NotReachable;

        /// <inheritdoc/>
        public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes) =>
            Tenter(UnityWebRequest.Get(url), entetes, delaiSecondes);

        /// <inheritdoc/>
        public Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes) =>
            Tenter(new UnityWebRequest(url, methode, new DownloadHandlerBuffer(), new UploadHandlerRaw(corps)), entetes, delaiSecondes);

        // Envoie la requête, la classe et la libère.
        async Task<EchangeHttp> Tenter(UnityWebRequest prete, IReadOnlyDictionary<string, string> entetes, int delaiSecondes)
        {
            using var requete = prete;
            requete.timeout = delaiSecondes;
            requete.redirectLimit = 0;
            foreach (var entete in entetes)
                requete.SetRequestHeader(entete.Key, entete.Value);
            // Avant l'envoi, jamais après la réponse : EchangeHttp.AvanceDuTelephone dit pourquoi.
            var envoi = maintenant();
            await Fin(requete.SendWebRequest());

            if (requete.result != UnityWebRequest.Result.Success && requete.result != UnityWebRequest.Result.ProtocolError)
                return new EchangeHttp(ClassificationDesEchanges.ClasserLaPanne(requete.error == ErreurDeDelai, ReseauPresent), null);
            var corps = requete.downloadHandler.data;
            var echange = ClassificationDesEchanges.ClasserLaReponse((int)requete.responseCode, requete.GetResponseHeader("Retry-After"), corps);
            return new EchangeHttp(echange, corps, envoi - DateHttp.Lire(requete.GetResponseHeader("Date")));
        }

        // La fin de l'opération : un gestionnaire inscrit après elle est appelé aussitôt (AsyncOperation.completed).
        static Task Fin(AsyncOperation operation)
        {
            var fin = new TaskCompletionSource<bool>();
            operation.completed += _ => fin.SetResult(true);
            return fin.Task;
        }
    }
}
