#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;
using Mapbox.BaseModule.Data.Interfaces;
using Mapbox.VectorModule.ComponentSystem.AreaComponent;
using Mapbox.VectorModule.ComponentSystem.BuildingComponentVisualizer;
using Mapbox.VectorModule.ComponentSystem.RoadComponentVisualizer;
using Mapbox.VectorModule.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Arpendo.Carte
{
    /// <summary>
    /// Produit les réglages de la carte, <c>Assets/Carte/Resources/ReglagesCarte.asset</c>, avec ses
    /// matériaux et ses couches en sous-assets : rien n'est copié du SDK (issue #156, décision 6). Les
    /// réglages se changent ici, puis se rejouent. Script d'éditeur logé dans <c>Arpendo.Carte</c>,
    /// sous <c>UNITY_EDITOR</c>, pour ne compiler qu'avec le SDK.
    /// </summary>
    public static class ProductionDeLaCarte
    {
        const string Chemin = "Assets/Carte/Resources/" + nameof(ReglagesCarte) + ".asset";

        // Le logo que son prefab d'attribution montre.
        const string CheminDuLogo = "Packages/com.mapbox.sdk/Runtime/Mapbox/BaseModule/Attribution/mapbox-attribution.png";

        // En mètres (spec UX §3.2).
        const float PlafondDuBati = 15f;

        // Circonférence équatoriale de WGS 84, en mètres : la largeur de la tuile web de zoom 0. La
        // courbe CameraDistanceCurve du SDK 3.2.0 suit sa division par 2^zoom, tronquée, de zoom 0
        // à 17, et s'étend jusqu'à 22 ; celle-ci la suit sur toute l'étendue.
        const double Circonference = 40075016.686;
        const int ZoomMaximal = 22;

        /// <summary>
        /// Remplace le contenu de <c>ReglagesCarte.asset</c>, créé s'il manque, en gardant son GUID.
        /// Point d'entrée du mode batch : <c>-executeMethod Arpendo.Carte.ProductionDeLaCarte.Produire</c>.
        /// </summary>
        public static void Produire()
        {
            var reglages = ReglagesVides();
            T Ajouter<T>(string nom, T objet) where T : Object
            {
                objet.name = nom;
                AssetDatabase.AddObjectToAsset(objet, reglages);
                return objet;
            }

            // Sans couleur : les shaders la lisent en couleurs globales, que pose FondDeCarte.
            reglages.Sol = Ajouter("Sol", Fond(SurfaceDuFond.Sol));
            var routes = Ajouter("Routes", Fond(SurfaceDuFond.Route));
            var eau = Ajouter("Eau", Fond(SurfaceDuFond.Eau));
            var bati = Ajouter("Bâti", Materiau("Arpendo/Bati"));

            // Sans couche, un parc a la couleur du sol (spec UX §3.2). Les décalages verticaux, ceux de
            // l'échantillon MapboxComponents du SDK 3.2.0, posent les routes au-dessus de l'eau.
            reglages.Couches = new List<LayerVisualizerConstructor>
            {
                Ajouter("Couche des routes", Routes(Ajouter("Style des routes", StyleDesRoutes(routes)))),
                Ajouter("Couche de l'eau", Eau(eau)),
                Ajouter("Couche du bâti", Bati(bati)),
            };
            reglages.Logo = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminDuLogo);
            reglages.DistanceDeLaCamera = Ajouter("Distance de la caméra", DistanceDeLaCamera());
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
        }

        static ReglagesCarte ReglagesVides()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesCarte>(Chemin);
            if (reglages == null)
            {
                CoreUtils.EnsureFolderTreeInAssetFilePath(Chemin);
                reglages = ScriptableObject.CreateInstance<ReglagesCarte>();
                AssetDatabase.CreateAsset(reglages, Chemin);
            }

            foreach (var sousAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(Chemin))
                Object.DestroyImmediate(sousAsset, allowDestroyingAssets: true);
            return reglages;
        }

        static Material Fond(SurfaceDuFond surface)
        {
            var materiau = Materiau("Arpendo/Fond");
            materiau.SetInteger("_SurfaceDuFond", (int)surface);
            return materiau;
        }

        static Material Materiau(string shader) => new Material(Shader.Find(shader));

        // Une seule largeur pour toutes les routes, celle des rues de l'échantillon ; un style sans
        // filtre les prend toutes (ComponentFilterStack.Try).
        static RoadComponentVisualizerObject Routes(RoadStyleSheet style)
        {
            var couche = ScriptableObject.CreateInstance<RoadComponentVisualizerObject>();
            couche.Settings = new RoadComponentSettings { GameObjectOffset = 0.001f, RoadStyleSheet = style };
            return couche;
        }

        static RoadStyleSheet StyleDesRoutes(Material materiau)
        {
            var style = ScriptableObject.CreateInstance<RoadStyleSheet>();
            style.Styles = new List<RoadStyle>
            {
                new RoadStyle { Name = "Toutes", Filters = new ComponentFilterStack(), Width = 3.6f, PushUp = 0.0004f, Material = materiau },
            };
            return style;
        }

        static AreaComponentVisualizerObject Eau(Material materiau)
        {
            var couche = ScriptableObject.CreateInstance<AreaComponentVisualizerObject>();
            couche.Settings = new AreaComponentSettings
            {
                LayerName = "water",
                GameObjectOffset = 0.0007f,
                Styles = new List<AreaStyle> { new AreaStyle { ClassName = "water", Material = materiau, PushUp = 0.0004f } },
            };
            return couche;
        }

        // La hauteur des données, plafonnée ; chaque bâtiment part alors du sol (MaxHeight,
        // BasicExtrusionSettings.FilterHeight).
        static BuildingComponentVisualizerObject Bati(Material materiau)
        {
            var couche = ScriptableObject.CreateInstance<BuildingComponentVisualizerObject>();
            var plafond = new ExtrusionOptions { extrusionType = ExtrusionType.MaxHeight, maximumHeight = PlafondDuBati };
            couche.Settings = new BuildingComponentSettings
            {
                Material = materiau,
                BasicExtrusionSettings = new BasicExtrusionSettings { ExtrusionOptions = plafond },
            };
            return couche;
        }

        // Pente exacte en chaque clé : la dérivée de C·2^-z vaut -ln 2 · C·2^-z.
        static AnimationCurveContainer DistanceDeLaCamera()
        {
            var cles = Enumerable.Range(0, ZoomMaximal + 1).Select(zoom =>
            {
                var largeur = (float)(Circonference / Math.Pow(2, zoom));
                var pente = -largeur * Mathf.Log(2f);
                return new Keyframe(zoom, largeur, pente, pente);
            });
            var courbe = ScriptableObject.CreateInstance<AnimationCurveContainer>();
            courbe.Curve = new AnimationCurve(cles.ToArray());
            return courbe;
        }
    }
}
#endif
