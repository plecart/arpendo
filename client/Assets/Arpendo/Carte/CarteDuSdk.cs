using System;
using System.Collections;
using Arpendo.Client;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using Mapbox.BaseModule.Data.DataFetchers;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Vector2d;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using Mapbox.BaseModule.Unity.ModuleBehaviours;
using Mapbox.Example.Scripts.Map;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// La carte du SDK, réglée par le code avant son démarrage. <c>MapboxMapBehaviour</c> ne laisse
    /// renseigner son matériau de tuile que par l'inspecteur (champ protégé) : cette sous-classe
    /// l'ouvre à <see cref="CarteMapbox"/>. Elle lui donne aussi son premier jeton, puis sa source de
    /// tuiles, et chaque vue de la caméra du jeu. Elle ne demande aucune autorisation.
    /// </summary>
    public sealed class CarteDuSdk : MapboxMapBehaviour
    {
        CameraDeCarte _camera;
        Func<string> _jetonCourant;
        ConfigurationEnMemoire _configuration;
        MapService _service;

        /// <summary>
        /// Règle la carte. À appeler avant son <c>Start</c>, qui l'initialise sur ces réglages.
        /// </summary>
        /// <param name="camera">La caméra du jeu, dont l'inclinaison ne change pas.</param>
        /// <param name="sol">Le matériau des tuiles du fond de carte.</param>
        /// <param name="jetonCourant">Rend le jeton courant ; <c>null</c> pour laisser le SDK lire son
        /// fichier de jeton et garder sa source de tuiles.</param>
        internal void Regler(CameraDeCarte camera, Material sol, Func<string> jetonCourant)
        {
            _camera = camera;
            MapInformation = new MapInformation(
                Centre(camera.Vue).ToString(), (float)camera.Inclinaison, SuiviDeLaVue.Echelle, (float)camera.Vue.Zoom);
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

        /// <summary>
        /// La séquence du SDK 3.2.0, sans sa demande de localisation : elle a son moment dans le jeu (spec UX
        /// §12.3), et la position ne vient pas du SDK.
        /// </summary>
        public override IEnumerator Initialize()
        {
            if (InitializationStatus != InitializationStatus.WaitingForInitialization)
                yield break;

            MapInformation.Initialize();
            yield return UnityContext.Initialize();
            var contexte = new MapboxContext();
            yield return contexte.Initialize();
            _service = GetMapService(contexte, UnityContext);
            MapServiceReady(_service);

            MapboxMap = CreateMapObject();
            MapboxMap.Initialized += SurLInitialisation;
            MapboxMap.TileLoaded += _ => RythmeDuRendu.Reveiller();
            MapboxMap.TileUnloading += _ => RythmeDuRendu.Reveiller();
            yield return MapboxMap.Initialize();
        }

        /// <summary>
        /// Montre la vue, la caméra d'Unity déjà posée sur elle : le SDK en tire ses tuiles. Sans effet avant la
        /// fin de l'initialisation, qui montre la vue du moment.
        /// </summary>
        internal void Montrer(VueDeCarte vue)
        {
            if (InitializationStatus >= InitializationStatus.Initialized)
                MapboxMap.ChangeView(Centre(vue), (float)vue.Zoom, (float)_camera.Inclinaison, (float)vue.Orientation);
        }

        // La destruction passe par ici. Un OnDestroy cacherait celui du SDK, qui est privé.
        void OnDisable() => _configuration?.Retirer();

        // La vue d'abord : au premier lancement, celle de MapInformation n'était pas prise
        // (documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md, « Contournements », point 4).
        void SurLInitialisation()
        {
            Initialized(MapboxMap);
            Montrer(_camera.Vue);
            MapboxMap.LoadMapView();
        }

        /// <summary>Celle du SDK 3.2.0, qui lit un service privé, que seul son <c>Initialize</c> pose.</summary>
        protected override MapboxMap CreateMapObject()
        {
            var visualiseur = CreateMapVisualizer(MapInformation, UnityContext);
            foreach (var module in GetComponents<ModuleConstructorScript>())
                visualiseur.LayerModules.Add(module.ConstructModule(_service, MapInformation, UnityContext));
            return new MapboxMap(MapInformation, UnityContext, _service) { MapVisualizer = visualiseur };
        }

        /// <inheritdoc />
        protected override DataFetchingManager CreateDataFetchingManager(MapboxContext mapboxContext) =>
            _jetonCourant == null
                ? base.CreateDataFetchingManager(mapboxContext)
                : new FileDesTuiles(new SourceDeTuiles(_jetonCourant, mapboxContext.GetSkuToken), mapboxContext.GetSkuToken);

        static LatitudeLongitude Centre(VueDeCarte vue) => new LatitudeLongitude(vue.Centre.Latitude, vue.Centre.Longitude);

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
