using System;
using Mapbox.BaseModule.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpendo.Carte
{
    /// <summary>
    /// Le fichier de configuration du SDK, <c>MapboxConfiguration</c>, rendu en mémoire avec le jeton
    /// courant : le SDK ne sait le lire que par <c>Resources.Load</c>, et aucun jeton n'est dans l'AAB.
    /// Tout autre chargement va au moteur. Sa télémétrie de position est coupée.
    /// </summary>
    sealed class ConfigurationEnMemoire : ResourcesAPI
    {
        readonly Func<string> _jetonCourant;

        ConfigurationEnMemoire(Func<string> jetonCourant)
        {
            _jetonCourant = jetonCourant;
        }

        /// <summary>
        /// Intercepte la prochaine lecture de la configuration, elle seule : la lecture rend les
        /// chargements au moteur.
        /// </summary>
        /// <param name="jetonCourant">Rend le jeton, lu quand le SDK lit la configuration.</param>
        /// <returns>De quoi <see cref="Retirer"/>, si la lecture ne vient jamais.</returns>
        public static ConfigurationEnMemoire Poser(Func<string> jetonCourant)
        {
            var configuration = new ConfigurationEnMemoire(jetonCourant);
            overrideAPI = configuration;
            return configuration;
        }

        /// <summary>Rend les chargements au moteur ; sans effet une fois la configuration lue.</summary>
        public void Retirer()
        {
            if (overrideAPI == this)
                overrideAPI = null;
        }

        /// <inheritdoc />
        protected override Object Load(string path, Type systemTypeInstance)
        {
            if (path != Constants.Path.MAPBOX_RESOURCES_RELATIVE)
                return base.Load(path, systemTypeInstance);
            Retirer();
            var configuration = new MapboxConfiguration { AccessToken = _jetonCourant(), TelemetryEnabled = false };
            var fichier = new TextAsset(JsonUtility.ToJson(configuration));
            // Le SDK en lit le texte aussitôt ; Destroy n'agit qu'en fin d'image.
            Object.Destroy(fichier);
            return fichier;
        }
    }
}
