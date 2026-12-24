using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using UnityEngine;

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
        /// <returns>L'issue de l'échange ; le corps d'un succès, <c>null</c> sinon ou s'il ne se lit pas
        /// dans cette forme ; <see cref="EchangeHttp.AvanceDuTelephone"/> de la dernière tentative,
        /// <c>null</c> aussi si aucune n'est partie.</returns>
        public async Task<(IssueAuthentifiee Issue, T Corps, TimeSpan? AvanceDuTelephone)> Obtenir<T>(string chemin) where T : class
        {
            var (issue, recu) = await Echanger(entetes => client.Obtenir(racine + chemin, entetes));
            var corps = issue.Echange?.Issue == IssueDEchange.Succes ? Lire<T>(recu.Corps) : null;
            return (issue, corps, recu?.AvanceDuTelephone);
        }

        /// <summary>Envoie un corps à une route par <c>PUT</c>, sans reprise
        /// (<see cref="ClientHttp.Envoyer"/>).</summary>
        /// <param name="chemin">Le chemin de la route, <c>/</c> initial compris.</param>
        /// <param name="corps">Le corps, que <see cref="JsonUtility"/> écrit en JSON : une classe
        /// <c>[Serializable]</c> dont les champs portent les noms du JSON.</param>
        /// <returns>L'issue de l'échange.</returns>
        public async Task<IssueAuthentifiee> Envoyer(string chemin, object corps)
        {
            var octets = Encoding.UTF8.GetBytes(JsonUtility.ToJson(corps));
            return (await Echanger(entetes => client.Envoyer(racine + chemin, octets, entetes))).Issue;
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

        // La classification a lu le corps d'un succès en objet JSON ; null s'il n'a pas la forme de T.
        static T Lire<T>(byte[] corps) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(corps));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
