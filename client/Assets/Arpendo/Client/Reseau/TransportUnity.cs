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
    /// flux SSE a le sien, sous <c>Flux/</c> —, derrière le <see cref="ClientHttp"/> du domaine qui la
    /// reprend : un <c>GET</c>, sans reprise, classé par <see cref="ClassificationDesEchanges"/> — la
    /// réponse, ou la panne et l'état du réseau au moment de l'échec
    /// (<c>Application.internetReachability</c>). À appeler depuis le fil d'Unity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Seuls <c>Success</c> et <c>ProtocolError</c> portent une réponse HTTP (doc Unity 6000.3,
    /// <c>UnityWebRequest.Result</c>). Tout autre résultat est une panne : <c>ConnectionError</c>, dont
    /// un corps coupé en route (<c>TransportUnityTests</c>), et <c>DataProcessingError</c>, le serveur
    /// joint mais des données qui ne se traitent pas.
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

        /// <inheritdoc/>
        public async Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes)
        {
            using var requete = UnityWebRequest.Get(url);
            requete.timeout = delaiSecondes;
            requete.redirectLimit = 0;
            foreach (var entete in entetes)
                requete.SetRequestHeader(entete.Key, entete.Value);
            // Avant l'envoi, jamais après la réponse : EchangeHttp.AvanceDuTelephone dit pourquoi.
            var envoi = maintenant();
            await Fin(requete.SendWebRequest());

            if (requete.result != UnityWebRequest.Result.Success && requete.result != UnityWebRequest.Result.ProtocolError)
            {
                var reseauPresent = Application.internetReachability != NetworkReachability.NotReachable;
                return new EchangeHttp(ClassificationDesEchanges.ClasserLaPanne(requete.error == ErreurDeDelai, reseauPresent), null);
            }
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
