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

        // L'ordre du peintre, par file de rendu : l'URP trie par elle avant de trier par distance
        // (UniversalRenderPipeline.cs, defaultOpaqueSortFlags, URP 17.3). Toutes sont opaques : jusqu'à 2500, le reste
        // est à ce qui se dessine par-dessus, comme le marqueur du joueur.
        enum Ordre
        {
            Sol = (int)RenderQueue.Geometry,
            Eau,
            Routes,
            Bati,
            TuilesPossedees,
            TuilesAPrendre,
            TuileCapturee,
        }

        // Les passes de Tuiles.shader, connues par leur LightMode.
        static readonly string[] PassesDesTuiles = { "UniversalForward", "SRPDefaultUnlit", "UniversalForwardOnly" };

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
            // Une tuile possédée couvre l'eau comme le sol (spec UX §3.2).
            reglages.Sol = Ajouter("Sol", Fond(Ordre.Sol, SurfaceDuFond.Sol, AplatDeTuile.Sol));
            var eau = Ajouter("Eau", Fond(Ordre.Eau, SurfaceDuFond.Eau, AplatDeTuile.Sol));
            var routes = Ajouter("Routes", Fond(Ordre.Routes, SurfaceDuFond.Route, AplatDeTuile.Rue));
            var bati = Ajouter("Bâti", Materiau(
                "Arpendo/Bati", Ordre.Bati, ("_AplatDuToit", (int)AplatDeTuile.Toit), ("_AplatDuMur", (int)AplatDeTuile.Mur)));

            var aPrendre = Ajouter("Tuiles à prendre", Tuiles(Ordre.TuilesAPrendre, "SRPDefaultUnlit"));
            Material[] ParAplat(string nom, Ordre ordre, string passe) => ((AplatDeTuile[])Enum.GetValues(typeof(AplatDeTuile)))
                .Select(aplat => Ajouter($"{nom}, {aplat}", Tuiles(ordre, passe, ("_Aplat", (int)aplat))))
                .Prepend(aPrendre).ToArray();
            reglages.Tuiles = ParAplat("Tuiles possédées", Ordre.TuilesPossedees, "UniversalForward");
            reglages.TuileCapturee = ParAplat("Tuile capturée", Ordre.TuileCapturee, "UniversalForwardOnly");

            // Sans couche, un parc a la couleur du sol (spec UX §3.2). Les décalages verticaux sont ceux de
            // l'échantillon MapboxComponents du SDK 3.2.0 ; l'ordre, lui, vient des files.
            reglages.Couches = new List<LayerVisualizerConstructor>
            {
                Ajouter("Couche des routes", Routes(Ajouter("Style des routes", StyleDesRoutes(routes)))),
                Ajouter("Couche de l'eau", Eau(eau)),
                Ajouter("Couche du bâti", Bati(bati)),
            };
            reglages.Logo = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminDuLogo);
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

        static Material Fond(Ordre ordre, SurfaceDuFond surface, AplatDeTuile aplat) =>
            Materiau("Arpendo/Fond", ordre, ("_SurfaceDuFond", (int)surface), ("_Aplat", (int)aplat));

        // Le matériau coupe les passes qui ne sont pas la sienne.
        static Material Tuiles(Ordre ordre, string passe, params (string, int)[] proprietes)
        {
            var materiau = Materiau("Arpendo/Tuiles", ordre, proprietes);
            foreach (var autre in PassesDesTuiles.Where(autre => autre != passe))
                materiau.SetShaderPassEnabled(autre, false);
            return materiau;
        }

        static Material Materiau(string shader, Ordre ordre, params (string Nom, int Valeur)[] proprietes)
        {
            var materiau = new Material(Shader.Find(shader)) { renderQueue = (int)ordre };
            foreach (var (nom, valeur) in proprietes)
                materiau.SetInteger(nom, valeur);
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
    }
}
#endif
