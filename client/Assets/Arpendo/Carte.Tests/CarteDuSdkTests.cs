using System;
using System.Collections;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using Mapbox.BaseModule.Data.DataFetchers;
using Mapbox.BaseModule.Data.Interfaces;
using Mapbox.BaseModule.Data.Tiles;
using Mapbox.BaseModule.Map;
using Mapbox.BaseModule.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using TerrainData = Mapbox.BaseModule.Data.DataFetchers.TerrainData;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// La vue donnée au SDK, sur une carte du SDK sans tuiles ni jeton : elle n'est jamais initialisée, son
    /// état est posé à la main.
    /// </summary>
    public class CarteDuSdkTests
    {
        static readonly PointDeCarte Republique = new PointDeCarte(48.86745, 2.36350);
        static readonly PointDeCarte Bastille = new PointDeCarte(48.85319, 2.36920);

        readonly List<(string Vue, float DistanceDeLaCamera)> _couvertures = new List<(string, float)>();
        CameraDeCarte _camera;
        Camera _oeil;
        CarteDuSdk _carte;

        [SetUp]
        public void OuvrirLaCarte()
        {
            _couvertures.Clear();
            _camera = new CameraDeCarte(Republique, 16, 60, () => 0);
            _oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();
            new CarteMapbox().Afficher(_camera, jetonCourant: null);
            _carte = Object.FindFirstObjectByType<CarteDuSdk>();
            _carte.InitializeOnStart = false;
            // Ce que la destruction de la carte attend.
            _carte.UnityContext.Initialize().MoveNext();
            _carte.MapboxMap = new MapboxMap(_carte.MapInformation, _carte.UnityContext, new ServiceSansTuiles(Relever))
            {
                MapVisualizer = new VisualiseurVide(),
            };
        }

        [TearDown]
        public void Detruire()
        {
            Object.DestroyImmediate(_carte.gameObject);
            Object.DestroyImmediate(_oeil.gameObject);
        }

        void Relever(IMapInformation vue) => _couvertures.Add((
            FormattableString.Invariant($"{vue.LatitudeLongitude.Latitude:F5} {vue.LatitudeLongitude.Longitude:F5}, zoom {vue.Zoom:F2}, {vue.Pitch:F0}°, cap {vue.Bearing:F0}°"),
            _oeil.transform.position.magnitude));

        [UnityTest]
        public IEnumerator Initialisee_la_carte_recoit_une_fois_par_image_la_vue_que_montre_deja_la_camera()
        {
            _carte.MapboxMap.Status = InitializationStatus.Initialized;

            _camera.PointSuivi = Bastille;
            // Un zoom de plus, puis un demi-tour : le premier quart passe le seuil, le second tourne la carte.
            _camera.Poser(0, 0, 0);
            _camera.Poser(1, 100, 0);
            _camera.Bouger(1, 200, 0);
            _camera.Bouger(1, 0, 200);
            _camera.Bouger(1, -200, 0);
            yield return null;
            yield return null;

            Assert.That(_camera.Vue.Orientation, Is.EqualTo(-90).Within(1e-6));
            // Deux largeurs de tuile au zoom 17, à 1 000 m l'unité.
            Assert.That(_couvertures, Has.Count.EqualTo(1));
            Assert.That(_couvertures[0].Vue, Is.EqualTo("48.85319 2.36920, zoom 17.00, 60°, cap -90°"));
            Assert.That(_couvertures[0].DistanceDeLaCamera, Is.EqualTo(0.6115f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator Avant_la_fin_de_l_initialisation_la_camera_seule_suit_la_vue()
        {
            _carte.MapboxMap.Status = InitializationStatus.Initializing;
            var avant = _oeil.transform.position.magnitude;

            _camera.Poser(0, 0, 0);
            _camera.Poser(1, 100, 0);
            _camera.Bouger(1, 200, 0);
            yield return null;
            yield return null;

            Assert.That(_oeil.transform.position.magnitude, Is.EqualTo(avant / 2f).Within(1e-3f));
            Assert.That(_couvertures, Is.Empty);
        }

        sealed class ServiceSansTuiles : MapService
        {
            readonly Action<IMapInformation> _couvrir;

            public ServiceSansTuiles(Action<IMapInformation> couvrir) => _couvrir = couvrir;

            public override bool TileCover(IMapInformation mapInformation, TileCover tileCover)
            {
                _couvrir(mapInformation);
                return true;
            }

            public override Source<RasterData> GetNewRasterSource(string name, string tilesetName, bool isRetina) => throw new NotSupportedException();

            public override Source<TerrainData> GetTerrainRasterSource(ImageSourceSettings settings) => throw new NotSupportedException();

            public override Source<RasterData> GetStaticRasterSource(ImageSourceSettings settings) => throw new NotSupportedException();

            public override Source<VectorData> GetVectorSource(VectorSourceSettings vectorSourceSettings) => throw new NotSupportedException();

            public override Source<BuildingData> GetBuildingSource(VectorSourceSettings settings) => throw new NotSupportedException();
        }

        sealed class VisualiseurVide : IMapVisualizer
        {
            public event Action<UnityMapTile> TileLoaded { add { } remove { } }

            public event Action<UnityMapTile> TileUnloading { add { } remove { } }

            public Dictionary<UnwrappedTileId, UnityMapTile> ActiveTiles { get; } = new Dictionary<UnwrappedTileId, UnityMapTile>();

            public void Load(TileCover tileCover)
            {
            }

            public void LoadSnapshot(TileCover tileCover)
            {
            }

            public IEnumerator Initialize() => null;

            public IEnumerator LoadTileCoverToMemory(TileCover tileCover) => null;

            public void OnDestroy()
            {
            }

            public bool TryGetLayerModule<T>(out T layerModule) where T : ILayerModule
            {
                layerModule = default;
                return false;
            }
        }
    }
}
