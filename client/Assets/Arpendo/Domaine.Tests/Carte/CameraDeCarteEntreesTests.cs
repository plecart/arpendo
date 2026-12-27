using System;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Ce que la caméra refuse, ou ne reçoit pas : un nombre qui n'en est pas un, une durée illisible, une
    /// levée perdue. NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class CameraDeCarteEntreesTests
    {
        // ─── Les nombres ───

        // Chaque nombre que la caméra reçoit, un doigt posé.
        static readonly Dictionary<string, Action<BancDeCamera, double>> Nombres = new Dictionary<string, Action<BancDeCamera, double>>
        {
            ["latitude"] = (_, valeur) => new PointDeCarte(valeur, 0),
            ["longitude"] = (_, valeur) => new PointDeCarte(0, valeur),
            ["zoom de départ"] = (_, valeur) => new BancDeCamera(zoom: valeur),
            ["inclinaison"] = (_, valeur) => new BancDeCamera(inclinaison: valeur),
            ["hauteur"] = (banc, valeur) => banc.Camera.Hauteur = valeur,
            ["x d'un doigt posé"] = (banc, valeur) => banc.Camera.Poser(1, valeur, 0),
            ["y d'un doigt posé"] = (banc, valeur) => banc.Camera.Poser(1, 0, valeur),
            ["x d'un doigt qui glisse déjà"] = (banc, valeur) => banc.Camera.PoserEnGlissant(1, valeur, 0),
            ["y d'un doigt qui glisse déjà"] = (banc, valeur) => banc.Camera.PoserEnGlissant(1, 0, valeur),
            ["x d'un doigt bougé"] = (banc, valeur) => banc.Camera.Bouger(0, valeur, 0),
            ["y d'un doigt bougé"] = (banc, valeur) => banc.Camera.Bouger(0, 0, valeur),
            ["temps passé"] = (banc, valeur) => banc.Camera.Avancer(valeur),
        };

        static IEnumerable<string> NomsDesNombres => Nombres.Keys;

        [Test]
        public void Un_nombre_qui_n_est_pas_fini_est_refuse_et_la_camera_ne_change_pas(
            [ValueSource(nameof(NomsDesNombres))] string nombre,
            [Values(double.NaN, double.PositiveInfinity, double.NegativeInfinity)] double valeur)
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(0, 0, 0);
            var vue = banc.Camera.Vue;

            Assert.Throws<ArgumentOutOfRangeException>(() => Nombres[nombre](banc, valeur));
            Assert.That((banc.Camera.Vue, banc.Changements), Is.EqualTo((vue, 0)));
            banc.Camera.Bouger(0, 24, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre), "le geste en cours continue");
            Assert.That(banc.Camera.Vue, Is.EqualTo(vue));
        }

        [Test]
        public void Un_temps_negatif_est_refuse()
        {
            var camera = new BancDeCamera().Camera;

            Assert.Throws<ArgumentOutOfRangeException>(() => camera.Avancer(-0.1));
            Assert.DoesNotThrow(() => camera.Avancer(0));
        }

        // ─── La durée d'un retour ───

        [Test]
        public void Une_duree_illisible_laisse_Recentrer_sans_effet()
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.Camera.Poser(0, 0, 0);
            banc.DureeIllisible = true;
            banc.Changements = 0;

            Assert.Throws<InvalidOperationException>(() => banc.Camera.Recentrer());

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That((banc.Camera.EnRetour, banc.Changements), Is.EqualTo((false, 0)));
            var sol = banc.Camera.Vue.Centre;
            banc.Camera.Bouger(0, 50, 0);
            banc.VerifierSousLeDoigt(sol, 50, 0);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Une_duree_illisible_laisse_la_derniere_levee_sans_effet(bool tous)
        {
            var banc = new BancDeCamera();
            banc.Liberer();
            banc.PoserDeuxDoigts();
            banc.BougerLeSecond(11);
            banc.BougerLeSecond(16);
            banc.Camera.Lever(1);
            banc.DureeIllisible = true;
            banc.Changements = 0;

            Assert.Throws<InvalidOperationException>(() => Lever(banc.Camera, tous));

            Assert.That((banc.Camera.EnRetour, banc.Changements), Is.EqualTo((false, 0)));
            var sol = banc.Camera.Vue.Centre;
            banc.Camera.Bouger(0, 50, 0);
            banc.VerifierSousLeDoigt(sol, 50, 0);
        }

        static void Lever(CameraDeCarte camera, bool tous)
        {
            if (tous)
                camera.LeverTous();
            else
                camera.Lever(0);
        }

        // ─── Les levées perdues ───

        [Test]
        public void Tous_les_doigts_leves_le_suivant_glisse_au_lieu_de_pincer()
        {
            var banc = new BancDeCamera();
            banc.Camera.Poser(1, 0, 0);
            banc.Camera.Poser(2, 100, 0);
            banc.Camera.Lever(1);

            banc.Camera.LeverTous();
            banc.Camera.Poser(3, 0, 0);
            banc.Camera.Bouger(3, 24, 0);

            Assert.That(banc.Camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
            Assert.That(banc.Camera.Vue, Is.EqualTo(new VueDeCarte(BancDeCamera.Republique, 16, 0)));
        }

        [TestCase(-6.9, true)]
        [TestCase(7, false)]
        public void Tous_les_doigts_leves_la_carte_revient_au_nord_comme_au_dernier(double orientation, bool retour)
        {
            var banc = new BancDeCamera();
            banc.PoserDeuxDoigts();
            var seuil = -11 * Math.Sign(orientation);
            banc.BougerLeSecond(seuil);
            banc.BougerLeSecond(seuil - orientation);
            banc.VerifierLOrientation(orientation);

            banc.Camera.LeverTous();

            Assert.That(banc.Camera.EnRetour, Is.EqualTo(retour));
        }

        [Test]
        public void Sans_doigt_LeverTous_laisse_le_retour_en_cours_finir()
        {
            var banc = new BancDeCamera();
            banc.Tourner(5);
            banc.Camera.Avancer(599);

            banc.Camera.LeverTous();
            banc.Camera.Avancer(1);

            Assert.That(banc.Camera.EnRetour, Is.False);
        }
    }
}
