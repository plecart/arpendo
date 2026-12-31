using System.Collections;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le personnage sur la vue de la carte (spec UX §3.4.1) : sa place, sa taille à l'écran, sa couleur.</summary>
    public class PersonnageTests : TestsDeRendu
    {
        // Du sol à son sommet, en dp : 83 de haut, un quart de sa hauteur au-dessus du sol.
        const float Sommet = 83 * 1.25f;

        GameObject _scene;
        Camera _oeil;
        CameraDeCarte _camera;
        Personnage _personnage;

        [TearDown]
        public void Ranger()
        {
            Object.DestroyImmediate(_personnage.gameObject);
            Object.DestroyImmediate(_scene);
        }

        void Installer(double zoom = 16)
        {
            _scene = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" };
            _oeil = _scene.GetComponent<Camera>();
            _camera = CameraDEssai.Creer(zoom);
            _scene.AddComponent<SuiviDeLaVue>().Suivre(_camera);
            _personnage = Personnage.Creer(_camera);
        }

        [UnityTest]
        public IEnumerator Il_garde_sa_taille_et_reste_droit_a_l_ecran_a_tout_zoom_et_sous_tout_angle([Values(6, 12, 18)] int zoom)
        {
            Installer(zoom);
            _camera.Poser(0, -50, 0);
            _camera.Poser(1, 50, 0);

            for (var tour = 0; tour < 360; tour += 45)
            {
                var (x, y) = (50 * Mathf.Cos(tour * Mathf.Deg2Rad), 50 * Mathf.Sin(tour * Mathf.Deg2Rad));
                _camera.Bouger(new (int, double, double)[] { (0, -x, -y), (1, x, y) });
                yield return MiseEnPage();

                Verifier(AEcran(_personnage.transform.position), Vector2.zero, $"ses pieds, à {_camera.Vue}");
                Verifier(AEcran(Attache), new Vector2(0f, Sommet), $"son sommet, à {_camera.Vue}");
            }
            Assert.That(_camera.Vue.Orientation, Is.Not.Zero);
        }

        // Le doigt libère la caméra au centre de l'écran, donc sur le point suivi, qu'il emmène ensuite.
        [UnityTest]
        public IEnumerator Camera_libre_il_reste_au_point_suivi()
        {
            Installer();
            _camera.Poser(0, 0, 30);
            _camera.Bouger(0, 0, 0);
            _camera.Bouger(0, 60, -200);
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Verifier(AEcran(_personnage.transform.position), new Vector2(60f, 200f), "ses pieds");
            Verifier(AEcran(Attache), new Vector2(60f, 200f + Sommet), "son sommet");
        }

        // Le rang que lit Personnage.shader ; 0, celui d'outline.
        [TestCase(1, 1)]
        [TestCase(10, 10)]
        [TestCase(0, 0)]
        [TestCase(11, 0)]
        [TestCase(-1, 0)]
        public void Il_prend_chaque_couleur_qu_on_lui_donne_et_outline_hors_de_la_table(int colorId, int rang)
        {
            Installer();
            _personnage.Teindre(7);

            _personnage.Teindre(colorId);

            var teinte = new MaterialPropertyBlock();
            _personnage.GetComponent<Renderer>().GetPropertyBlock(teinte);
            Assert.That(teinte.GetInteger("_Joueur"), Is.EqualTo(rang));
        }

        [UnityTest]
        public IEnumerator Au_repos_il_laisse_dormir_le_rendu_qu_une_autre_couleur_reveille()
        {
            Installer();
            _personnage.Teindre(7);
            _scene.AddComponent<RythmeDuRendu>().Suivre(Calques, _camera);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));

            _personnage.Teindre(3);
            yield return MiseEnPage();
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));
        }

        Vector3 Attache => _personnage.transform.Find("socket_top").position;

        // En dp depuis le centre de la vue, y vers le haut.
        Vector2 AEcran(Vector3 point)
        {
            var place = _oeil.WorldToViewportPoint(point) - Vector3.one / 2f;
            return new Vector2(place.x * _oeil.aspect, place.y) * (float)_camera.Hauteur;
        }

        static void Verifier(Vector2 vu, Vector2 attendu, string quoi) =>
            Assert.That((vu - attendu).magnitude, Is.LessThan(0.5f), $"{quoi} : {vu} au lieu de {attendu}");
    }
}
