using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les retours de la caméra : « Recentrer » (spec UX §7.2), et le nord repris de lui-même après une
    /// petite rotation. À mi-durée, la courbe ease-out cubic a fait les 7/8 du chemin. NUnit 3.5 (ADR
    /// client-03, décision 2).
    /// </summary>
    public class CameraDeCarteRetoursTests
    {
        // ─── « Recentrer » ───

        [Test]
        public void Recentrer_reprend_le_suivi_aussitot_puis_glisse_jusqu_au_point()
        {
            var banc = LibreEtTournee(80, zoom: 12);
            var depart = banc.Camera.Vue;
            banc.Changements = 0;

            banc.Camera.Recentrer();
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.RecentrerVisible, Is.False);
            Assert.That(banc.Camera.EnRetour, Is.True);
            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(depart.Zoom));
            banc.VerifierLeCentre(depart.Centre);
            Assert.That(banc.Changements, Is.EqualTo(1));

            banc.Camera.Avancer(599);
            Assert.That(banc.Camera.EnRetour, Is.True);
            Assert.That(banc.Changements, Is.EqualTo(2));
            banc.Camera.Avancer(1);

            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, 16, 0)));
            Assert.That(banc.Camera.RecentrerVisible, Is.False);
        }

        [TestCase(17, 17)]
        [TestCase(14, 14)]
        [TestCase(13.9, 16)]
        [TestCase(6, 16)]
        public void Recentrer_garde_un_zoom_de_rue_ou_y_revient(double depart, double zoom)
        {
            var banc = new BancDeCamera(depart);
            banc.Liberer();

            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(depart + (zoom - depart) * 7 / 8).Within(1e-9));
            banc.Camera.Avancer(300);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(zoom));
        }

        // Mille kilomètres au nord, où un degré de latitude ne vaut plus le même nombre de mètres.
        [Test]
        public void Recentrer_glisse_en_ligne_droite_sur_la_carte()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.PointSuivi = new PointDeCarte(60, 10);
            var (est, nord) = banc.DepuisLeCentre(banc.Camera.PointSuivi);

            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);

            var (resteEst, resteNord) = banc.DepuisLeCentre(banc.Camera.PointSuivi);
            Assert.That(resteEst, Is.EqualTo(est / 8).Within(0.01));
            Assert.That(resteNord, Is.EqualTo(nord / 8).Within(0.01));
        }

        [TestCase(170, 21.25)]
        [TestCase(-170, -21.25)]
        public void Recentrer_tourne_par_le_plus_court_chemin(double depart, double aMiDuree)
        {
            var banc = new BancDeCamera();
            banc.Tourner(depart);

            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            banc.VerifierLOrientation(aMiDuree);
            banc.Camera.Avancer(300);

            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
        }

        [Test]
        public void Recentrer_vise_le_point_la_ou_il_est_rendu()
        {
            var banc = LibreEtTournee(80);
            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            var vue = banc.Camera.Vue;

            banc.Camera.PointSuivi = BancDeCamera.Bastille;
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            banc.Camera.Avancer(300);
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Bastille));
            banc.Camera.PointSuivi = BancDeCamera.Republique;

            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Republique));
        }

        [Test]
        public void Recentrer_oublie_les_doigts_poses()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Bouger(0, 100, 0);

            banc.Camera.Recentrer();
            banc.Camera.Bouger(0, 200, 0);
            Assert.That(banc.Camera.EnRetour, Is.True);
            banc.Camera.Avancer(600);
            banc.Camera.Bouger(0, 300, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, 16, 0)));
        }

        [Test]
        public void Animations_coupees_Recentrer_saute_au_point()
        {
            var banc = LibreEtTournee(80, zoom: 12);
            banc.DureeDuRetourMs = 0;
            banc.Changements = 0;

            banc.Camera.Recentrer();

            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, 16, 0)));
            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        [Test]
        public void Recentrer_une_camera_deja_en_place_ne_dit_que_le_debut_et_la_fin_du_retour()
        {
            var banc = new BancDeCamera();

            banc.Camera.Recentrer();
            Assert.That(banc.Changements, Is.EqualTo(1));
            banc.Camera.Avancer(300);
            Assert.That(banc.Changements, Is.EqualTo(1));
            banc.Camera.Avancer(300);

            Assert.That(banc.Changements, Is.EqualTo(2));
        }

        [Test]
        public void Recentrer_vers_un_point_hors_du_carre_de_Mercator_finit_sur_son_bord()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.PointSuivi = new PointDeCarte(90, 190);

            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            var (est, nord) = banc.DepuisLeCentre(new PointDeCarte(0, 0));
            Assert.That(-est, Is.InRange(17e6, 20037508.35), "aux 7/8 du chemin");
            Assert.That(-nord, Is.InRange(17e6, 20037508.35), "aux 7/8 du chemin");
            banc.Camera.Avancer(300);

            Assert.That(banc.Camera.Vue.Centre.Latitude, Is.EqualTo(85.0511287798).Within(1e-9));
            Assert.That(banc.Camera.Vue.Centre.Longitude, Is.EqualTo(180));
        }

        // ─── Le nord repris de lui-même ───

        [TestCase(6.9)]
        [TestCase(-6.9)]
        public void Sous_7_degres_la_carte_revient_au_nord_seule(double orientation)
        {
            var banc = new BancDeCamera(zoom: 12);

            banc.Tourner(orientation);
            var zoom = banc.Camera.Vue.Zoom;
            Assert.That(banc.Camera.EnRetour, Is.True);
            Assert.That(banc.Camera.RecentrerVisible, Is.False);
            banc.Camera.Avancer(300);
            banc.VerifierLOrientation(orientation / 8);
            banc.Camera.Avancer(300);

            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, zoom, 0)));
        }

        // En libre, ni l'état ni « Recentrer » ne changent quand il part.
        [Test]
        public void Le_retour_au_nord_se_signale_a_son_depart()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.PoserDeuxDoigts();
            banc.BougerLeSecond(11);
            banc.BougerLeSecond(16);
            banc.Camera.Lever(1);
            banc.Changements = 0;

            banc.Camera.Lever(0);

            Assert.That((banc.Camera.EnRetour, banc.Changements), Is.EqualTo((true, 1)));
        }

        [TestCase(7)]
        [TestCase(-7)]
        [TestCase(170)]
        public void A_7_degres_la_carte_reste_tournee(double orientation)
        {
            var banc = new BancDeCamera();

            banc.Tourner(orientation);
            banc.Camera.Avancer(600);

            banc.VerifierLOrientation(orientation);
            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
        }

        [Test]
        public void Nord_en_haut_un_doigt_leve_ne_lance_aucun_retour()
        {
            var banc = new BancDeCamera();

            banc.Liberer();

            Assert.That(banc.Camera.EnRetour, Is.False);
        }

        [Test]
        public void Le_retour_au_nord_laisse_la_camera_libre_ou_elle_est()
        {
            var banc = LibreEtTournee(5);
            var centre = banc.Camera.Vue.Centre;

            banc.Camera.Avancer(300);
            banc.Camera.PointSuivi = BancDeCamera.Bastille;
            banc.Camera.Avancer(300);

            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(centre));
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
        }

        [Test]
        public void Le_retour_au_nord_n_arrete_pas_le_suivi()
        {
            var banc = new BancDeCamera();
            banc.Tourner(5);
            banc.Camera.Avancer(300);

            banc.Camera.PointSuivi = BancDeCamera.Bastille;

            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Bastille));
            banc.Camera.Avancer(300);
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Bastille));
            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
        }

        [Test]
        public void Le_retour_au_nord_attend_le_dernier_doigt()
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();
            banc.BougerLeSecond(10);
            banc.BougerLeSecond(15);

            banc.Camera.Lever(0);
            Assert.That(banc.Camera.EnRetour, Is.False);
            banc.Camera.Lever(1);

            Assert.That(banc.Camera.EnRetour, Is.True);
        }

        // Une durée par retour : les animations se coupent entre les deux.
        [Test]
        public void La_duree_se_relit_a_chaque_retour()
        {
            var banc = new BancDeCamera();
            banc.Tourner(5);
            banc.Camera.Avancer(600);
            banc.DureeDuRetourMs = 0;

            banc.Tourner(5);

            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
        }

        // ─── Un doigt interrompt le retour ───

        [Test]
        public void Un_doigt_rend_la_camera_libre_la_ou_le_retour_l_a_menee()
        {
            var banc = LibreEtTournee(80);
            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            var vue = banc.Camera.Vue;
            var sol = banc.SolSous(20, 30);

            banc.Camera.Poser(0, 20, 30);
            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            banc.Camera.Bouger(0, 25, 30);

            banc.VerifierSousLeDoigt(sol, 25, 30);
        }

        [Test]
        public void Un_doigt_rend_la_camera_au_suivi_quand_elle_n_etait_que_tournee()
        {
            var banc = new BancDeCamera();
            banc.Tourner(80);
            banc.Camera.Recentrer();
            banc.Camera.PointSuivi = BancDeCamera.Bastille;
            banc.Camera.Avancer(300);

            banc.Camera.Poser(0, 0, 0);

            Assert.That(banc.Camera.EnRetour, Is.False);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Bastille));
            banc.VerifierLOrientation(10);
        }

        [Test]
        public void Un_doigt_arrete_le_retour_au_nord_qui_reprend_a_sa_levee()
        {
            var banc = new BancDeCamera();
            banc.Tourner(6);
            banc.Camera.Avancer(300);

            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Avancer(300);
            banc.VerifierLOrientation(0.75);
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
            banc.Camera.Lever(0);
            banc.Camera.Avancer(600);

            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
        }

        // Un second tap ne relance rien, et n'oublie pas que la caméra était libre.
        [Test]
        public void Recentrer_deux_fois_vaut_une_fois()
        {
            var banc = LibreEtTournee(80);
            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);

            banc.Camera.Recentrer();
            banc.Camera.Avancer(299);
            banc.Camera.Poser(0, 0, 0);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));

            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            banc.Camera.Recentrer();
            banc.Camera.Avancer(300);
            Assert.That(banc.Camera.EnRetour, Is.False);
        }

        [Test]
        public void Recentrer_prend_la_suite_d_un_retour_au_nord()
        {
            var banc = LibreEtTournee(5);
            banc.Camera.Avancer(300);

            banc.Camera.Recentrer();
            banc.Camera.Avancer(600);

            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, banc.Camera.Vue.Zoom, 0)));
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        static BancDeCamera LibreEtTournee(double orientation, double zoom = 16)
        {
            var banc = new BancDeCamera(zoom);
            banc.Liberer();
            banc.Glisser(0, 0, 100, 150);
            banc.Tourner(orientation);
            return banc;
        }
    }
}
