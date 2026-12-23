using System;
using Mapbox.BaseModule.Data.DataFetchers;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using Mapbox.Example.Scripts.Map;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La carte du SDK, réglée par le code avant son démarrage. <c>MapboxMapBehaviour</c> ne laisse
    /// renseigner son matériau de tuile que par l'inspecteur (champ protégé) : cette sous-classe
    /// l'ouvre à <see cref="CarteMapbox"/>. Elle lui donne aussi son premier jeton, puis sa source de
    /// tuiles.
    /// </summary>
    public sealed class CarteDuSdk : MapboxMapBehaviour
    {
        Func<string> _jetonCourant;
        ConfigurationEnMemoire _configuration;

        /// <summary>
        /// Règle la carte. À appeler avant son <c>Start</c>, qui l'initialise sur ces réglages.
        /// </summary>
        /// <param name="vue">Le centre, le zoom, l'inclinaison et l'échelle de départ.</param>
        /// <param name="sol">Le matériau des tuiles du fond de carte.</param>
        /// <param name="jetonCourant">Rend le jeton courant ; <c>null</c> pour laisser le SDK lire son
        /// fichier de jeton et garder sa source de tuiles.</param>
        internal void Regler(MapInformation vue, Material sol, Func<string> jetonCourant)
        {
            MapInformation = vue;
            UnityContext = new UnityContext { MapRoot = transform };
            _defaultTileMaterial = sol;
            _jetonCourant = jetonCourant;
        }

        /// <inheritdoc />
        public override void Start()
        {
            if (_jetonCourant != null)
                _configuration = ConfigurationEnMemoire.Poser(_jetonCourant);
            base.Start();
        }

        // La destruction passe par ici. Un OnDestroy cacherait celui du SDK, qui est privé.
        void OnDisable() => _configuration?.Retirer();

        /// <inheritdoc />
        protected override DataFetchingManager CreateDataFetchingManager(MapboxContext mapboxContext) =>
            _jetonCourant == null
                ? base.CreateDataFetchingManager(mapboxContext)
                : new FileDesTuiles(new SourceDeTuiles(_jetonCourant, mapboxContext.GetSkuToken), mapboxContext.GetSkuToken);

        // La file de requêtes du SDK, sur une autre source que celle qu'elle crée.
        sealed class FileDesTuiles : DataFetchingManager
        {
            public FileDesTuiles(IFileSource source, Func<string> sku) : base(null, sku)
            {
                _fileSource = source;
            }
        }
    }
}
