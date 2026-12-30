using System.Collections;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La caméra d'Unity sur la vue de la carte, au-dessus de <see cref="CarteAbsente"/>.</summary>
    public class SuiviDeLaVueTests
    {
        Camera _oeil;

        [SetUp]
        public void Installer() => _oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();

        [TearDown]
        public void Retirer()
        {
            Object.DestroyImmediate(GameObject.Find(nameof(CarteAbsente)));
            Object.DestroyImmediate(_oeil.gameObject);
        }

        // Deux largeurs d'une tuile web du zoom, à 1 000 m l'unité : 2 × 40 075,016 686 / 2^zoom.
        [TestCase(6, 1252.3443f)]
        [TestCase(18, 0.30574811f)]
        public void Elle_vise_l_origine_a_la_distance_du_zoom_sous_60_degres(int zoom, float distance)
        {
            Ouvrir(zoom);

            var place = _oeil.transform.position / distance;
            Assert.That(place.x, Is.Zero.Within(1e-4f));
            Assert.That(place.y, Is.EqualTo(Mathf.Sqrt(3f) / 2f).Within(1e-4f));
            Assert.That(place.z, Is.EqualTo(-0.5f).Within(1e-4f), "au sud, elle regarde le nord");
            Assert.That(Vector3.Dot(_oeil.transform.forward, -place.normalized), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(_oeil.fieldOfView, Is.EqualTo(60f));
            Assert.That(_oeil.nearClipPlane, Is.EqualTo(0.5f * distance).Within(1e-4f * distance));
            Assert.That(_oeil.farClipPlane, Is.EqualTo(2f * distance).Within(1e-4f * distance));
        }

        [Test]
        public void Les_quatre_coins_de_l_ecran_touchent_le_sol_entre_les_plans_de_coupe(
            [NUnit.Framework.Range(6, 18)] int zoom, [Values(360f / 800f, 1f)] float largeurSurHauteur)
        {
            Ouvrir(zoom);
            _oeil.aspect = largeurSurHauteur;

            foreach (var coin in new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(0f, 1f), new Vector3(1f, 1f) })
            {
                var regard = _oeil.ViewportPointToRay(coin).direction;
                Assert.That(regard.y, Is.Negative, "sous l'horizon");
                var jusquAuSol = regard * (-_oeil.transform.position.y / regard.y);
                Assert.That(Vector3.Dot(jusquAuSol, _oeil.transform.forward), Is.GreaterThan(_oeil.nearClipPlane));
                // À vol d'oiseau, plus long que la profondeur : c'est ainsi que le SDK écarte ses tuiles.
                Assert.That(jusquAuSol.magnitude, Is.LessThan(_oeil.farClipPlane));
            }
        }

        [UnityTest]
        public IEnumerator Elle_suit_un_changement_de_vue_a_la_fin_de_l_image()
        {
            var camera = Ouvrir(16);
            var avant = _oeil.transform.position;

            // Un demi-tour à deux doigts : le premier quart passe le seuil, le second tourne la carte.
            camera.Poser(0, 0, 0);
            camera.Poser(1, 100, 0);
            camera.Bouger(1, 0, 100);
            camera.Bouger(1, -100, 1);
            Assert.That(_oeil.transform.position, Is.EqualTo(avant), "pas avant la fin de l'image");
            yield return null;
            yield return null;

            var cap = _oeil.transform.eulerAngles.y;
            Assert.That(Mathf.DeltaAngle(cap, (float)camera.Vue.Orientation), Is.Zero.Within(0.01f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(cap, 0f)), Is.GreaterThan(45f), "la carte a tourné");
        }

        // Le SDK tire ses tuiles de ce que voit la caméra d'Unity : un écran plus large en demande d'autres.
        [UnityTest]
        public IEnumerator Aux_proportions_de_l_ecran_changees_elle_montre_la_vue_une_fois_de_plus()
        {
            var montrees = 0;
            _oeil.aspect = 0.5f;
            _oeil.gameObject.AddComponent<SuiviDeLaVue>().Suivre(CameraDEssai.Creer(), _ => montrees++);
            yield return null;
            yield return null;
            Assert.That(montrees, Is.EqualTo(1), "rien n'a changé");

            _oeil.aspect = 1f;
            yield return null;
            yield return null;
            Assert.That(montrees, Is.EqualTo(2));
        }

        static CameraDeCarte Ouvrir(double zoom)
        {
            var camera = CameraDEssai.Creer(zoom);
            new CarteAbsente().Afficher(camera, jetonCourant: null, vibrer: null);
            return camera;
        }
    }
}
