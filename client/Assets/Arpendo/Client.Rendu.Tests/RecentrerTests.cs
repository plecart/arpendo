using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le bouton « Recentrer » d'une carte ouverte (spec UX §7.2).</summary>
    public class RecentrerTests : TestsDeRendu
    {
        const int Autre = 1;

        Texture2D _logo;
        CameraDeCarte _camera;

        [SetUp]
        public void Creer()
        {
            _logo = new Texture2D(254, 63);
            _camera = CameraDEssai.Creer(dureeDuRetourMs: () => Apparence.Duree(Mouvement.CameraMs));
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        IPanel Panneau => Calques.panel;

        VueDeRecentrer Vue => Calques.Q<VueDeRecentrer>();

        Bouton LeBouton => Vue.Q<Bouton>();

        // Ce qui entre et sort, autour du bouton.
        VisualElement Cadre => LeBouton.parent;

        Rect Bas => Calques.Q<CadreDuBas>().worldBound;

        void OuvrirLaCarte(bool avecLogo = true) => CadreDEssai.Poser(Calques, Textes.Fr).Ouvrir(_camera, avecLogo ? _logo : null);

        void Liberer()
        {
            _camera.PoserEnGlissant(Autre, 0, 0);
            _camera.Bouger(Autre, 100, 150);
            _camera.Lever(Autre);
        }

        void Tourner()
        {
            _camera.Poser(0, 0, 0);
            _camera.Poser(Autre, 100, 0);
            _camera.Bouger(Autre, 0, 100);
            _camera.Bouger(Autre, -100, 0);
            _camera.LeverTous();
        }

        IEnumerator OuvrirLibre()
        {
            OuvrirLaCarte();
            Liberer();
            yield return FinDeTransition();
        }

        // Entre la sortie du bouton, 180 ms, et la fin du retour, 600 ms.
        IEnumerator SortieDuBouton()
        {
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(LeBouton.worldBound.height, Is.Zero, "le bouton est parti");
        }

        // ─── La place ───

        [UnityTest]
        public IEnumerator Il_est_a_12_dp_du_bord_et_suit_le_cadre_du_bas(
            [ValueSource(nameof(Tailles))] Vector2Int ecran, [Values(24f, 48f)] float barre, [Values(1f, 2f)] float echelle, [Values(48f, 80f)] float rayon)
        {
            Redimensionner(ecran);
            yield return Regler(systeme => (systeme.ZoneSure, systeme.EchelleDePolice, systeme.RayonDesCoins) = (new Rect(0f, barre, ecran.x, ecran.y - barre), echelle, rayon));
            yield return OuvrirLibre();

            // À 133 et 138 dp du bas d'un cadre de 66 et 72 (spec UX §7.2).
            var (cadre, duBas) = ecran.x < 410 ? (66f, 133f) : (72f, 138f);
            Assert.That(Bas.height, (barre, echelle, rayon) == (24f, 1f, 48f) ? Is.EqualTo(cadre) : Is.GreaterThan(cadre));
            var bouton = LeBouton.worldBound;
            Assert.That((bouton.size, bouton.xMax), Is.EqualTo((new Vector2(54f, 62f), ecran.x - 12f)));
            Assert.That(ecran.y - bouton.yMax, Is.EqualTo(duBas + Bas.height - cadre).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator Il_suit_l_echelle_de_police_changee_carte_ouverte_et_son_noeud_avec_lui()
        {
            yield return OuvrirLibre();
            var avant = LeBouton.worldBound.yMax;
            Assert.That(avant, Is.EqualTo(667f));

            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            Assert.That(LeBouton.worldBound.yMax, Is.EqualTo(avant - (Bas.height - 66f)).And.LessThan(avant));
            Assert.That(Noeud.frame, Is.EqualTo(Ecran.CadreALEcran(LeBouton)));
        }

        [UnityTest]
        public IEnumerator Sans_attribution_il_est_a_la_meme_place()
        {
            OuvrirLaCarte(avecLogo: false);
            Liberer();
            yield return FinDeTransition();

            Assert.That(LeBouton.worldBound.yMax, Is.EqualTo(667f));
        }

        // ─── Visible ou masqué ───

        [UnityTest]
        public IEnumerator Il_se_montre_carte_libre_ou_tournee_et_se_retire_au_retour([Values] bool tournee)
        {
            OuvrirLaCarte();
            yield return FinDeTransition();
            Assert.That(LeBouton.worldBound.height, Is.Zero, "en suivi, nord en haut");
            Assert.That(Lus(), Has.None.EqualTo("Recentrer"));

            if (tournee)
                Tourner();
            else
                Liberer();
            yield return FinDeTransition();
            Assert.That((LeBouton.worldBound.height, Cadre.resolvedStyle.opacity), Is.EqualTo((62f, 1f)));
            Assert.That(Lus().Skip(2), Is.EqualTo(new[] { "Recentrer", "© Mapbox", "© OpenStreetMap", "Improve this map" }), "après le cadre");

            _camera.Recentrer();
            yield return FinDeTransition();
            Assert.That(LeBouton.worldBound.height, Is.Zero);
            Assert.That(Lus(), Has.None.EqualTo("Recentrer"));
        }

        [UnityTest]
        public IEnumerator Il_entre_et_sort_en_fondu_et_en_glissant_de_8_dp()
        {
            yield return OuvrirLibre();
            Assert.That(Allure(), Is.EqualTo((1f, 0f)));
            Assert.That(Durees(), Is.All.EqualTo(Mouvement.BaseEntreeMs));

            _camera.Recentrer();
            yield return FinDeTransition();
            Assert.That(Allure(), Is.EqualTo((0f, 8f)));
            Assert.That(Durees(), Is.All.EqualTo(Mouvement.BaseSortieMs));
        }

        [UnityTest]
        public IEnumerator Animations_coupees_il_parait_se_retire_et_ramene_la_carte_d_un_coup()
        {
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            OuvrirLaCarte();
            Liberer();
            yield return MiseEnPage();
            yield return null;
            Assert.That(Allure(), Is.EqualTo((1f, 0f)));

            Doigt.Toucher(Panneau, LeBouton.worldBound.center);
            Assert.That((_camera.EnRetour, _camera.Vue.Centre), Is.EqualTo((false, CameraDEssai.Republique)));
            yield return MiseEnPage();
            Assert.That(LeBouton.worldBound.height, Is.Zero);
        }

        // ─── Le tap ───

        [UnityTest]
        public IEnumerator Un_tap_ramene_la_carte_et_rend_sa_place_une_fois_arrivee()
        {
            yield return OuvrirLibre();
            var place = LeBouton.worldBound.center;

            Doigt.Toucher(Panneau, place);
            Assert.That((_camera.Etat, _camera.EnRetour), Is.EqualTo((EtatDeCamera.Suivi, true)));
            yield return new WaitForSecondsRealtime(0.8f);

            Assert.That((_camera.EnRetour, _camera.Vue.Centre), Is.EqualTo((false, CameraDEssai.Republique)));
            Assert.That(Panneau.Pick(place), Is.InstanceOf<SurfaceDeLaCarte>());
        }

        [UnityTest]
        public IEnumerator Un_second_tap_n_arrete_pas_le_retour_pendant_la_sortie_du_bouton_ni_apres([Values] bool boutonParti)
        {
            yield return OuvrirLibre();
            var place = LeBouton.worldBound.center;
            Doigt.Toucher(Panneau, place);
            if (boutonParti)
                yield return SortieDuBouton();
            Assert.That(_camera.EnRetour, Is.True);

            Doigt.Toucher(Panneau, place);
            Assert.That((_camera.Etat, _camera.EnRetour), Is.EqualTo((EtatDeCamera.Suivi, true)));

            Doigt.Poser(Panneau, Centre);
            Assert.That((_camera.Etat, _camera.EnRetour), Is.EqualTo((EtatDeCamera.Libre, false)), "ailleurs, un doigt l'arrête");
        }

        // Il s'emboîte avec « Partie », dont le rectangle recouvre le sien (spec UX §1.4).
        [UnityTest]
        public IEnumerator Un_doigt_pose_dans_un_coin_de_son_rectangle_atteint_la_carte([Values] bool enRetour)
        {
            yield return OuvrirLibre();
            var place = LeBouton.worldBound;
            if (enRetour)
            {
                Doigt.Toucher(Panneau, place.center);
                yield return SortieDuBouton();
            }

            foreach (var coin in new[] { new Vector2(place.xMin, place.yMin), new Vector2(place.xMax, place.yMin), new Vector2(place.xMin, place.yMax), new Vector2(place.xMax, place.yMax) })
                Assert.That(Panneau.Pick(Vector2.MoveTowards(coin, place.center, 8f)), Is.InstanceOf<SurfaceDeLaCarte>(), $"{coin - place.center}");
            // À 1 dp du bord, au milieu de chaque côté et à chaque pointe.
            for (var angle = 0; angle < 360; angle += 30)
            {
                var portee = angle % 60 == 0 ? place.width / 2f : place.height / 2f;
                var bord = place.center + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * (portee - 1f);
                Assert.That(Panneau.Pick(bord), Is.Not.InstanceOf<SurfaceDeLaCarte>(), $"{angle}°");
            }
        }

        // ─── Le glissement ───

        [UnityTest]
        public IEnumerator Un_doigt_qui_bouge_de_23_dp_le_touche_encore()
        {
            yield return OuvrirLibre();
            var depart = LeBouton.worldBound.center;

            Doigt.Glisser(Panneau, depart, depart + new Vector2(0f, -23f));
            Doigt.Lever(Panneau, depart + new Vector2(0f, -23f));

            Assert.That((_camera.Etat, _camera.EnRetour), Is.EqualTo((EtatDeCamera.Suivi, true)));
        }

        // Carte tournée, encore en suivi : le doigt seul la libère, le second pince.
        [UnityTest]
        public IEnumerator A_24_dp_le_doigt_va_a_la_carte_seul_ou_avec_un_autre([Values] bool autreDoigt)
        {
            OuvrirLaCarte();
            Tourner();
            yield return FinDeTransition();
            var depart = LeBouton.worldBound.center;
            if (autreDoigt)
                Doigt.Poser(Panneau, Centre, Autre);

            Doigt.Glisser(Panneau, depart, depart + new Vector2(0f, -24f));
            Assert.That(_camera.Etat, Is.EqualTo(autreDoigt ? EtatDeCamera.Suivi : EtatDeCamera.Libre));
            Assert.That(Vue.Query<Bouton>().Active().ToList(), Is.Empty);
            Doigt.Bouger(Panneau, Centre + new Vector2(60f, 60f));
            Assert.That(_camera.Vue, Is.Not.EqualTo(new VueDeCarte(CameraDEssai.Republique, 16, 180)), "elle suit le doigt");
            Doigt.Lever(Panneau, depart);

            Assert.That(_camera.EnRetour, Is.False, "aucun tap");
        }

        [UnityTest]
        public IEnumerator Un_glissement_parti_de_sa_place_vide_prend_la_carte()
        {
            yield return OuvrirLibre();
            var depart = LeBouton.worldBound.center;
            Doigt.Toucher(Panneau, depart);
            yield return SortieDuBouton();

            Doigt.Glisser(Panneau, depart, depart + new Vector2(0f, -23f));
            Assert.That(_camera.EnRetour, Is.True);
            Doigt.Bouger(Panneau, depart + new Vector2(0f, -24f));

            Assert.That((_camera.Etat, _camera.EnRetour), Is.EqualTo((EtatDeCamera.Libre, false)));
        }

        // ─── Le lecteur d'écran ───

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_l_appuie_a_sa_place()
        {
            yield return OuvrirLibre();

            Assert.That((Noeud.role, Noeud.frame), Is.EqualTo((AccessibilityRole.Button, Ecran.CadreALEcran(LeBouton))));
            Assert.That(LeBouton.Appuyer(), Is.True);
            Assert.That(_camera.EnRetour, Is.True);
        }

        static AccessibilityNode Noeud => AssistiveSupport.activeHierarchy.rootNodes.Single(noeud => noeud.label == "Recentrer");

        static IEnumerable<string> Lus() => Lus(AssistiveSupport.activeHierarchy);

        (float Opacite, float Decalage) Allure() => (Cadre.resolvedStyle.opacity, Cadre.resolvedStyle.translate.y);

        IEnumerable<float> Durees() => Cadre.resolvedStyle.transitionDuration.Select(duree => duree.unit == TimeUnit.Second ? duree.value * 1000f : duree.value);
    }
}
