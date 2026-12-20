using System;
using UnityEngine.Networking;

namespace Arpendo.Client.Flux
{
    /// <summary>
    /// Le candidat (a) du transport (ADR client-05, prototype 1) : un GET par
    /// <see cref="UnityWebRequest"/>, dont un <see cref="DownloadHandlerScript"/> relaie le corps à
    /// mesure qu'il arrive.
    /// </summary>
    /// <remarks>
    /// Doc Unity 6000.3 : les rappels d'un <c>DownloadHandlerScript</c> s'exécutent sur le thread
    /// principal, et le constructeur à tampon préalloué réutilise ce tampon d'un appel à l'autre ;
    /// <c>timeout</c> à 0 n'en pose aucun (seuil « <c>timeout</c> » de l'ADR) ;
    /// <c>SetRequestHeader</c> n'est plus permis après <c>SendWebRequest</c>.
    ///
    /// <see cref="Fermer"/> n'appelle qu'<c>Abort</c> et la requête est libérée à sa complétion :
    /// un abonné du flux peut fermer depuis un rappel de la requête elle-même, et l'y libérer n'est
    /// pas vérifié sûr. Qu'une requête abandonnée se complète, et qu'<c>Abort</c> soit permis dans
    /// son propre rappel : non vérifié, la doc Unity 6000.3 n'ayant pas été relue pour ce
    /// changement.
    /// </remarks>
    public sealed class ConnexionUnityWebRequest : IConnexionSse
    {
        // ponytail: 16 Kio par appel, un morceau plus long arrive en plusieurs appels ; à mesurer si
        // le coût par événement l'exige.
        const int TailleDuTampon = 16 * 1024;

        const long Ok = 200;

        readonly HttpForcedVersion version;
        readonly byte[] tampon = new byte[TailleDuTampon];
        UnityWebRequest requete;

        /// <summary>Un transport, sans connexion ouverte.</summary>
        /// <param name="version">La version d'HTTP imposée, <c>HTTP1_1</c> pour la seconde passe du
        /// candidat ; par défaut, celle que négocie Unity.</param>
        public ConnexionUnityWebRequest(HttpForcedVersion version = HttpForcedVersion.NotForced)
        {
            this.version = version;
        }

        /// <inheritdoc/>
        public void Ouvrir(string url, string jeton, string dernierId, Action<byte[], int> recu, Action<long> fermee)
        {
            var ouverte = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET)
            {
                timeout = 0,
                httpForcedVersion = version,
            };
            ouverte.downloadHandler = new Reception(tampon, (octets, longueur) =>
            {
                // Le corps d'une réponse 200 seulement, celui d'une erreur n'étant pas du flux, et
                // rien après Fermer().
                if (ouverte == requete && ouverte.responseCode == Ok)
                    recu(octets, longueur);
            });
            ouverte.SetRequestHeader("Authorization", "Bearer " + jeton);
            ouverte.SetRequestHeader("Accept", "text/event-stream");
            if (!string.IsNullOrEmpty(dernierId))
                ouverte.SetRequestHeader("Last-Event-ID", dernierId);
            requete = ouverte;
            ouverte.SendWebRequest().completed += _ => Terminer(ouverte, fermee);
        }

        /// <inheritdoc/>
        public void Fermer()
        {
            // Oubliée avant l'abandon : si Unity complète la requête dans Abort(), Terminer ne la
            // reconnaît plus comme la courante, et fermee ne part pas après Fermer().
            var abandonnee = requete;
            requete = null;
            abandonnee?.Abort();
        }

        void Terminer(UnityWebRequest terminee, Action<long> fermee)
        {
            var code = terminee.result == UnityWebRequest.Result.ConnectionError ? 0 : terminee.responseCode;
            terminee.Dispose();
            if (terminee != requete)
                return; // fermée par Fermer()
            requete = null;
            fermee(code);
        }

        // Relaie chaque morceau du corps reçu.
        sealed class Reception : DownloadHandlerScript
        {
            readonly Action<byte[], int> recu;

            public Reception(byte[] tampon, Action<byte[], int> recu)
                : base(tampon)
            {
                this.recu = recu;
            }

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                recu(data, dataLength);
                return true;
            }
        }
    }
}
