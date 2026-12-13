#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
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
        const string ShaderUni = "Universal Render Pipeline/Unlit";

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

            // En attendant le style de l'écran Jeu : les couleurs de l'échantillon MapboxComponents du
            // SDK 3.2.0 (GroundMaterial, RoadMaterial, Water, Park), en unlit, et un bâti gris qui se
            // détache du sol sans lumière.
            reglages.Sol = Ajouter("Sol", Materiau(new Color(0.896f, 0.896f, 0.896f)));
            var routes = Ajouter("Routes", Materiau(new Color(0.509f, 0.509f, 0.509f)));
            var eau = Ajouter("Eau", Materiau(new Color(0.6f, 0.867f, 1f)));
            var parcs = Ajouter("Parcs", Materiau(new Color(0.722f, 0.922f, 0.678f)));
            var bati = Ajouter("Bâti", Materiau(new Color(0.75f, 0.75f, 0.75f)));

            // Décalages verticaux de l'échantillon : ils empilent les couches de bas en haut, parcs,
            // eau, routes.
            reglages.Couches = new List<LayerVisualizerConstructor>
            {
                Ajouter("Couche des routes", Routes(Ajouter("Style des routes", StyleDesRoutes(routes)))),
                Ajouter("Couche de l'eau", Zone("water", "water", eau, decalage: 0.0007f, elevation: 0.0004f)),
                Ajouter("Couche des parcs", Zone("landuse", "park", parcs, decalage: 0.0001f, elevation: 0.0001f)),
                Ajouter("Couche du bâti", Bati(bati)),
            };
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

        // Déjà dans l'état que l'URP donne au matériau quand l'éditeur le valide, au chargement
        // (UnlitShader.ValidateMaterial, par BaseShaderGUI.SetMaterialKeywords) : sinon, l'éditeur
        // qui le charge réécrit l'asset en se fermant. La passe se désigne par son LightMode.
        static Material Materiau(Color couleur)
        {
            var materiau = new Material(Shader.Find(ShaderUni));
            materiau.SetColor("_BaseColor", couleur);
            materiau.SetColor("_Color", couleur);
            materiau.SetOverrideTag("RenderType", "Opaque");
            materiau.SetShaderPassEnabled("MotionVectors", false);
            return materiau;
        }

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

        static AreaComponentVisualizerObject Zone(string coucheVectorielle, string classe, Material materiau, float decalage, float elevation)
        {
            var couche = ScriptableObject.CreateInstance<AreaComponentVisualizerObject>();
            couche.Settings = new AreaComponentSettings
            {
                LayerName = coucheVectorielle,
                GameObjectOffset = decalage,
                Styles = new List<AreaStyle> { new AreaStyle { ClassName = classe, Material = materiau, PushUp = elevation } },
            };
            return couche;
        }

        // Extrusion par la hauteur des données, réglage par défaut du SDK.
        static BuildingComponentVisualizerObject Bati(Material materiau)
        {
            var couche = ScriptableObject.CreateInstance<BuildingComponentVisualizerObject>();
            couche.Settings = new BuildingComponentSettings { Material = materiau };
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
