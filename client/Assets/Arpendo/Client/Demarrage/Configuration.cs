using System;
using UnityEngine;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// La configuration du client, fournie à la build (cadrage §14.1) : la racine de l'api, le
    /// client OAuth Web de Google et les adresses des pages publiques qu'ouvre l'application (spec UX §4,
    /// §8 ; cadrage §13.12), aucune écrite en dur. <c>Arpendo.Editeur.ConfigurationDeBuild</c> les lit
    /// dans <c>API_BASE_URL</c>, <c>GOOGLE_WEB_CLIENT_ID</c>, <c>URL_CONFIDENTIALITE</c>, <c>URL_CGU</c>
    /// et <c>URL_SUPPRESSION_COMPTE</c> et les écrit, le temps de la build, dans la ressource
    /// <see cref="Ressource"/>, sous la forme que <c>JsonUtility</c> donne à cette classe.
    /// </summary>
    [Serializable]
    public sealed class Configuration
    {
        /// <summary>Le nom de la ressource, que la build écrit sous un dossier <c>Resources/</c>.</summary>
        public const string Ressource = "Configuration";

        /// <summary>La racine de l'api : <c>https://</c>, ou <c>http://</c> dans une build de développement.</summary>
        public string RacineApi;

        /// <summary>L'identifiant du client OAuth Web, que Credential Manager demande (<c>serverClientId</c>).</summary>
        public string ClientWeb;

        /// <summary>L'adresse de la page « Confidentialité », en <c>https://</c> (spec UX §4).</summary>
        public string AdresseDeConfidentialite;

        /// <summary>L'adresse de la page « CGU », en <c>https://</c> (spec UX §4).</summary>
        public string AdresseDesCgu;

        /// <summary>L'adresse de la page qui supprime un compte depuis le web, en <c>https://</c> (spec UX §8).</summary>
        public string AdresseDeSuppression;

        /// <summary>
        /// La configuration écrite par la build, ou <c>null</c> : dans l'éditeur, ou dans une build qui
        /// ne l'a pas écrite, ce que <c>Arpendo.Editeur.ConfigurationDeBuild</c> refuse. Sur Android,
        /// l'application refuse de démarrer sans elle (cadrage §14.1).
        /// </summary>
        public static Configuration Lire()
        {
            var ressource = Resources.Load<TextAsset>(Ressource);
            return ressource == null ? null : JsonUtility.FromJson<Configuration>(ressource.text);
        }
    }
}
