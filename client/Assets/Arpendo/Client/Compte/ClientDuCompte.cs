using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>La réponse de <c>GET /v1/compte</c> : le compte, et l'issue de l'échange.</summary>
    public sealed class ReponseDuCompte
    {
        internal ReponseDuCompte(IssueAuthentifiee issue, string id = null, string pseudo = null)
        {
            Issue = issue;
            Id = id;
            Pseudo = pseudo;
        }

        /// <summary>L'issue de l'échange authentifié.</summary>
        public IssueAuthentifiee Issue { get; }

        /// <summary>L'identifiant du compte, sur un succès dont le corps le porte ; <c>null</c> sinon.</summary>
        public string Id { get; }

        /// <summary>Le pseudo du compte, <c>null</c> tant que le joueur n'en a pas choisi, ou sans compte lu.</summary>
        public string Pseudo { get; }
    }

    /// <summary>
    /// Le compte du joueur vu du serveur : <c>GET /v1/compte</c>, la première requête REST du C#
    /// (<c>api/README.md</c>, « Authentification »), par <see cref="EchangeAuthentifie"/>. Chaque
    /// requête porte <c>Authorization: Bearer</c> et <c>X-Client-Build</c>, comme celles de
    /// <c>:capture</c> (« Contrôle de version du client »).
    /// </summary>
    public sealed class ClientDuCompte
    {
        const string Chemin = "/v1/compte";

        readonly IRelaisDeSession relais;
        readonly ITransportHttp transport;
        readonly string url;
        readonly string numeroDeBuild;

        /// <summary>Un client du compte.</summary>
        /// <param name="relais">Le relais de la session, qui donne le jeton d'accès.</param>
        /// <param name="transport">Le transport HTTP.</param>
        /// <param name="racineApi">La racine de l'api ; un <c>/</c> final est retiré.</param>
        /// <param name="numeroDeBuild">Le <c>versionCode</c> de l'application
        /// (<see cref="RelaisAndroid.NumeroDeBuild"/>).</param>
        public ClientDuCompte(IRelaisDeSession relais, ITransportHttp transport, string racineApi, long numeroDeBuild)
        {
            this.relais = relais;
            this.transport = transport;
            url = racineApi.TrimEnd('/') + Chemin;
            this.numeroDeBuild = numeroDeBuild.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Le compte du joueur.</summary>
        /// <returns>L'identifiant et le pseudo sur un succès, et l'issue dans tous les cas.</returns>
        public async Task<ReponseDuCompte> MonCompte()
        {
            byte[] corps = null;
            var issue = await EchangeAuthentifie.Echanger(relais, async jeton =>
            {
                var reponse = await transport.Obtenir(url, new Dictionary<string, string>
                {
                    ["Authorization"] = "Bearer " + jeton,
                    ["X-Client-Build"] = numeroDeBuild,
                });
                corps = reponse.Corps;
                return reponse.Echange;
            });
            if (issue.Echange?.Issue != IssueDEchange.Succes)
                return new ReponseDuCompte(issue);
            var compte = Lire(corps);
            return compte?.id is { Length: > 0 }
                ? new ReponseDuCompte(issue, compte.id, string.IsNullOrEmpty(compte.pseudo) ? null : compte.pseudo)
                : new ReponseDuCompte(issue);
        }

        // Le corps d'un succès, que la classification a lu en objet JSON ; null s'il ne se lit pas
        // dans cette forme. Un pseudo vide vaut aucun pseudo : un pseudo a 3 à 16 caractères.
        static Corps Lire(byte[] corps)
        {
            try
            {
                return JsonUtility.FromJson<Corps>(Encoding.UTF8.GetString(corps));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        [Serializable]
        sealed class Corps
        {
            public string id;
            public string pseudo;
        }
    }
}
