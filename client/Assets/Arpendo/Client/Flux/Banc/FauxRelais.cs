using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace Arpendo.Client.Flux.Banc
{
    /// <summary>
    /// Le faux relais du banc (issue #157, décision « Le 401 »), en attendant celui de #154 : le
    /// jeton du serveur d'essai, <c>POST /essai/jeton</c> sous la clé d'essai, gardé tant qu'il lui
    /// reste plus de <see cref="MargeS"/> avant son <c>exp</c>.
    /// </summary>
    sealed class FauxRelais : ISourceDeJeton
    {
        const double MargeS = 5;

        readonly string url;
        readonly string cle;
        readonly Action<bool> rendu;
        string jeton;
        long exp;

        /// <param name="url">La route <c>/essai/jeton</c>.</param>
        /// <param name="cle">La clé d'essai, en <c>X-Essai-Cle</c>.</param>
        /// <param name="rendu">Appelé à chaque jeton rendu, avec <c>forcer</c>.</param>
        public FauxRelais(string url, string cle, Action<bool> rendu)
        {
            this.url = url;
            this.cle = cle;
            this.rendu = rendu;
        }

        public Task<string> JetonAcces(bool forcer)
        {
            if (!forcer && jeton != null && exp - DateTimeOffset.UtcNow.ToUnixTimeSeconds() > MargeS)
            {
                rendu(false);
                return Task.FromResult(jeton);
            }

            var reponse = new TaskCompletionSource<string>();
            var requete = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                downloadHandler = new DownloadHandlerBuffer(),
            };
            requete.SetRequestHeader("X-Essai-Cle", cle);
            requete.SendWebRequest().completed += _ =>
            {
                if (requete.result == UnityWebRequest.Result.Success)
                {
                    var corps = requete.downloadHandler.text;
                    jeton = BancDuFlux.Champ(corps, "jeton");
                    exp = long.Parse(BancDuFlux.Champ(corps, "exp"), CultureInfo.InvariantCulture);
                    rendu(forcer);
                    reponse.SetResult(jeton);
                }
                else
                {
                    reponse.SetException(new InvalidOperationException(
                        $"POST {url} : {requete.responseCode} {requete.error}"));
                }

                requete.Dispose();
            };
            return reponse.Task;
        }
    }
}
