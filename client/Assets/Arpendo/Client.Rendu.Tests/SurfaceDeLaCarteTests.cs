using System.Collections;
using System.Reflection;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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
        EcranTactileDEssai _ecran;

        [SetUp]
        public void OuvrirLaCarte()
        {
            _logo = new Texture2D(254, 63);
            _camera = CameraDEssai.Creer(dureeDuRetourMs: () => DureeDuRetourMs);
            var cadre = new CadreDuBas();
            Calques[Calque.Cadre].Add(cadre);
            _habillage = new HabillageDeLaCarte(Calques, Textes.Fr, cadre);
            _habillage.Ouvrir(_camera, _logo);
        }

        [TearDown]
        public void Retirer()
        {
            _ecran?.Dispose();
            _ecran = null;
            Object.DestroyImmediate(_logo);
        }

        IPanel Panneau => Calques.panel;

        // La mention Mapbox, un contrôle qui cède ses glissements.
        VisualElement Bande => Calques.Q(className: "attribution__bande");

        Vector2 SurLaBande => Bande.worldBound.min + new Vector2(8f, 16f);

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

            _ecran.Toucher(TouchPhase.Moved, ADroite(24f));
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
        }

        // Le téléphone en a un dès l'ouverture de la carte, quand la surface n'a pas encore de taille.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_present_avant_la_mise_en_page_la_carte_s_ouvre()
        {
            yield return MiseEnPage();
            _ecran = new EcranTactileDEssai();

            // Une exception dans la surface fait échouer le test.
            Calques[Calque.Ecran].Add(new SurfaceDeLaCarte(_camera));
            yield return MiseEnPage();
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

            _ecran.Toucher(TouchPhase.Ended, ADroite(-50f));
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
            _ecran = new EcranTactileDEssai();

            using (var appui = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = Centre }))
                Panneau.visualTree.SendEvent(appui);
            using (var geste = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = ADroite(24f) }))
                Panneau.visualTree.SendEvent(geste);
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.Not.Null);
        }

        // Deux doigts au même endroit, puis chacun à sa place, zoomeraient à fond.
        [UnityTest]
        public IEnumerator Un_appui_a_la_place_d_un_autre_doigt_ne_zoome_pas([Values] bool dejaLeve)
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(ADroite(-100f));
            _ecran.Toucher(TouchPhase.Began, ADroite(100f), touche: 2);
            if (dejaLeve)
                _ecran.Toucher(TouchPhase.Ended, ADroite(100f), touche: 2);
            Doigt.Poser(Panneau, ADroite(-100f), doigt: 1);
            yield return MiseEnPage();

            Assert.That(_camera.Vue.Zoom, Is.EqualTo(16).Within(0.01));
        }

        // Le premier avance dans l'image où l'autre arrive, posé sur la carte ou pris au cadre du bas.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_doigt_qui_arrive_trouve_l_autre_a_sa_place([Values] bool dUnControle)
        {
            yield return MiseEnPage();
            var arrivee = dUnControle ? SurLaBande : new Vector2(SurLaBande.x, 550f);
            var premier = new Vector2(arrivee.x, Centre.y);
            PoserSurLEcranTactile(premier);
            if (dUnControle)
            {
                _ecran.Toucher(TouchPhase.Began, arrivee, touche: 2);
                Doigt.Poser(Panneau, arrivee, doigt: 1);
                yield return MiseEnPage();
            }

            _ecran.Toucher(TouchPhase.Moved, premier + new Vector2(0f, 20f));
            if (dUnControle)
            {
                _ecran.Toucher(TouchPhase.Moved, arrivee - new Vector2(0f, 24f), touche: 2);
                Doigt.Bouger(Panneau, arrivee - new Vector2(0f, 24f), doigt: 1);
            }
            else
            {
                _ecran.Toucher(TouchPhase.Began, arrivee, touche: 2);
                Doigt.Poser(Panneau, arrivee, doigt: 1);
            }
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase + 1), Is.InstanceOf<SurfaceDeLaCarte>());
            yield return MiseEnPage();

            VerifierSuivieAuZoom16();
        }

        // Les deux avancent ensemble de 40 dp, en travers de leur écart, dans l'image où l'un s'en va : deux doigts ne
        // libèrent pas la carte, et leur écart comme leur angle n'ont pas changé.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_doigt_qui_s_en_va_laisse_l_autre_a_sa_place(
            [Values("levé", "repris", "capture perdue", "sans événement")] string voie, [Values(0, 1)] int parti)
        {
            yield return MiseEnPage();
            var departs = new[] { -100f, 50f };
            PoserSurLEcranTactile(ADroite(departs[0]));
            _ecran.Toucher(TouchPhase.Began, ADroite(departs[1]), touche: 2);
            Doigt.Poser(Panneau, ADroite(departs[1]), doigt: 1);
            yield return MiseEnPage();

            for (var doigt = 0; doigt < 2; doigt++)
                _ecran.Toucher(doigt == parti ? DernierePhase(voie) : TouchPhase.Moved, ADroite(departs[doigt]) + new Vector2(0f, 40f), touche: doigt + 1);
            switch (voie)
            {
                case "levé":
                    Doigt.Lever(Panneau, Centre, parti);
                    break;
                case "repris":
                    Doigt.Reprendre(Panneau, Centre, parti);
                    break;
                case "capture perdue":
                    Calques[Calque.Attribution].CapturePointer(PointerId.touchPointerIdBase + parti);
                    Doigt.Bouger(Panneau, Centre, parti);
                    break;
            }
            yield return MiseEnPage();

            VerifierSuivieAuZoom16();
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase + parti), Is.Not.InstanceOf<SurfaceDeLaCarte>());
        }

        static TouchPhase DernierePhase(string voie) => voie switch
        {
            "repris" => TouchPhase.Canceled,
            "capture perdue" => TouchPhase.Moved,
            _ => TouchPhase.Ended,
        };

        void VerifierSuivieAuZoom16()
        {
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(_camera.Vue.Zoom, Is.EqualTo(16).Within(1e-3));
            Assert.That(_camera.Vue.Orientation, Is.Zero);
        }

        // L'écran donne au toucher suivant le rang de celui qui s'est levé, et peut lui redonner son numéro, avant que la
        // carte n'apprenne la levée.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_doigt_repose_ailleurs_dans_la_meme_image_ne_tire_pas_la_carte()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(Centre);
            yield return MiseEnPage();

            _ecran.Toucher(TouchPhase.Ended, Centre);
            _ecran.Toucher(TouchPhase.Began, ADroite(100f));
            Doigt.Lever(Panneau, Centre);
            Doigt.Poser(Panneau, ADroite(100f));
            yield return MiseEnPage();

            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        // ─── Les contrôles et l'écran tactile ───

        // En dp vers la droite, dans l'ordre : la pose et le glissement sur l'écran, puis la place que portent les deux
        // événements.
        static readonly (string Cas, float Pose, float Glisse, float Appui, float Geste, bool Cede)[] Glissements =
        {
            ("appui à la place d'un autre doigt", 30f, 33f, 0f, 33f, false),
            ("mouvement périmé", 0f, 0f, 0f, 30f, false),
            ("glissé avant l'événement d'appui", 0f, 30f, 0f, 30f, true),
        };

        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_controle_mesure_le_glissement_sur_l_ecran(
            [ValueSource(nameof(Glissements))] (string Cas, float Pose, float Glisse, float Appui, float Geste, bool Cede) glissement)
        {
            yield return MiseEnPage();
            Vector2 SurLaBandeA(float dp) => SurLaBande + new Vector2(dp, 0f);
            _ecran = new EcranTactileDEssai();
            _ecran.Toucher(TouchPhase.Began, SurLaBandeA(glissement.Pose));
            _ecran.Toucher(TouchPhase.Moved, SurLaBandeA(glissement.Glisse));

            Doigt.Glisser(Panneau, SurLaBandeA(glissement.Appui), SurLaBandeA(glissement.Geste));

            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), glissement.Cede ? Is.InstanceOf<SurfaceDeLaCarte>() : Is.SameAs(Bande));
        }

        // Resté au cadre du bas, le doigt garderait le rendu éveillé et y mènerait le toucher suivant.
        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_controle_perd_un_doigt_leve_sans_evenement()
        {
            yield return MiseEnPage();
            PoserSurLEcranTactile(SurLaBande);
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.SameAs(Bande));

            _ecran.Toucher(TouchPhase.Ended, SurLaBande);
            yield return MiseEnPage();
            yield return null;

            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Null);
        }

        [UnityTest]
        public IEnumerator Avec_un_ecran_tactile_un_tap_dont_la_levee_arrive_une_image_apres_actionne_le_controle()
        {
            _camera.PoserEnGlissant(0, 0, 0);
            _camera.Bouger(0, 100, 150);
            _camera.LeverTous();
            yield return FinDeTransition();
            var place = Calques.Q<VueDeRecentrer>().Q<Bouton>().worldBound.center;
            PoserSurLEcranTactile(place);

            _ecran.Toucher(TouchPhase.Ended, place);
            yield return null;
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.InstanceOf<Bouton>(), "il attend encore sa levée");
            Doigt.Lever(Panneau, place);

            Assert.That(_camera.EnRetour, Is.True);
        }

        // Un PC tactile ou la vue Simulator en a un avant le test.
        [Test]
        public void Le_banc_ecarte_l_ecran_tactile_du_poste_puis_le_rend()
        {
            Fermer();
            var duPoste = InputSystem.AddDevice<Touchscreen>();
            Ouvrir();
            Assert.That(Touchscreen.current, Is.Null);

            Fermer();
            Assert.That(Touchscreen.current, Is.SameAs(duPoste));
            InputSystem.RemoveDevice(duPoste);
            Ouvrir();
        }

        void PoserSurLEcranTactile(Vector2 place)
        {
            _ecran = new EcranTactileDEssai();
            _ecran.Toucher(TouchPhase.Began, place);
            Doigt.Poser(Panneau, place);
        }

        // Resté au cadre du bas, le doigt y mènerait le tap suivant, où qu'il soit.
        [UnityTest]
        public IEnumerator Au_focus_perdu_un_controle_perd_aussi_son_doigt()
        {
            yield return MiseEnPage();
            Doigt.Poser(Panneau, SurLaBande);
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
            // Pour de vrai : la durée d'un appui se lit sur l'heure des événements.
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
            yield return Attendre(DureeDuRetourMs / 1000f);

            _camera.Recentrer();
            yield return null;
            yield return null;
            Assert.That(_camera.EnRetour, Is.True);

            yield return Attendre(DureeDuRetourMs / 1000f + 0.1f);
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
