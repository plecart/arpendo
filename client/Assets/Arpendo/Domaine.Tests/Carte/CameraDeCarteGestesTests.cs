using System;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Les gestes sur la carte (spec UX §7.2) : un doigt la libère et la déplace, deux doigts la
    /// zooment et la tournent sans la libérer. Les positions sont en dp depuis le centre de la vue, y
    /// vers le bas. NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class CameraDeCarteGestesTests
    {
        // ─── Un doigt ───

        [TestCase(23.9, 0)]
        [TestCase(0, -23.9)]
        [TestCase(-14.34, 19.12)]
        public void Sous_24_dp_un_doigt_ne_change_rien(double x, double y)
        {
            var banc = new BancDeCamera();
            var vue = banc.Camera.Vue;

            banc.Glisser(50, 100, 50 + x, 100 + y);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            Assert.That(banc.Changements, Is.Zero);
        }

        [TestCase(24, 0)]
        [TestCase(-24, 0)]
        [TestCase(0, 24)]
        [TestCase(0, -24)]
        [TestCase(14.4, 19.2)]
        public void A_24_dp_un_doigt_libere_la_camera_sans_que_la_vue_bouge(double x, double y)
        {
            var banc = new BancDeCamera();
            var vue = banc.Camera.Vue;

            banc.Glisser(0, 0, x, y);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.RecentrerVisible, Is.True);
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        // Le seuil se compte depuis la pose, pas d'un mouvement à l'autre.
        [Test]
        public void Un_glissement_lent_libere_aussi()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, 0, 0);

            banc.Camera.Bouger(0, 12, 0);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            banc.Camera.Bouger(0, 24, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
        }

        [Test]
        public void Le_seuil_passe_le_sol_reste_sous_le_doigt()
        {
            var banc = new BancDeCamera();
            var sol = banc.AuSol(120, -80);
            var (x, y) = banc.AEcran(sol);
            banc.Camera.Poser(0, x, y - 30);
            banc.Camera.Bouger(0, x, y);

            banc.Camera.Bouger(0, -100, 250);

            banc.VerifierSousLeDoigt(sol, -100, 250);
        }

        // Les coins de l'écran, le haut compris, où un dp couvre le plus de sol.
        [TestCase(0, -180, 399)]
        [TestCase(0, 180, -399)]
        [TestCase(40, -170, -390)]
        [TestCase(-135, 90, 300)]
        [TestCase(180, 10, -200)]
        public void En_libre_le_sol_reste_sous_le_doigt_des_la_pose(double orientation, double versX, double versY)
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Tourner(orientation);
            var sol = banc.AuSol(-60, 90);
            var (x, y) = banc.AEcran(sol);
            banc.Camera.Poser(0, x, y);

            banc.Camera.Bouger(0, x + 1, y);
            banc.VerifierSousLeDoigt(sol, x + 1, y);
            banc.Camera.Bouger(0, versX, versY);

            banc.VerifierSousLeDoigt(sol, versX, versY);
        }

        // Sans formule de projection : à 60° d'inclinaison et de champ, le bord bas de l'écran regarde le
        // pied de la caméra, à D·cos 60° derrière le centre ; le bord haut regarde à 30° sous l'horizon, et
        // le triangle isocèle le met à D devant ; le point à une demi-hauteur à droite du centre est à 30° de
        // l'axe, donc à D·tan 30°.
        [TestCase(0, 400, 0, -0.5)]
        [TestCase(0, -400, 0, 1)]
        [TestCase(400, 0, 0.577350269189626, 0)]
        [TestCase(-400, 0, -0.577350269189626, 0)]
        public void Un_point_de_l_ecran_vise_le_sol_attendu(double x, double y, double est, double nord)
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            var sol = banc.AuSol(est * banc.Camera.Distance, nord * banc.Camera.Distance);

            banc.Glisser(x, y, 0, 0);

            banc.VerifierLeCentre(sol);
        }

        // Le même doigt couvre deux fois moins de l'écran dans une vue deux fois plus haute.
        [Test]
        public void La_hauteur_de_la_vue_change_ce_que_vise_un_doigt()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            var vue = banc.Camera.Vue;
            banc.Camera.Hauteur = 1600;
            var sol = banc.AuSol(0, -0.5 * banc.Camera.Distance);

            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            banc.Glisser(0, 800, 0, 0);

            banc.VerifierLeCentre(sol);
        }

        // Le système peut redonner la même position ; l'arrondi du calcul n'est pas un mouvement.
        [Test]
        public void Un_doigt_immobile_ne_leve_rien()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.Poser(0, 17, 31);
            banc.Changements = 0;

            banc.Camera.Bouger(0, 17, 31);
            Assert.That(banc.Changements, Is.Zero);
            banc.Camera.Bouger(0, -53, 210);
            banc.Camera.Bouger(0, -53, 210);

            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        [Test]
        public void Un_glissement_au_bord_de_la_carte_s_y_arrete()
        {
            var banc = new BancDeCamera(zoom: 6);
            banc.Camera.PointSuivi = new PointDeCarte(85, 179.9);
            banc.Liberer();

            banc.Glisser(180, -390, -180, 390);

            Assert.That(banc.Camera.Vue.Centre.Longitude, Is.EqualTo(180));
            Assert.That(banc.Camera.Vue.Centre.Latitude, Is.EqualTo(85.0511287798).Within(1e-9));
        }

        [Test]
        public void En_libre_la_vue_ne_suit_plus_le_point()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            var vue = banc.Camera.Vue;
            banc.Changements = 0;

            banc.Camera.PointSuivi = BancDeCamera.Bastille;

            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        // ─── Un doigt qui a déjà glissé ───

        // Ce qui précède un tel doigt, le 5, seul sur la carte à sa pose.
        static readonly Dictionary<string, Action<BancDeCamera>> AvantUnDoigtSeul = new Dictionary<string, Action<BancDeCamera>>
        {
            ["en suivi"] = _ => { },
            ["en suivi, carte tournée"] = banc => banc.Tourner(80),
            ["en libre"] = banc => banc.Liberer(),
            ["sa levée perdue"] = banc => banc.Camera.Poser(5, 100, 100),
            ["pendant « Recentrer », depuis le libre"] = banc =>
            {
                banc.Liberer();
                banc.Glisser(0, 0, 100, 150);
                banc.Camera.Recentrer();
                banc.Camera.Avancer(300);
            },
            ["pendant « Recentrer », depuis le suivi"] = banc =>
            {
                banc.Tourner(80);
                banc.Camera.Recentrer();
                banc.Camera.Avancer(300);
            },
            ["pendant le retour au nord"] = banc =>
            {
                banc.Tourner(6);
                banc.Camera.Avancer(300);
            },
        };

        static IEnumerable<string> NomsDAvantUnDoigtSeul => AvantUnDoigtSeul.Keys;

        [Test]
        public void Seul_un_doigt_qui_a_deja_glisse_tient_la_carte_des_sa_pose([ValueSource(nameof(NomsDAvantUnDoigtSeul))] string avant)
        {
            var banc = new BancDeCamera();
            AvantUnDoigtSeul[avant](banc);
            var vue = banc.Camera.Vue;
            var sol = banc.SolSous(20, 30);

            banc.Camera.PoserEnGlissant(5, 20, 30);
            Assert.That((banc.Camera.Etat, banc.Camera.EnRetour, banc.Camera.RecentrerVisible), Is.EqualTo((EtatDeCamera.Libre, false, true)));
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue), "sans rattraper son chemin");
            banc.Camera.Bouger(5, 21, 30);

            banc.VerifierSousLeDoigt(sol, 21, 30);
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void Un_doigt_qui_a_deja_glisse_ne_signale_que_ce_qu_il_change(bool libre, int changements)
        {
            var banc = new BancDeCamera();
            if (libre)
                banc.Liberer();
            banc.Changements = 0;

            banc.Camera.PoserEnGlissant(5, 20, 30);

            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Un_doigt_qui_a_deja_glisse_en_rejoint_un_autre_pour_pincer_sans_changer_l_etat(bool libre)
        {
            var banc = new BancDeCamera();
            if (libre)
                banc.Liberer();
            var etat = banc.Camera.Etat;
            var vue = banc.Camera.Vue;
            banc.Camera.Poser(0, 0, 0);
            banc.Changements = 0;

            banc.Camera.PoserEnGlissant(5, 100, 0);
            Assert.That((banc.Camera.Etat, banc.Camera.Vue, banc.Changements), Is.EqualTo((etat, vue, 0)));
            banc.Camera.Bouger(5, 200, 0);
            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(17).Within(1e-6));
            Assert.That(banc.Camera.Etat, Is.EqualTo(etat));

            // Resté seul, il repart d'une origine neuve, comme un autre.
            banc.Camera.Lever(0);
            banc.Camera.Bouger(5, 223.9, 0);
            Assert.That(banc.Camera.Etat, Is.EqualTo(etat));
        }

        // ─── Deux doigts : le zoom ───

        [TestCase(200, 17)]
        [TestCase(50, 15)]
        [TestCase(141.4213562, 16.5)]
        public void Le_zoom_suit_l_ecart_des_doigts(double ecart, double zoom)
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();

            banc.Camera.Bouger(1, ecart, 0);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(zoom).Within(1e-6));
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.RecentrerVisible, Is.False);
            Assert.That(banc.Camera.Inclinaison, Is.EqualTo(60));
        }

        // Les doigts vont trois niveaux trop loin, puis reviennent d'un : la butée ne se rattrape pas.
        [TestCase(17, 1600, 18, 800, 17)]
        [TestCase(7, 6.25, 6, 12.5, 7)]
        public void Le_zoom_bute_puis_revient_aussitot(
            double depart, double ecart, double butee, double retour, double zoom)
        {
            var banc = new BancDeCamera(depart);
            banc.PoserDeuxDoigts();

            banc.Camera.Bouger(1, ecart, 0);
            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(butee));
            banc.Camera.Bouger(1, retour, 0);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(zoom).Within(1e-6));
        }

        [Test]
        public void Des_doigts_confondus_comptent_un_ecart_de_1_dp()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, 10, 10);
            banc.Camera.Poser(1, 10, 10);

            banc.Camera.Bouger(1, 12, 10);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(17).Within(1e-6));
        }

        // ─── Deux doigts : la rotation ───

        [TestCase(9.9)]
        [TestCase(-9.9)]
        public void Sous_10_degres_la_carte_ne_tourne_pas(double degres)
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();

            banc.BougerLeSecond(degres);
            banc.BougerLeSecond(degres / 2);

            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
        }

        [TestCase(10, 15, -5)]
        [TestCase(-10, -15, 5)]
        [TestCase(10, 0, 10)]
        [TestCase(9.9, 15, 0)]
        public void A_10_degres_la_carte_tourne_a_partir_de_la(double seuil, double degres, double orientation)
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();

            banc.BougerLeSecond(seuil);
            Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
            banc.BougerLeSecond(degres);

            banc.VerifierLOrientation(orientation);
            Assert.That(banc.Camera.RecentrerVisible, Is.EqualTo(orientation != 0));
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        [Test]
        public void Le_seuil_de_rotation_se_cumule_d_un_mouvement_a_l_autre()
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();

            banc.BougerLeSecond(4);
            banc.BougerLeSecond(8);
            banc.BougerLeSecond(12);
            banc.BougerLeSecond(16);

            banc.VerifierLOrientation(-4);
        }

        // L'angle entre les doigts passe de 180 à -180° : ni un tour de carte, ni un seuil passé.
        [TestCase(175, 183, 190, 0)]
        [TestCase(170, 185, 200, -15)]
        [TestCase(-170, -185, -200, 15)]
        public void L_angle_entre_les_doigts_passe_180_degres_sans_saut(
            double pose, double puis, double degres, double orientation)
        {
            var banc = new BancDeCamera();
            var (x, y) = BancDeCamera.SurLeCercle(pose);
            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Poser(1, x, y);

            banc.BougerLeSecond(puis);
            banc.BougerLeSecond(degres);

            banc.VerifierLOrientation(orientation);
        }

        [Test]
        public void L_orientation_reste_entre_moins_180_exclu_et_180()
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();
            banc.Camera.Bouger(1, 0, 100);
            banc.Camera.Bouger(1, -100, 0);

            banc.Camera.Bouger(1, 0, -100);
            Assert.That(banc.Camera.Vue.Orientation, Is.EqualTo(180));
            banc.Camera.Bouger(1, 100, 0);

            Assert.That(banc.Camera.Vue.Orientation, Is.EqualTo(90));
        }

        // ─── Deux doigts : le centre ───

        [Test]
        public void En_suivi_100_dp_de_deplacement_parasite_laissent_la_camera_suivie()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, -50, 0);
            banc.Camera.Poser(1, 50, 0);

            banc.Camera.Bouger(0, -50, 100);
            banc.Camera.Bouger(1, 50, 100);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Republique));
        }

        // Déplacés l'un après l'autre, les doigts passeraient par un angle et un écart que l'écran n'a jamais vus :
        // assez pour franchir le seuil de rotation, ou buter à un zoom.
        [TestCase(16, 100, 18)]
        [TestCase(16, 40, 8)]
        [TestCase(16, 150, 100)]
        [TestCase(17.8, 150, 60)]
        [TestCase(6.1, 150, 60)]
        public void Deux_doigts_qui_glissent_ensemble_dans_la_meme_image_ne_zooment_ni_ne_tournent(double zoom, double ecart, double pas)
        {
            foreach (var (x, y) in new[] { (0d, pas), (0d, -pas), (pas, 0d), (-pas, 0d) })
            {
                var banc = new BancDeCamera(zoom);
                banc.Camera.Poser(0, 0, 0);
                banc.Camera.Poser(1, ecart, 0);

                banc.Camera.Bouger(new[] { (0, x, y), (1, ecart + x, y) });

                Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(zoom).Within(1e-9));
                Assert.That(banc.Camera.Vue.Orientation, Is.Zero);
                Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            }
        }

        [Test]
        public void Une_place_non_finie_parmi_celles_d_une_image_n_en_bouge_aucune()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.Poser(0, 0, 0);
            var avant = banc.Camera.Vue;

            Assert.Throws<ArgumentOutOfRangeException>(() => banc.Camera.Bouger(new[] { (0, 50d, 0d), (1, double.NaN, 0d) }));
            banc.Camera.Bouger(0, 0, 0);

            Assert.That(banc.Camera.Vue, Is.EqualTo(avant));
        }

        [Test]
        public void En_suivi_la_carte_zoome_et_tourne_autour_du_point_qui_avance()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, 50, 200);
            banc.Camera.Poser(1, 150, 200);

            banc.Camera.Bouger(1, 50, 300);
            banc.Camera.PointSuivi = BancDeCamera.Bastille;
            banc.Camera.Bouger(1, -150, 200);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(17).Within(1e-6));
            banc.VerifierLOrientation(-90);
            Assert.That(banc.Camera.Vue.Centre, Is.EqualTo(BancDeCamera.Bastille));
        }

        // Le sol sous le milieu des doigts, carte droite ou déjà tournée, quand ils s'écartent, tournent
        // et glissent à la fois ; puis sous le doigt qui reste.
        [TestCase(0)]
        [TestCase(75)]
        public void En_libre_le_sol_reste_sous_les_doigts_a_deux_puis_a_un(double orientation)
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Tourner(orientation);
            var sol = banc.AuSol(150, -100);
            var (x, y) = banc.AEcran(sol);
            banc.Camera.Poser(0, x - 60, y);
            banc.Camera.Poser(1, x + 60, y);

            banc.Camera.Bouger(1, x + 60, y + 80);
            banc.Camera.Bouger(0, -120, -100);
            banc.Camera.Bouger(1, 40, 60);
            Assert.That(banc.Camera.Vue.Orientation, Is.Not.EqualTo(orientation).Within(5));
            Assert.That(banc.Camera.Vue.Zoom, Is.Not.EqualTo(16).Within(0.1));
            banc.VerifierSousLeDoigt(sol, -40, -20);

            var vue = banc.Camera.Vue;
            var solDuReste = banc.SolSous(40, 60);
            banc.Camera.Lever(0);
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            banc.Camera.Bouger(1, -90, 200);

            banc.VerifierSousLeDoigt(solDuReste, -90, 200);
        }

        // ─── Le nombre de doigts ───

        [Test]
        public void Un_doigt_de_plus_puis_de_moins_repart_d_une_origine_neuve()
        {
            var banc = new BancDeCamera();
            var vue = banc.Camera.Vue;
            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Bouger(0, 20, 0);
            banc.Camera.Poser(1, 100, 0);
            banc.Camera.Lever(1);

            banc.Camera.Bouger(0, 43.9, 0);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            banc.Camera.Bouger(0, 44, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
        }

        [Test]
        public void Un_troisieme_doigt_ne_compte_que_si_l_un_des_deux_premiers_se_leve()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.PoserDeuxDoigts();
            banc.Camera.Poser(2, 0, 200);
            var vue = banc.Camera.Vue;

            banc.Camera.Bouger(2, 100, 100);
            banc.Camera.Lever(0);
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            banc.Camera.Bouger(2, 100, 200);

            Assert.That(banc.Camera.Vue.Zoom, Is.EqualTo(17).Within(1e-6));
        }

        [Test]
        public void Un_doigt_inconnu_est_ignore()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            var vue = banc.Camera.Vue;
            banc.Changements = 0;

            banc.Camera.Bouger(7, 100, 100);
            banc.Camera.Lever(7);
            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Lever(0);
            banc.Camera.Bouger(0, 100, 100);

            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
            Assert.That(banc.Changements, Is.Zero);
        }

        // Un doigt reposé sans avoir été levé — le système a perdu sa levée — repart de sa nouvelle place.
        [Test]
        public void Un_doigt_repose_ne_compte_qu_une_fois()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, 0, 0);
            banc.Camera.Poser(0, 100, 0);

            banc.Camera.Bouger(0, 110, 0);
            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            banc.Camera.Bouger(0, 124, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
        }
    }
}
