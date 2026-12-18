using System;
using UnityEngine;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// La configuration du client, fournie à la build (cadrage §14.1) : la racine de l'api et le
    /// client OAuth Web de Google, aucune écrite en dur. <c>Arpendo.Editeur.ConfigurationDeBuild</c>
    /// les lit dans <c>API_BASE_URL</c> et <c>GOOGLE_WEB_CLIENT_ID</c> et les écrit, le temps de la
    /// build, dans la ressource <see cref="Ressource"/>, sous la forme que <c>JsonUtility</c> donne à
    /// cette classe.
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

        /// <summary>
        /// La configuration écrite par la build, ou <c>null</c> : dans l'éditeur, ou dans une build qui
        /// ne l'a pas écrite. L'application devra alors refuser de démarrer (cadrage §14.1) ; d'ici à
        /// la séquence de démarrage, le banc de connexion dit « configuration absente ».
        /// </summary>
        public static Configuration Lire()
        {
            var ressource = Resources.Load<TextAsset>(Ressource);
            return ressource == null ? null : JsonUtility.FromJson<Configuration>(ressource.text);
        }
    }
}
