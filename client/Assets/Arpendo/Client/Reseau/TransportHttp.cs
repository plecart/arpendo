using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;
using UnityEngine;
using UnityEngine.Networking;

namespace Arpendo.Client.Reseau
{
    /// <summary>Un échange HTTP classé, et les octets de son corps.</summary>
    public sealed class ReponseHttp
    {
        /// <summary>Un échange et son corps.</summary>
        /// <param name="echange">L'échange, classé par <see cref="ClassificationDesEchanges"/>.</param>
        /// <param name="corps">Les octets du corps, ou <c>null</c> : une panne n'en a pas.</param>
        public ReponseHttp(EchangeClasse echange, byte[] corps)
        {
            Echange = echange;
            Corps = corps;
        }

        /// <summary>L'échange classé.</summary>
        public EchangeClasse Echange { get; }

        /// <summary>Les octets du corps, ou <c>null</c>.</summary>
        public byte[] Corps { get; }
    }

    /// <summary>Le transport HTTP du C#, derrière lequel un test met un faux.</summary>
    public interface ITransportHttp
    {
        /// <summary>Envoie un <c>GET</c>, puis classe son échange.</summary>
        /// <param name="url">L'URL complète.</param>
        /// <param name="entetes">Les en-têtes de la requête, par nom.</param>
        /// <returns>L'échange classé et son corps ; une panne est un échange, jamais une exception.</returns>
        Task<ReponseHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes);
    }

    /// <summary>
    /// Le transport par <c>UnityWebRequest</c> : une tentative, sans reprise, classée par
    /// <see cref="ClassificationDesEchanges"/> — la réponse, ou la panne et l'état du réseau au moment
    /// de l'échec (<c>Application.internetReachability</c>). À appeler depuis le fil d'Unity.
    /// </summary>
    /// <remarks>
    /// Les redirections ne sont pas suivies, comme par le client HTTP de <c>:capture</c> : une route
    /// redirigée pourrait emporter ailleurs l'en-tête <c>Authorization</c>. <c>UnityWebRequest</c>
    /// arrête alors la requête sur une erreur (doc Unity 6000.3, <c>redirectLimit</c>). L'espacement
    /// des reprises viendra avec le transport du jeu.
    /// </remarks>
    public sealed class TransportUnity : ITransportHttp
    {
        // Le délai de la requête, en secondes : la valeur de ClientHttp.DELAI_PAR_DEFAUT_MS, que
        // :capture pose, lui, sur la connexion puis sur la lecture.
        const int DelaiSecondes = 5;

        // Le texte d'UnityWebRequest.error quand le délai expire (doc Unity 6000.3, « timeout »).
        const string ErreurDeDelai = "Request timeout";

        /// <inheritdoc/>
        public async Task<ReponseHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes)
        {
            using var requete = UnityWebRequest.Get(url);
            requete.timeout = DelaiSecondes;
            requete.redirectLimit = 0;
            foreach (var entete in entetes)
                requete.SetRequestHeader(entete.Key, entete.Value);
            await Fin(requete.SendWebRequest());

            if (requete.result == UnityWebRequest.Result.ConnectionError)
            {
                var reseauPresent = Application.internetReachability != NetworkReachability.NotReachable;
                return new ReponseHttp(ClassificationDesEchanges.ClasserLaPanne(requete.error == ErreurDeDelai, reseauPresent), null);
            }
            var corps = requete.downloadHandler.data;
            var echange = ClassificationDesEchanges.ClasserLaReponse((int)requete.responseCode, requete.GetResponseHeader("Retry-After"), corps);
            return new ReponseHttp(echange, corps);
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
