using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>Les maillages de la couche des tuiles, un par paquet : ce qu'ils portent, et leur place.</summary>
    public class CoucheDesTuilesTests : TestsDeRendu
    {
        const int Moi = 7;

        CameraDeCarte _camera;
        CoucheDesTuiles _couche;
        GameObject _oeil;

        [SetUp]
        public void Installer()
        {
            _oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" };
            _camera = CameraDEssai.Creer();
            _couche = new GameObject("Tuiles").AddComponent<CoucheDesTuiles>();
            _couche.Suivre(_camera, Resources.Load<ReglagesCarte>(nameof(ReglagesCarte)).Tuiles);
        }

        [TearDown]
        public void Ranger()
        {
            Object.DestroyImmediate(_couche.gameObject);
            Object.DestroyImmediate(_oeil);
        }

        [UnityTest]
        public IEnumerator Un_paquet_porte_les_tuiles_a_prendre_puis_les_possedees()
        {
            _couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return MiseEnPage();

            var maillage = Paquets().Single().sharedMesh;
            Assert.That(maillage.indexFormat, Is.EqualTo(IndexFormat.UInt16));
            Assert.That((maillage.GetIndexCount(0), maillage.GetIndexCount(1)), Is.EqualTo((6 * 18u, 18u)));
            // Ma tuile, la dernière : à mon rang, un bord de chaque côté ; et le centre d'une tuile est à une soixantaine de
            // mètres de ses côtés, à la latitude de Paris.
            Assert.That(maillage.colors32.Skip(6 * 18), Is.All.EqualTo(new Color32(Moi, 255, 255, 255)));
            var places = new List<Vector4>();
            maillage.GetUVs(0, places);
            Assert.That(places[6 * 18].y, Is.EqualTo(0.1f).Within(0.02f));
            Assert.That(places[6 * 18 + 1].y, Is.Zero.Within(1e-6f), "un sommet du côté");
        }

        // Le centre de la vue est à l'origine du monde.
        [UnityTest]
        public IEnumerator La_couche_suit_la_vue_et_ses_bornes_entourent_ses_tuiles()
        {
            _couche.Remplacer(null, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            _camera.PointSuivi = GrilleH3.Contour(TuilesDEssai.Ici)[3];
            yield return MiseEnPage();

            var bornes = Paquets().Single().GetComponent<Renderer>().bounds;
            Assert.That(bornes.SqrDistance(Vector3.zero), Is.Zero.Within(1e-6f), "l'un de ses sommets est au centre");
            Assert.That(bornes.size.x, Is.EqualTo(0.2f).Within(0.02f));
            Assert.That(bornes.size.y, Is.Zero);
            Assert.That(bornes.size.z, Is.EqualTo(0.218f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator Une_couche_videe_n_a_plus_de_maillage()
        {
            _couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return MiseEnPage();
            _couche.Changer(new[] { EtatDeTuile.Libre(TuilesDEssai.Ici) });
            yield return MiseEnPage();

            Assert.That(Paquets(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator Au_repos_la_couche_laisse_dormir_le_rendu_qu_un_changement_reveille()
        {
            _couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            _couche.gameObject.AddComponent<RythmeDuRendu>().Suivre(Calques, _camera);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));

            _couche.Changer(new[] { EtatDeTuile.Libre(TuilesDEssai.Ici) });
            yield return MiseEnPage();
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));
        }

        MeshFilter[] Paquets() => _couche.GetComponentsInChildren<MeshFilter>();
    }
}
