using System;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// La caméra hors des gestes et des retours : son départ, le point suivi, ses bornes. NUnit 3.5
    /// (ADR client-03, décision 2).
    /// </summary>
    public class CameraDeCarteTests
    {
        const double Demie = 20037508.34;

        /// <summary>Le coin du carré de Mercator : la latitude y vaut atan(sinh π).</summary>
        static readonly PointDeCarte BordNordOuest = new PointDeCarte(Math.Atan(Math.Sinh(Math.PI)) * (180 / Math.PI), -180);

        // ─── Le départ ───

        [Test]
        public void Au_depart_la_camera_suit_le_point_nord_en_haut()
        {
            var camera = new CameraDeCarte(BancDeCamera.Republique, 15, 60, () => 600);

            Assert.That(camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, 15, 0)));
            Assert.That(camera.PointSuivi, Is.EqualTo(BancDeCamera.Republique));
            Assert.That(camera.Inclinaison, Is.EqualTo(60));
            Assert.That(camera.Hauteur, Is.EqualTo(800));
            Assert.That(camera.RecentrerVisible, Is.False);
            Assert.That(camera.EnRetour, Is.False);
        }

        [TestCase(5.9, 6)]
        [TestCase(6, 6)]
        [TestCase(18, 18)]
        [TestCase(18.1, 18)]
        public void Le_zoom_de_depart_est_ramene_dans_ses_bornes(double demande, double zoom) =>
            Assert.That(new BancDeCamera(demande).Camera.Vue.Zoom, Is.EqualTo(zoom));

        [TestCase(30)]
        [TestCase(90.1)]
        public void Une_inclinaison_qui_montrerait_l_horizon_est_refusee(double inclinaison) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new BancDeCamera(inclinaison: inclinaison));

        [Test]
        public void Une_duree_absente_est_refusee() =>
            Assert.Throws<ArgumentNullException>(() => new CameraDeCarte(BancDeCamera.Republique, 16, 60, null));

        [TestCase(0)]
        [TestCase(-1)]
        public void Une_hauteur_sans_mesure_est_refusee(double hauteur) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new BancDeCamera().Camera.Hauteur = hauteur);

        // Deux tours de terre au zoom 0, moitié moins à chaque zoom.
        [TestCase(6, 1252344.27)]
        [TestCase(16, 1222.99)]
        [TestCase(18, 305.75)]
        public void La_distance_suit_le_zoom(double zoom, double distance) =>
            Assert.That(new BancDeCamera(zoom).Camera.Distance, Is.EqualTo(distance).Within(0.01));

        [Test]
        public void Au_depart_aussi_le_centre_reste_dans_le_carre_de_Mercator() =>
            Assert.That(new CameraDeCarte(new PointDeCarte(90, -190), 16, 60, () => 600).Vue.Centre, Is.EqualTo(BordNordOuest));

        // ─── Le point suivi ───

        [Test]
        public void En_suivi_la_vue_se_centre_sur_le_point()
        {
            var banc = new BancDeCamera();

            banc.Camera.PointSuivi = BancDeCamera.Bastille;

            Assert.That(banc.Camera.PointSuivi, Is.EqualTo(BancDeCamera.Bastille));
            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Bastille, 16, 0)));
            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        [Test]
        public void Un_point_inchange_ne_leve_rien()
        {
            var banc = new BancDeCamera();

            banc.Camera.PointSuivi = BancDeCamera.Republique;

            Assert.That(banc.Changements, Is.Zero);
        }

        [TestCase(90, 180, Demie, Demie)]
        [TestCase(-90, -180, -Demie, -Demie)]
        [TestCase(89, 0, 0, Demie)]
        [TestCase(-89, 0, 0, -Demie)]
        [TestCase(0, 190, Demie, 0)]
        [TestCase(0, -190, -Demie, 0)]
        public void Le_centre_reste_dans_le_carre_de_Mercator(double latitude, double longitude, double est, double nord)
        {
            var banc = new BancDeCamera();

            banc.Camera.PointSuivi = new PointDeCarte(latitude, longitude);

            var (versEst, versNord) = banc.DepuisLeCentre(new PointDeCarte(0, 0));
            Assert.That(-versEst, Is.EqualTo(est).Within(0.1));
            Assert.That(-versNord, Is.EqualTo(nord).Within(0.1));
        }

        [Test]
        public void Le_point_suivi_est_au_centre_en_suivi_et_la_ou_le_doigt_l_a_laisse_en_libre()
        {
            var banc = new BancDeCamera();
            Assert.That(banc.Camera.PointSuiviDepuisLeCentre, Is.EqualTo((0.0, 0.0)));

            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Bouger(0, 80, -120);
            banc.Camera.Bouger(0, 160, -300);
            banc.Camera.PointSuivi = BancDeCamera.Bastille;

            var (est, nord) = banc.DepuisLeCentre(BancDeCamera.Bastille);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.PointSuiviDepuisLeCentre.Est, Is.EqualTo(est).Within(1e-3));
            Assert.That(banc.Camera.PointSuiviDepuisLeCentre.Nord, Is.EqualTo(nord).Within(1e-3));
        }

        // Un degré de longitude fait 111 319,49 m Mercator ; le pôle est ramené au bord du carré.
        [Test]
        public void Le_point_suivi_se_rejoint_par_dela_l_antimeridien_et_dans_le_carre_de_Mercator()
        {
            var banc = new BancDeCamera();
            banc.Camera.PointSuivi = new PointDeCarte(0, 179.5);
            banc.Camera.PoserEnGlissant(0, 0, 0);

            banc.Camera.PointSuivi = new PointDeCarte(90, -179.5);

            Assert.That(banc.Camera.PointSuiviDepuisLeCentre.Est, Is.EqualTo(111319.49).Within(0.01));
            Assert.That(banc.Camera.PointSuiviDepuisLeCentre.Nord, Is.EqualTo(Demie).Within(0.01));
        }

        // ─── Le temps qui passe ───

        [TestCase(EtatDeCamera.Suivi)]
        [TestCase(EtatDeCamera.Libre)]
        public void Une_heure_sans_geste_ne_change_rien(EtatDeCamera etat)
        {
            var banc = new BancDeCamera();
            if (etat == EtatDeCamera.Libre)
                banc.Liberer();
            var vue = banc.Camera.Vue;
            banc.Changements = 0;

            banc.Camera.Avancer(3600 * 1000);

            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            Assert.That(banc.Camera.Etat, Is.EqualTo(etat));
            Assert.That(banc.Changements, Is.Zero);
        }
    }
}
