using System;
using System.Collections;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Platform.Cache;
using Mapbox.BaseModule.Utilities;
using UnityEngine;
using UnityEngine.Networking;

namespace Arpendo.Carte
{
    /// <summary>
    /// La source de tuiles du SDK, sur un jeton qui change : le SDK retient celui de sa création, et
    /// n'a pas d'API pour en changer. Chaque tentative, reprise comprise, porte le jeton courant ; sans
    /// jeton valide, elle attend, chaque requête dans sa coroutine, et y garde sa place parmi celles que
    /// le SDK mène de front.
    /// </summary>
    /// <remarks>
    /// Le jeton n'est que dans l'adresse de la requête d'Unity : l'adresse que garde la requête du SDK,
    /// <c>RawUri</c>, celle qu'il journalise quand toutes les tentatives échouent, ne le porte pas. La
    /// source du SDK, elle, n'en reçoit aucun.
    /// </remarks>
    public class SourceDeTuiles : ResilientWebRequestFileSource, IFileSource
    {
        readonly Func<string> _jetonCourant;
        readonly Func<string> _sku;
        bool _detruite;

        /// <summary>Une source, sans requête.</summary>
        /// <param name="jetonCourant">Rend le jeton courant, ou <c>null</c> quand aucun n'est valide.</param>
        /// <param name="sku">Rend le jeton d'usage du SDK, qui accompagne le jeton Mapbox.</param>
        public SourceDeTuiles(Func<string> jetonCourant, Func<string> sku) : base(null, sku)
        {
            _jetonCourant = jetonCourant;
            _sku = sku;
        }

        /// <inheritdoc />
        public override IWebRequest MapboxImageRequest(string uri, Action<WebRequestResponse> callback, string etag = "", int timeout = 10, bool isNonreadable = true) =>
            Lancer(new RequeteDImage(uri, isNonreadable, timeout, etag, AvecLeJeton), callback);

        /// <inheritdoc />
        public override IWebRequest MapboxDataRequest(string uri, Action<WebRequestResponse> callback, string etag = "", int timeout = 10) =>
            Lancer(new RequeteDeDonnees(uri, timeout, etag, AvecLeJeton), callback);

        /// <summary>
        /// Une requête en une seule tentative, celle de la description d'un jeu de tuiles. Elle remplace
        /// celle du SDK, qui n'est pas virtuelle, pour qui passe par <see cref="IFileSource"/>.
        /// </summary>
        /// <param name="uri">L'adresse, sans jeton.</param>
        /// <param name="callback">Reçoit la réponse.</param>
        /// <param name="timeout">Le délai, en secondes, compté du départ.</param>
        /// <returns>De quoi l'annuler.</returns>
        public new IAsyncRequest Request(string uri, Action<Response> callback, int timeout = 10)
        {
            var requete = new RequeteEnAttente();
            Runnable.Run(Partir());
            return requete;

            IEnumerator Partir()
            {
                while (DoitAttendre(requete.Annulee))
                    yield return null;
                if (!requete.Annulee && !_detruite)
                    requete.Partie = base.Request(AvecLeJeton(uri), callback, timeout);
            }
        }

        /// <summary>
        /// Abandonne les requêtes, celles qui attendent un jeton comprises. Remplace celle du SDK, qui
        /// n'est pas virtuelle, pour qui passe par <see cref="IFileSource"/>.
        /// </summary>
        public new void OnDestroy()
        {
            _detruite = true;
            base.OnDestroy();
        }

        string AvecLeJeton(string uri) => MapboxApiUrls.AppendCredentials(uri, _jetonCourant(), _sku);

        bool DoitAttendre(bool annulee) => !annulee && !_detruite && _jetonCourant() == null;

        IWebRequest Lancer(ResilientWebRequest requete, Action<WebRequestResponse> callback)
        {
            Runnable.Run(Tenter(requete, callback));
            return requete;
        }

        // Les tentatives sont celles du SDK, avec leurs pauses ; l'attente du jeton s'intercale avant
        // chacune.
        IEnumerator Tenter(ResilientWebRequest requete, Action<WebRequestResponse> callback)
        {
            var tentatives = FetchWebData(requete, callback);
            while (true)
            {
                if (UneTentativeSuit(tentatives.Current, requete))
                {
                    while (DoitAttendre(requete.IsAborted))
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
            }
        }

        // Toujours, sauf quand le SDK vient d'envoyer la requête et va lire sa réponse. Une image
        // illisible, il la redemande sans pause ; un 304, sans image, est une réponse.
        static bool UneTentativeSuit(object derniereAttente, ResilientWebRequest requete) =>
            !(derniereAttente is UnityWebRequestAsyncOperation)
            || (requete.Core?.result == UnityWebRequest.Result.DataProcessingError && requete.responseCode != 304);

        sealed class RequeteDeDonnees : ResilientWebRequest
        {
            readonly Func<string, string> _avecLeJeton;

            public RequeteDeDonnees(string uri, int timeout, string etag, Func<string, string> avecLeJeton) : base(uri, timeout, etag)
            {
                _avecLeJeton = avecLeJeton;
            }

            public override ResilientWebRequest Ready()
            {
                base.Ready();
                _request.url = _avecLeJeton(RawUri);
                return this;
            }
        }

        sealed class RequeteDImage : ResilientTextureRequest
        {
            readonly Func<string, string> _avecLeJeton;

            public RequeteDImage(string uri, bool isNonreadable, int timeout, string etag, Func<string, string> avecLeJeton)
                : base(uri, isNonreadable, timeout, etag)
            {
                _avecLeJeton = avecLeJeton;
            }

            public override ResilientWebRequest Ready()
            {
                base.Ready();
                _request.url = _avecLeJeton(RawUri);
                return this;
            }
        }

        sealed class RequeteEnAttente : IAsyncRequest
        {
            /// <summary>La requête du SDK, une fois partie.</summary>
            public IAsyncRequest Partie;

            public bool Annulee { get; private set; }

            public bool IsCompleted => Partie?.IsCompleted ?? Annulee;

            public HttpRequestType RequestType => HttpRequestType.Get;

            public void Cancel()
            {
                Annulee = true;
                Partie?.Cancel();
            }
        }
    }
}
