using Arpendo.Domaine.Carte;
using Mapbox.BaseModule.Utilities;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// Le premier jeton, donné en mémoire au SDK à la place de son fichier. La carte est détruite avant
    /// que le SDK n'initialise : le test lit la configuration à sa place, et rien ne part sur le réseau.
    /// </summary>
    public class JetonDuDemarrageTests
    {
        GameObject camera;
        GameObject carte;

        [SetUp]
        public void OuvrirLaCarte()
        {
            camera = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" };
            new CarteMapbox().Afficher(new CameraDeCarte(new PointDeCarte(48.86745, 2.36350), 16, 60, () => 0), () => "tk.factice");
            carte = GameObject.Find("Carte");
            carte.GetComponent<CarteDuSdk>().Start();
        }

        [TearDown]
        public void Detruire()
        {
            Object.DestroyImmediate(carte);
            Object.DestroyImmediate(camera);
            ResourcesAPI.overrideAPI = null;
        }

        [Test]
        public void Le_SDK_lit_le_jeton_courant_telemetrie_coupee_puis_plus_rien_n_est_intercepte()
        {
            var lue = Resources.Load<TextAsset>(Constants.Path.MAPBOX_RESOURCES_RELATIVE);

            var configuration = JsonUtility.FromJson<MapboxConfiguration>(lue.text);
            Assert.That(configuration.AccessToken, Is.EqualTo("tk.factice"));
            Assert.That(configuration.TelemetryEnabled, Is.False);
            Assert.That(ResourcesAPI.overrideAPI, Is.Null);
        }

        [Test]
        public void Un_autre_chemin_se_charge_du_projet()
        {
            Assert.That(ResourcesAPI.overrideAPI, Is.Not.Null);

            Assert.That(Resources.Load<ReglagesCarte>(nameof(ReglagesCarte)), Is.Not.Null);

            Assert.That(ResourcesAPI.overrideAPI, Is.Not.Null);
        }

        [Test]
        public void Une_carte_detruite_avant_la_lecture_n_intercepte_plus_rien()
        {
            Assert.That(ResourcesAPI.overrideAPI, Is.Not.Null);

            Object.DestroyImmediate(carte);

            Assert.That(ResourcesAPI.overrideAPI, Is.Null);
        }
    }
}
