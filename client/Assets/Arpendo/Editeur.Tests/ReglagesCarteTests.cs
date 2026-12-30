using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// <c>ReglagesCarte.asset</c> tel qu'il est commité : nos shaders, chacun à sa surface, aucune couche
    /// des parcs, le bâti sous son plafond (spec UX §3.2), et le logo du SDK, référencé (§7.0).
    /// </summary>
    public class ReglagesCarteTests
    {
        const string Chemin = "Assets/Carte/Resources/ReglagesCarte.asset";

        static Object[] SousAssets() => AssetDatabase.LoadAllAssetRepresentationsAtPath(Chemin);

        // La surface est un rang de SurfaceDuFond ; l'aplat, écrit ou lu au stencil, un rang d'AplatDeTuile.
        [Test]
        public void Chaque_materiau_est_sur_un_shader_d_Arpendo_a_sa_surface_dans_l_ordre_du_peintre()
        {
            var materiaux = SousAssets().OfType<Material>().Select(Decrire).OrderBy(description => description, StringComparer.Ordinal);

            Assert.That(materiaux, Is.EqualTo(new[]
            {
                "2000 Sol : Arpendo/Fond, _Aplat 0, _SurfaceDuFond 0",
                "2001 Eau : Arpendo/Fond, _Aplat 0, _SurfaceDuFond 1",
                "2002 Routes : Arpendo/Fond, _Aplat 1, _SurfaceDuFond 4",
                "2003 Bâti : Arpendo/Bati, _AplatDuMur 3, _AplatDuToit 2",
                "2004 Tuiles possédées, Mur : Arpendo/Tuiles, _Aplat 3",
                "2004 Tuiles possédées, Rue : Arpendo/Tuiles, _Aplat 1",
                "2004 Tuiles possédées, Sol : Arpendo/Tuiles, _Aplat 0",
                "2004 Tuiles possédées, Toit : Arpendo/Tuiles, _Aplat 2",
                "2005 Tuiles à prendre : Arpendo/Tuiles, _Aplat 0",
                "2006 Tuile capturée, Mur : Arpendo/Tuiles, _Aplat 3",
                "2006 Tuile capturée, Rue : Arpendo/Tuiles, _Aplat 1",
                "2006 Tuile capturée, Sol : Arpendo/Tuiles, _Aplat 0",
                "2006 Tuile capturée, Toit : Arpendo/Tuiles, _Aplat 2",
            }));
        }

        static string Decrire(Material materiau)
        {
            // Unity les rend sans ordre.
            var proprietes = materiau.GetPropertyNames(MaterialPropertyType.Int).OrderBy(nom => nom, StringComparer.Ordinal)
                .Select(nom => $", {nom} {materiau.GetInteger(nom)}");
            return $"{materiau.renderQueue} {materiau.name} : {materiau.shader.name}{string.Concat(proprietes)}";
        }

        [Test]
        public void Les_couches_sont_les_routes_l_eau_et_le_bati_sans_les_parcs()
        {
            var couches = SousAssets().Select(asset => asset.name).Where(nom => nom.StartsWith("Couche "));

            Assert.That(couches, Is.EquivalentTo(new[] { "Couche des routes", "Couche de l'eau", "Couche du bâti" }));
        }

        [Test]
        public void Le_bati_est_plafonne_a_15_m()
        {
            var bati = new SerializedObject(SousAssets().Single(asset => asset.name == "Couche du bâti"));
            var extrusion = bati.FindProperty("Settings.BasicExtrusionSettings.ExtrusionOptions");
            var type = extrusion.FindPropertyRelative("extrusionType");

            Assert.That(type.enumNames[type.enumValueIndex], Is.EqualTo("MaxHeight"));
            Assert.That(extrusion.FindPropertyRelative("maximumHeight").floatValue, Is.EqualTo(15f));
        }

        [Test]
        public void Le_logo_est_celui_du_paquet_du_SDK()
        {
            var logo = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Chemin)).FindProperty("Logo").objectReferenceValue;

            Assert.That(logo, Is.InstanceOf<Texture2D>());
            Assert.That(AssetDatabase.GetAssetPath(logo), Does.StartWith("Packages/com.mapbox.sdk/").And.EndsWith("/mapbox-attribution.png"));
        }
    }
}
