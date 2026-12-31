using System;
using System.Collections;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Reseau;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Platform.Cache;
using Mapbox.BaseModule.Utilities;
using UnityEngine.Networking;

namespace Arpendo.Carte
{
    /// <summary>
    /// La source de tuiles du SDK, sur un jeton qui change et que Mapbox peut refuser : le SDK retient celui de sa
    /// création, n'a pas d'API pour en changer, et abandonne une tuile refusée. Chaque tentative, reprise comprise,
    /// demande à partir à <see cref="AccesAuxTuiles"/> ; d'ici là elle attend, chaque requête dans sa coroutine, et y
    /// garde sa place parmi celles que le SDK mène de front. Une requête refusée attend de même, puis repart : le
    /// SDK n'en sait rien.
    /// </summary>
    /// <remarks>
    /// Le jeton n'est que dans l'adresse de la requête d'Unity : l'adresse que garde la requête du SDK,
    /// <c>RawUri</c>, celle qu'il journalise quand toutes les tentatives échouent, ne le porte pas. La
    /// source du SDK, elle, n'en reçoit aucun.
    /// </remarks>
    public class SourceDeTuiles : ResilientWebRequestFileSource, IFileSource
    {
        readonly AccesAuxTuiles _acces;
        readonly Func<string> _sku;
        bool _detruite;

        /// <summary>Une source, sans requête.</summary>
        /// <param name="acces">Dit quand une requête peut partir, et avec quel jeton.</param>
        /// <param name="sku">Rend le jeton d'usage du SDK, qui accompagne le jeton Mapbox.</param>
        public SourceDeTuiles(AccesAuxTuiles acces, Func<string> sku) : base(null, sku)
        {
            _acces = acces;
            _sku = sku;
        }

        /// <inheritdoc />
        public override IWebRequest MapboxImageRequest(string uri, Action<WebRequestResponse> callback, string etag = "", int timeout = 10, bool isNonreadable = true)
        {
            var passage = new Passage(_acces, _sku);
            return Lancer(new RequeteDImage(uri, isNonreadable, timeout, etag, passage), passage, callback);
        }

        /// <inheritdoc />
        public override IWebRequest MapboxDataRequest(string uri, Action<WebRequestResponse> callback, string etag = "", int timeout = 10)
        {
            var passage = new Passage(_acces, _sku);
            return Lancer(new RequeteDeDonnees(uri, timeout, etag, passage), passage, callback);
        }

        /// <summary>
        /// Une requête en une seule tentative, celle de la description d'un jeu de tuiles ; refusée, elle se refait. Elle
        /// remplace celle du SDK, qui n'est pas virtuelle, pour qui passe par <see cref="IFileSource"/>.
        /// </summary>
        /// <param name="uri">L'adresse, sans jeton.</param>
        /// <param name="callback">Reçoit la réponse.</param>
        /// <param name="timeout">Le délai, en secondes, compté du départ.</param>
        /// <returns>De quoi l'annuler.</returns>
        public new IAsyncRequest Request(string uri, Action<Response> callback, int timeout = 10)
        {
            var requete = new RequeteUnique();
            Runnable.Run(Partir());
            return requete;

            IEnumerator Partir()
            {
                using var passage = new Passage(_acces, _sku);
                while (true)
                {
                    while (!requete.IsCompleted && !_detruite && !passage.Ouvrir())
                        yield return null;
                    if (requete.IsCompleted || _detruite)
                        yield break;
                    using var core = UnityWebRequest.Get(passage.Adresse(uri));
                    core.timeout = timeout;
                    requete.EnRoute = core;
                    yield return core.SendWebRequest();
                    requete.EnRoute = null;
                    if (passage.Fermer(core))
                        continue;
                    callback(Response.FromWebResponse(requete, core, null));
                    requete.IsCompleted = true;
                    yield break;
                }
            }
        }

        /// <summary>
        /// Abandonne les requêtes, celles qui attendent de partir comprises. Remplace celle du SDK, qui
        /// n'est pas virtuelle, pour qui passe par <see cref="IFileSource"/>.
        /// </summary>
        public new void OnDestroy()
        {
            _detruite = true;
            base.OnDestroy();
        }

        IWebRequest Lancer(ResilientWebRequest requete, Passage passage, Action<WebRequestResponse> callback)
        {
            Runnable.Run(Tenter(requete, passage, callback));
            return requete;
        }

