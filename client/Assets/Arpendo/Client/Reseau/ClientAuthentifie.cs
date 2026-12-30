using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using UnityEngine;
using UnityEngine.Networking;

namespace Arpendo.Client.Reseau
{
    /// <summary>
    /// Les routes à jeton d'accès de l'api : une requête par <see cref="EchangeAuthentifie"/> et le
    /// client HTTP du processus, et le corps JSON de son succès. Chaque requête porte
    /// <c>Authorization: Bearer</c>, et <c>X-Client-Build</c> que pose <see cref="ClientHttp"/>, comme
    /// celles de <c>:capture</c> (<c>api/README.md</c>, « Contrôle de version du client »).
    /// </summary>
    sealed class ClientAuthentifie
    {
        readonly IRelaisDeSession relais;
        readonly ClientHttp client;
        readonly string racine;

        /// <summary>Un client des routes à jeton d'accès.</summary>
        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="client">Le client HTTP du processus.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        public ClientAuthentifie(IRelaisDeSession relais, ClientHttp client, string racineApi)
        {
            this.relais = relais;
            this.client = client;
            racine = racineApi.TrimEnd('/');
        }

        /// <summary>Demande une route par <c>GET</c>.</summary>
        /// <typeparam name="T">La forme du corps, que lit <see cref="JsonUtility"/> : une classe
        /// <c>[Serializable]</c> dont les champs portent les noms du JSON.</typeparam>
        /// <param name="chemin">Le chemin de la route, <c>/</c> initial compris.</param>
        /// <param name="avecReprises">Faux pour une seule tentative (<see cref="ClientHttp.Obtenir"/>).</param>
        /// <returns>L'issue de l'échange ; le corps d'un succès, <c>null</c> sinon, pour un 204, ou s'il ne
        /// se lit pas dans cette forme ; <see cref="EchangeHttp.AvanceDuTelephone"/> de la dernière tentative,
        /// <c>null</c> aussi si aucune n'est partie.</returns>
        public async Task<(IssueAuthentifiee Issue, T Corps, TimeSpan? AvanceDuTelephone)> Obtenir<T>(string chemin, bool avecReprises = true) where T : class
        {
            var (issue, recu) = await Echanger(entetes => client.Obtenir(racine + chemin, entetes, avecReprises));
            return (issue, Lire<T>(issue, recu), recu?.AvanceDuTelephone);
        }

        /// <summary>Envoie un corps à une route par <c>PUT</c>, sans reprise
        /// (<see cref="ClientHttp.Envoyer"/>).</summary>
        /// <param name="chemin">Le chemin de la route, <c>/</c> initial compris.</param>
        /// <param name="corps">Le corps, que <see cref="JsonUtility"/> écrit en JSON : une classe
        /// <c>[Serializable]</c> dont les champs portent les noms du JSON.</param>
        /// <returns>L'issue de l'échange.</returns>
        public async Task<IssueAuthentifiee> Envoyer(string chemin, object corps) =>
            (await Envoyer(UnityWebRequest.kHttpVerbPUT, chemin, corps)).Issue;

        /// <summary>Envoie un corps à une route par <c>POST</c>, sans reprise, et lit celui de sa
        /// réponse.</summary>
        /// <typeparam name="T">La forme du corps reçu, comme pour <see cref="Obtenir{T}"/>.</typeparam>
        /// <param name="chemin">Le chemin de la route, <c>/</c> initial compris.</param>
        /// <param name="corps">Le corps, écrit comme par <see cref="Envoyer(string, object)"/>.</param>
        /// <returns>L'issue de l'échange, et le corps d'un succès, comme <see cref="Obtenir{T}"/>.</returns>
        public async Task<(IssueAuthentifiee Issue, T Corps)> Poster<T>(string chemin, object corps) where T : class
        {
            var (issue, recu) = await Envoyer(UnityWebRequest.kHttpVerbPOST, chemin, corps);
            return (issue, Lire<T>(issue, recu));
        }

        /// <summary>Une date ISO 8601 d'un corps, que <see cref="JsonUtility"/> ne lit qu'en texte.</summary>
        /// <param name="valeur">Le texte de la date, ou <c>null</c>.</param>
        /// <returns>La date, ou <c>null</c> si elle ne se lit pas.</returns>
        public static DateTimeOffset? LireLaDate(string valeur) =>
            // Le serveur donne le décalage ; sans lui, la date serait en temps universel, et non à l'heure
            // locale du téléphone.
            DateTimeOffset.TryParse(valeur, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : (DateTimeOffset?)null;

        /// <summary>Un corps JSON de l'api.</summary>
        /// <typeparam name="T">Sa forme, comme pour <see cref="Obtenir{T}"/>.</typeparam>
        /// <param name="json">Le texte du corps.</param>
        /// <returns>Le corps, ou <c>null</c> s'il ne se lit pas dans cette forme.</returns>
        public static T LireLeCorps<T>(string json) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        Task<(IssueAuthentifiee Issue, EchangeHttp Recu)> Envoyer(string methode, string chemin, object corps)
        {
            var octets = Encoding.UTF8.GetBytes(JsonUtility.ToJson(corps));
            return Echanger(entetes => client.Envoyer(methode, racine + chemin, octets, entetes));
        }

        // Mène une requête avec le jeton d'accès, et la rejoue une fois sur un 401 : l'issue, et l'échange
        // de la dernière tentative, null si aucune n'est partie.
        async Task<(IssueAuthentifiee Issue, EchangeHttp Recu)> Echanger(Func<Dictionary<string, string>, Task<EchangeHttp>> requete)
        {
            EchangeHttp recu = null;
            var issue = await EchangeAuthentifie.Echanger(relais, async jeton =>
            {
                recu = await requete(new Dictionary<string, string> { ["Authorization"] = "Bearer " + jeton });
                return recu.Echange;
            });
            return (issue, recu);
        }

        // Le corps d'un succès, que la classification a lu en objet JSON ; null sans succès, pour un 204,
        // ou s'il n'a pas la forme de T.
        static T Lire<T>(IssueAuthentifiee issue, EchangeHttp recu) where T : class =>
            issue.Echange?.Issue == IssueDEchange.Succes && recu.Corps != null ? LireLeCorps<T>(Encoding.UTF8.GetString(recu.Corps)) : null;
    }
}
