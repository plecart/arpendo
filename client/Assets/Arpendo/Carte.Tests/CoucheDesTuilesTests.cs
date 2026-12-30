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
    /// <summary>
    /// Les maillages de la couche des tuiles, un par paquet : ce qu'ils portent, et leur place ; puis la capture, et ce
    /// qui l'interrompt.
    /// </summary>
    public class CoucheDesTuilesTests : TestsDeRendu
    {
        const int Moi = TuilesDEssai.Moi;

        CameraDeCarte _camera;
        CoucheDesTuiles _couche;
        GameObject _oeil;
        ReglagesCarte _reglages;
        int _vibrations;
        double _maintenant;

        [SetUp]
        public void Installer()
        {
            _oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" };
            _camera = CameraDEssai.Creer();
            _couche = new GameObject("Tuiles").AddComponent<CoucheDesTuiles>();
            _reglages = Resources.Load<ReglagesCarte>(nameof(ReglagesCarte));
            (_vibrations, _maintenant) = (0, 100);
            Suivre();
        }

        void Suivre() => _couche.Suivre(_camera, _reglages, () => _vibrations++, () => _maintenant);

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

        // Le rang 0 est celui d'une couleur qui manque, pas le mien.
        [UnityTest]
        public IEnumerator Sans_ma_couleur_aucun_bord_n_est_le_mien()
        {
            Shader.SetGlobalInteger("_Moi", 0);
            _couche.Changer(new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, null) });
            yield return MiseEnPage();
            Assert.That(Shader.GetGlobalInteger("_Moi"), Is.EqualTo(-1));

            _couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return MiseEnPage();
            Assert.That(Shader.GetGlobalInteger("_Moi"), Is.EqualTo(Moi));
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

        // ─── La capture ─────────────────────────────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Une_capture_vibre_une_fois_et_s_anime_400_ms(
            [ValueSource(typeof(TuilesDEssai), nameof(TuilesDEssai.CasDeCapture))] string cas)
        {
            _couche.Remplacer(Moi, TuilesDEssai.AvantLaCapture[cas]);
            yield return MiseEnPage();
            Assert.That(Animees(), Is.Zero);

            _couche.Capturer(TuilesDEssai.Ici);
            yield return MiseEnPage();
            Assert.That((Animees(), _vibrations), Is.EqualTo((1, 1)));

            _maintenant += 0.399;
            yield return MiseEnPage();
            Assert.That(Animees(), Is.EqualTo(1));

            _maintenant += 0.002;
            yield return MiseEnPage();
            Assert.That((Animees(), _vibrations), Is.EqualTo((0, 1)));
        }

        [UnityTest]
        public IEnumerator Une_seconde_capture_termine_la_premiere_et_dure_400_ms_elle_aussi()
        {
            _couche.Remplacer(Moi, new EtatDeTuile[0]);
            _couche.Capturer(TuilesDEssai.Ici);
            yield return MiseEnPage();
            _maintenant += 0.2;
            _couche.Capturer(GrilleH3.Voisines(TuilesDEssai.Ici)[0]);
            yield return MiseEnPage();
            Assert.That((Animees(), _vibrations), Is.EqualTo((1, 2)));

            _maintenant += 0.399;
            yield return MiseEnPage();
            Assert.That(Animees(), Is.EqualTo(1));

            _maintenant += 0.002;
            yield return MiseEnPage();
            Assert.That((Animees(), _vibrations), Is.EqualTo((0, 2)));
        }

        [UnityTest]
        public IEnumerator Un_lot_ne_s_anime_ni_ne_vibre_et_termine_la_capture_en_cours()
        {
            _couche.Remplacer(Moi, new EtatDeTuile[0]);
            _couche.Capturer(TuilesDEssai.Ici);
            yield return MiseEnPage();

            _couche.Changer(GrilleH3.Voisines(TuilesDEssai.Ici).Select(tuile => EtatDeTuile.Possedee(tuile, Moi)));
            yield return MiseEnPage();

            Assert.That((Animees(), _vibrations), Is.EqualTo((0, 1)));
        }

        [UnityTest]
        public IEnumerator Animations_coupees_la_couleur_change_d_un_coup_et_le_telephone_vibre()
        {
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            _couche.Remplacer(Moi, new EtatDeTuile[0]);

            _couche.Capturer(TuilesDEssai.Ici);
            yield return MiseEnPage();

            Assert.That((Animees(), _vibrations), Is.EqualTo((0, 1)));
            Assert.That(Paquets().Single().sharedMesh.GetIndexCount(1), Is.EqualTo(18), "ma tuile, déjà possédée");
        }

        [UnityTest]
        public IEnumerator Avant_l_affichage_une_capture_ne_s_anime_ni_ne_vibre()
        {
            Object.DestroyImmediate(_couche.gameObject);
            var objet = new GameObject("Tuiles");
            objet.SetActive(false);
            _couche = objet.AddComponent<CoucheDesTuiles>();
            _couche.Capturer(TuilesDEssai.Ici);

            Suivre();
            objet.SetActive(true);
            yield return MiseEnPage();

            Assert.That((Paquets().Length, Animees(), _vibrations), Is.EqualTo((1, 0, 0)));
        }

        [UnityTest]
        public IEnumerator Le_rendu_reste_eveille_le_temps_d_une_capture_et_pas_plus()
        {
            _couche.gameObject.AddComponent<RythmeDuRendu>().Suivre(Calques, _camera);
            _couche.Capturer(TuilesDEssai.Ici);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1), "l'animation, à l'arrêt sur sa première image");

            _maintenant += 1;
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));
        }

        // Les maillages qui se fondent sur la couche.
        int Animees() => _couche.GetComponentsInChildren<Renderer>().Count(rendu => rendu.sharedMaterials.Contains(_reglages.TuileCapturee.Last()));

        MeshFilter[] Paquets() => _couche.GetComponentsInChildren<MeshFilter>();
    }
}
