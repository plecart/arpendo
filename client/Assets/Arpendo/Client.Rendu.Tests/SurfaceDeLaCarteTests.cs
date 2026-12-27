using System.Collections;
using System.Reflection;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les gestes de la carte (spec UX §7.2), à travers la pile de calques d'une carte ouverte.</summary>
    public class SurfaceDeLaCarteTests : TestsDeRendu
    {
        const int DureeDuRetourMs = 600;

        Texture2D _logo;
        CameraDeCarte _camera;
        HabillageDeLaCarte _habillage;
        Touchscreen _ecran;

        [SetUp]
        public void OuvrirLaCarte()
        {
            _logo = new Texture2D(254, 63);
            _camera = CameraDEssai.Creer(dureeDuRetourMs: () => DureeDuRetourMs);
            _habillage = new HabillageDeLaCarte(Calques, Textes.Fr);
            _habillage.Ouvrir(_camera, _logo);
        }

        [TearDown]
        public void Retirer()
        {
            if (_ecran != null)
                InputSystem.RemoveDevice(_ecran);
            _ecran = null;
            Object.DestroyImmediate(_logo);
        }

        IPanel Panneau => Calques.panel;

        static Vector2 ADroite(float dp) => Centre + new Vector2(dp, 0f);

        [UnityTest]
        public IEnumerator Un_doigt_libere_la_carte_a_24_dp_puis_la_tire_avec_lui()
        {
            yield return MiseEnPage();
            Doigt.Glisser(Panneau, Centre, ADroite(23f));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));

            Doigt.Bouger(Panneau, ADroite(24f));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));

            // Au milieu de l'écran, un dp vaut D / focale : 1 222,99 m / 692,82 dp au zoom 16.
            Doigt.Bouger(Panneau, ADroite(124f));
            var versLEst = (_camera.Vue.Centre.Longitude - CameraDEssai.Republique.Longitude) * 6378137 * System.Math.PI / 180;
            Assert.That(versLEst, Is.EqualTo(-176.5).Within(0.5), "mètres vers l'est");
        }

        [UnityTest]
        public IEnumerator Deux_doigts_qui_s_ecartent_du_double_zooment_d_un_niveau_sans_liberer_la_carte()
        {
            yield return MiseEnPage();
            Doigt.Poser(Panneau, ADroite(-50f));
            Doigt.Poser(Panneau, ADroite(50f), doigt: 1);
            Doigt.Bouger(Panneau, ADroite(-100f));
            Doigt.Bouger(Panneau, ADroite(100f), doigt: 1);

            Assert.That(_camera.Vue.Zoom, Is.EqualTo(17).Within(1e-6));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        [UnityTest]
        public IEnumerator Un_geste_parti_du_bandeau_ou_d_une_boite_modale_ne_la_bouge_pas()
        {
            yield return MiseEnPage();
            _habillage.Signaler(ConditionDuBandeau.PasDeReseau);
            yield return FinDeTransition();
            VerifierQueRienNeBouge(Calques.Q(className: "bandeau").worldBound.center);

            new Modale(null, "Corps", Bouton.DAction("Fermer")).Ouvrir(Calques);
            yield return FinDeTransition();
            VerifierQueRienNeBouge(new Vector2(Centre.x, 600f));
        }

        void VerifierQueRienNeBouge(Vector2 depart)
        {
            Doigt.Glisser(Panneau, depart, ADroite(100f), Centre);
            Doigt.Lever(Panneau, Centre);
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi), $"parti de {depart}");
        }

        // Chaque façon de perdre un doigt : le suivant glisse seul, au lieu de pincer avec un doigt fantôme.
        [UnityTest]
        public IEnumerator Un_doigt_perdu_n_est_plus_sur_la_carte(
            [Values("levé", "repris", "capture perdue", "focus perdu", "surface retirée")] string perte)
        {
            yield return MiseEnPage();
            Doigt.Poser(Panneau, ADroite(-50f));
            switch (perte)
            {
                // L'Input System y met la place d'un autre doigt : elle ne compte pas.
                case "levé":
                    Doigt.Lever(Panneau, ADroite(150f));
                    break;
                case "repris":
                    Doigt.Reprendre(Panneau, ADroite(150f));
                    break;
                case "capture perdue":
                    Calques[Calque.Attribution].CapturePointer(PointerId.touchPointerIdBase);
                    Doigt.Bouger(Panneau, ADroite(150f));
                    break;
                case "focus perdu":
                    ChangerLeFocus(false);
                    ChangerLeFocus(true);
                    break;
                default:
                    var surface = Calques.Q<SurfaceDeLaCarte>();
                    surface.RemoveFromHierarchy();
                    Calques[Calque.Ecran].Add(surface);
                    yield return MiseEnPage();
                    break;
            }

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Doigt.Poser(Panneau, ADroite(50f), doigt: 1);
            Doigt.Bouger(Panneau, ADroite(74f), doigt: 1);
            Assert.That((_camera.Etat, _camera.Vue.Zoom), Is.EqualTo((EtatDeCamera.Libre, 16d)));
        }

        // L'événement dit à qui est le doigt, l'écran tactile où il est : l'ordre des événements d'une image
        // longue n'est pas sûr.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_la_carte_suit_le_doigt_sans_evenement_de_mouvement()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(Centre);

            ToucherLEcran(TouchPhase.Moved, ADroite(24f));
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
        }

        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_mouvement_perime_ne_la_bouge_pas()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(Centre);

            Doigt.Bouger(Panneau, ADroite(100f));
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_doigt_leve_sans_evenement_n_est_plus_sur_la_carte()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(ADroite(-50f));

            ToucherLEcran(TouchPhase.Ended, ADroite(-50f));
            yield return MiseEnPage();

            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Null);
            _camera.Poser(1, 50, 0);
            _camera.Bouger(1, 74, 0);
            Assert.That((_camera.Etat, _camera.Vue.Zoom), Is.EqualTo((EtatDeCamera.Libre, 16d)), "un doigt fantôme pincerait");
        }

        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_la_souris_de_l_editeur_tire_encore_la_carte()
        {
            yield return MiseEnPage();
            _ecran = InputSystem.AddDevice<Touchscreen>();

            using (var appui = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = Centre }))
                Panneau.visualTree.SendEvent(appui);
            using (var geste = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = ADroite(24f) }))
                Panneau.visualTree.SendEvent(geste);
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.Not.Null);
        }

        // L'Input System ne relit pas la place d'un doigt reposé où il s'était levé : l'événement porte celle d'un
        // autre, et deux doigts confondus au départ zoomaient à fond en s'écartant.
        [UnityTest]
        public IEnumerator Un_appui_a_la_place_d_un_autre_doigt_ne_zoome_pas()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(ADroite(-100f));
            ToucherLEcran(TouchPhase.Began, ADroite(100f), touche: 2);
            Doigt.Poser(Panneau, ADroite(-100f), doigt: 1);
            yield return MiseEnPage();

            Assert.That(_camera.Vue.Zoom, Is.EqualTo(16).Within(0.01));
        }

        void PoserSurLEcranTactile(Vector2 place)
        {
            _ecran = InputSystem.AddDevice<Touchscreen>();
            ToucherLEcran(TouchPhase.Began, place);
            Doigt.Poser(Panneau, place);
        }

        // Un pixel de l'écran vaut une unité du panneau, son origine en bas à gauche.
        void ToucherLEcran(TouchPhase phase, Vector2 place, int touche = 1)
        {
            InputSystem.QueueStateEvent(_ecran, new TouchState { touchId = touche, phase = phase, position = new Vector2(place.x, Screen.height - place.y) });
            InputSystem.Update();
        }

        // Resté à la plaque, le doigt y mènerait le tap suivant, où qu'il soit.
        [UnityTest]
        public IEnumerator Au_focus_perdu_un_controle_perd_aussi_son_doigt()
        {
            yield return MiseEnPage();
            Doigt.Poser(Panneau, Calques.Q<VueDeLAttribution>().Plaque.worldBound.min + new Vector2(8f, 16f));
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Not.Null);

            ChangerLeFocus(false);

            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Null);
        }

        [UnityTest]
        public IEnumerator Ni_tap_ni_double_tap_ni_appui_long_ne_change_la_carte()
        {
            yield return MiseEnPage();
            var changements = 0;
            _camera.Changee += () => changements++;

            Doigt.Toucher(Panneau, Centre);
            yield return null;
            Doigt.Toucher(Panneau, Centre);
            Doigt.Toucher(Panneau, Centre);
            Doigt.Poser(Panneau, Centre);
            yield return new WaitForSecondsRealtime(0.8f);
            Doigt.Lever(Panneau, Centre);
            yield return MiseEnPage();

            Assert.That(changements, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Le_premier_pas_d_un_retour_ne_compte_pas_le_temps_d_avant()
        {
            yield return MiseEnPage();
            Doigt.Glisser(Panneau, Centre, ADroite(24f), ADroite(124f));
            Doigt.Lever(Panneau, Centre);
            yield return new WaitForSecondsRealtime(DureeDuRetourMs / 1000f);

            _camera.Recentrer();
            yield return null;
            yield return null;
            Assert.That(_camera.EnRetour, Is.True);

            yield return new WaitForSecondsRealtime(DureeDuRetourMs / 1000f + 0.1f);
            Assert.That((_camera.EnRetour, _camera.Vue.Centre), Is.EqualTo((false, CameraDEssai.Republique)));
        }

        [UnityTest]
        public IEnumerator La_hauteur_de_la_camera_suit_la_mise_en_page()
        {
            yield return MiseEnPage();
            Assert.That(_camera.Hauteur, Is.EqualTo(800));

            Calques.style.bottom = 160f;
            yield return MiseEnPage();
            Assert.That(_camera.Hauteur, Is.EqualTo(640));

            Calques.style.display = DisplayStyle.None;
            yield return MiseEnPage();
            Assert.That(_camera.Hauteur, Is.EqualTo(640), "masquée, elle garde sa hauteur");
        }

        // Le chemin par lequel le moteur lève Application.focusChanged.
        static void ChangerLeFocus(bool auPremierPlan) =>
            typeof(Application).GetMethod("InvokeFocusChanged", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { auPremierPlan });
    }
}
