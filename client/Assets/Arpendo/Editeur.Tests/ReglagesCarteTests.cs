using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// <c>ReglagesCarte.asset</c> tel qu'il est commité : nos shaders, chacun à sa surface, aucune couche
    /// des parcs, et le bâti sous son plafond (spec UX §3.2).
    /// </summary>
    public class ReglagesCarteTests
    {
        static Object[] SousAssets() => AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Carte/Resources/ReglagesCarte.asset");

        [Test]
        public void Chaque_materiau_est_sur_un_shader_d_Arpendo_a_sa_surface()
        {
            var materiaux = SousAssets().OfType<Material>().Select(materiau =>
                (materiau.name, materiau.shader.name, materiau.HasInteger("_SurfaceDuFond") ? (SurfaceDuFond?)materiau.GetInteger("_SurfaceDuFond") : null));

            Assert.That(materiaux, Is.EquivalentTo(new (string, string, SurfaceDuFond?)[]
            {
                ("Sol", "Arpendo/Fond", SurfaceDuFond.Sol),
                ("Eau", "Arpendo/Fond", SurfaceDuFond.Eau),
                ("Routes", "Arpendo/Fond", SurfaceDuFond.Route),
                ("Bâti", "Arpendo/Bati", null),
            }));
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
    }
}
