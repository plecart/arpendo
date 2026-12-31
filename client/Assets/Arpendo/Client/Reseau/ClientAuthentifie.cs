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
    /// celles de <c>:capture</c> (<c>api/README.md</c>, « Contrôle de version du client »). Une instance par processus,
    /// que chaque client d'un domaine reçoit : <see cref="EchangeFini"/> les voit tous.
    /// </summary>
    public sealed class ClientAuthentifie
    {
        readonly IRelaisDeSession relais;
        readonly ClientHttp client;
        readonly string racine;

        // Change à chaque oubli : un échange parti dans une autre période ne se signale plus.
        int periode;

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

        /// <summary>L'issue de chaque échange, quel que soit l'appel, juste avant que son appelant la reçoive : une session
        /// perdue s'y constate, sans que celui-ci y pense. Seule exception, <see cref="OublierLesEchangesEnRoute"/>.</summary>
        public event Action<IssueAuthentifiee> EchangeFini;

        /// <summary>Ne signale pas les échanges en route : l'issue de l'un d'eux, parti avec une session d'avant, ne dit rien
        /// de celle qui vit. Son appelant la reçoit toujours.</summary>
        public void OublierLesEchangesEnRoute() => periode++;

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
        /// <returns>Ce que rend <see cref="Obtenir{T}"/>.</returns>
        public async Task<(IssueAuthentifiee Issue, T Corps, TimeSpan? AvanceDuTelephone)> Poster<T>(string chemin, object corps) where T : class
        {
            var (issue, recu) = await Envoyer(UnityWebRequest.kHttpVerbPOST, chemin, corps);
            return (issue, Lire<T>(issue, recu), recu?.AvanceDuTelephone);
        }

        /// <summary>Une date ISO 8601 d'un corps, que <see cref="JsonUtility"/> ne lit qu'en texte, ramenée à l'heure
        /// du téléphone, plus tôt du temps de l'échange : une horloge fausse ne la déplace pas.</summary>
        /// <param name="valeur">Le texte de la date, ou <c>null</c>.</param>
        /// <param name="avanceDuTelephone">Celle de l'échange ; <c>null</c>, sans heure du serveur dans la réponse : la
        /// date est prise telle quelle.</param>
        /// <returns>La date, ou <c>null</c> si elle ne se lit pas.</returns>
        public static DateTimeOffset? LireLaDate(string valeur, TimeSpan? avanceDuTelephone) =>
            // Le serveur donne le décalage ; sans lui, la date serait en temps universel, et non à l'heure
            // locale du téléphone.
            DateTimeOffset.TryParse(valeur, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date + (avanceDuTelephone ?? TimeSpan.Zero) : (DateTimeOffset?)null;

        Task<(IssueAuthentifiee Issue, EchangeHttp Recu)> Envoyer(string methode, string chemin, object corps)
        {
            var octets = Encoding.UTF8.GetBytes(JsonUtility.ToJson(corps));
            return Echanger(entetes => client.Envoyer(methode, racine + chemin, octets, entetes));
        }

        // Mène une requête avec le jeton d'accès, et la rejoue une fois sur un 401 : l'issue, et l'échange
        // de la dernière tentative, null si aucune n'est partie.
        async Task<(IssueAuthentifiee Issue, EchangeHttp Recu)> Echanger(Func<Dictionary<string, string>, Task<EchangeHttp>> requete)
        {
            var depart = periode;
            EchangeHttp recu = null;
            var issue = await EchangeAuthentifie.Echanger(relais, async jeton =>
            {
                recu = await requete(new Dictionary<string, string> { ["Authorization"] = "Bearer " + jeton });
                return recu.Echange;
            });
            if (depart == periode)
                EchangeFini?.Invoke(issue);
            return (issue, recu);
        }

        // Le corps d'un succès, que la classification a lu en objet JSON ; null sans succès, pour un 204,
        // ou s'il n'a pas la forme de T.
        static T Lire<T>(IssueAuthentifiee issue, EchangeHttp recu) where T : class
        {
            if (issue.Echange?.Issue != IssueDEchange.Succes || recu.Corps == null)
                return null;
            try
            {
                return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(recu.Corps));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