        // Les tentatives sont celles du SDK, avec leurs pauses ; l'attente du départ s'intercale avant
        // chacune. Une tentative refusée ne va pas jusqu'au SDK : la requête recommence les siennes.
        IEnumerator Tenter(ResilientWebRequest requete, Passage passage, Action<WebRequestResponse> callback)
        {
            using (passage)
            {
                var tentatives = FetchWebData(requete, callback);
                while (true)
                {
                    if (UneTentativeSuit(tentatives.Current, requete))
                    {
                        while (!requete.IsAborted && !_detruite && !passage.Ouvrir())
                            yield return null;
                        if (requete.IsAborted || _detruite)
                        {
                            requete.Dispose();
                            callback(new WebRequestResponse { Result = WebResponseResult.Cancelled });
                            yield break;
                        }
                    }
                    if (!tentatives.MoveNext())
                        yield break;
                    yield return tentatives.Current;
                    if (passage.Fermer(requete.Core))
                    {
                        (tentatives as IDisposable)?.Dispose();
                        tentatives = FetchWebData(requete, callback);
                    }
                }
            }
        }

        // Toujours, sauf quand le SDK vient d'envoyer la requête et va lire sa réponse. Une image
        // illisible, il la redemande sans pause ; un 304, sans image, est une réponse.
        static bool UneTentativeSuit(object derniereAttente, ResilientWebRequest requete) =>
            !(derniereAttente is UnityWebRequestAsyncOperation)
            || (requete.Core?.result == UnityWebRequest.Result.DataProcessingError && requete.responseCode != 304);

        // Le départ de chaque tentative d'une requête. Sa libération rend celui d'une requête qui finit sans le dire,
        // exception comprise : un essai perdu retiendrait toutes les autres.
        sealed class Passage : IDisposable
        {
            readonly AccesAuxTuiles _acces;
            readonly Func<string> _sku;
            AccesAuxTuiles.Depart _depart;

            public Passage(AccesAuxTuiles acces, Func<string> sku)
            {
                _acces = acces;
                _sku = sku;
            }

            /// <summary>Faux si la tentative doit attendre.</summary>
            public bool Ouvrir()
            {
                _depart = _acces.Partir();
                return _depart != null;
            }

            /// <summary>L'adresse de la tentative, avec son jeton.</summary>
            public string Adresse(string uri) => MapboxApiUrls.AppendCredentials(uri, _depart.Jeton, _sku);

            /// <summary>La tentative a fini ; sans effet la deuxième fois.</summary>
            /// <param name="requete">Sa requête ; <c>null</c>, elle est annulée.</param>
            /// <returns>Vrai si Mapbox l'a refusée.</returns>
            public bool Fermer(UnityWebRequest requete)
            {
                // Coupée en route, une réponse a un statut sans être entière.
                if (requete == null || requete.result == UnityWebRequest.Result.ConnectionError)
                    return _depart.Finir(0);
                return _depart.Finir(requete.responseCode, Secondes(requete, "Retry-After") ?? Secondes(requete, "X-Rate-Limit-Interval"));
            }

            public void Dispose() => _depart?.Finir(0);

            // Le second est l'intervalle du débit de Mapbox, 60 s : passé ce temps, un nouveau est ouvert
            // (https://docs.mapbox.com/api/guides/, « Rate limit headers »).
            static int? Secondes(UnityWebRequest requete, string enTete) =>
                ClassificationDesEchanges.Secondes(requete.GetResponseHeader(enTete));
        }

        sealed class RequeteDeDonnees : ResilientWebRequest
        {
            readonly Passage _passage;

            public RequeteDeDonnees(string uri, int timeout, string etag, Passage passage) : base(uri, timeout, etag)
            {
                _passage = passage;
            }

            public override ResilientWebRequest Ready()
            {
                base.Ready();
                _request.url = _passage.Adresse(RawUri);
                return this;
            }
        }

        sealed class RequeteDImage : ResilientTextureRequest
        {
            readonly Passage _passage;

            public RequeteDImage(string uri, bool isNonreadable, int timeout, string etag, Passage passage)
                : base(uri, isNonreadable, timeout, etag)
            {
                _passage = passage;
            }

            public override ResilientWebRequest Ready()
            {
                base.Ready();
                _request.url = _passage.Adresse(RawUri);
                return this;
            }
        }

        sealed class RequeteUnique : IAsyncRequest
        {
            /// <summary>La requête d'Unity, de son départ à sa réponse.</summary>
            public UnityWebRequest EnRoute;

            /// <summary>Rendue ou annulée.</summary>
            public bool IsCompleted { get; set; }

            public HttpRequestType RequestType => HttpRequestType.Get;

            public void Cancel()
            {
                IsCompleted = true;
                EnRoute?.Abort();
            }
        }
    }
}
