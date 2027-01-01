using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// Les pixels du personnage (spec UX §3.4.1), deux par dp, les places comptées en dp depuis le point suivi : sa
    /// silhouette, ses deux liserés, son reflet, et ce qui passe derrière lui.
    /// </summary>
    public class RenduDuPersonnageTests : BancDeLaCarte
    {
        const int Moi = TuilesDEssai.Moi;
        const string Papier = "#FDFBF6", Encre = "#1A1D18";
        const float Hauteur = 83f, Rayon = Hauteur / 1.7f / 2f, Lisere = 0.03f * Hauteur;

        // Le centre du corps : à 0,09 plus une demie de sa hauteur au-dessus du sol.
        static readonly Vector2 Milieu = new Vector2(0f, 0.59f * Hauteur);

        CameraDeCarte _camera;
        Personnage _personnage;
        Color32[] _vue;

        // Un liseré de 2,5 dp ne contient sûrement un pixel entier qu'à deux par dp.
        protected override int PixelsParDp => 2;

        [TearDown]
        public void Retirer()
        {
            if (_personnage != null)
                Object.DestroyImmediate(_personnage.gameObject);
        }

        IEnumerator Ouvrir(int colorId, bool sombre = false)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            TeintesDesTuiles.Suivre(Calques);
            _camera = CameraDEssai.Creer();
            Ajouter<SuiviDeLaVue>().Suivre(_camera);
            _personnage = Personnage.Creer(_camera);
            _personnage.Teindre(colorId);
        }

        IEnumerator Regarder()
        {
            yield return Rendre();
            _vue = Image();
        }

        [UnityTest]
        public IEnumerator Sous_tout_angle_c_est_une_capsule_1_1_7_au_lisere_et_au_contour_continus([Values] bool sombre)
        {
            yield return Ouvrir(Moi, sombre);
            // Sur sa propre couleur, le pire des sols.
            Oeil.backgroundColor = Hexadecimale(PaletteDesJoueurs.Hexadecimale(Moi));
            _camera.Poser(0, -50, 0);
            _camera.Poser(1, 50, 0);

            for (var tour = 0; tour < 360; tour += 60)
            {
                var (x, y) = (50 * Mathf.Cos(tour * Mathf.Deg2Rad), 50 * Mathf.Sin(tour * Mathf.Deg2Rad));
                _camera.Bouger(new (int, double, double)[] { (0, -x, -y), (1, x, y) });
                yield return Regarder();

                var angle = $"à {_camera.Vue.Orientation}°";
                var (largeur, hauteur) = (Etendue(Vector2.right), Etendue(Vector2.up));
                Assert.That(hauteur / largeur, Is.EqualTo(1.7f).Within(0.05f), angle);
                Assert.That(hauteur, Is.EqualTo(Hauteur).Within(1f), angle);
                VerifierLesLiseres(angle);
            }
        }

        // Le corps s'y confond avec le sol : les deux liserés seuls l'en détachent.
        [UnityTest]
        public IEnumerator Sur_une_tuile_de_sa_propre_couleur_ses_deux_liseres_le_detachent([NUnit.Framework.Range(1, 10)] int colorId, [Values] bool sombre)
        {
            yield return Ouvrir(colorId, sombre);
            Oeil.backgroundColor = Hexadecimale(PaletteDesJoueurs.Hexadecimale(colorId));

            yield return Regarder();

            Attendre(Pixel(Milieu), Oeil.backgroundColor, "le corps, de la couleur du sol");
            VerifierLesLiseres($"couleur {colorId}");
        }

        [UnityTest]
        public IEnumerator Son_corps_a_la_couleur_du_joueur_un_flanc_droit_plus_sombre_et_un_reflet([Values(1, Moi, 10, 11)] int colorId, [Values] bool sombre)
        {
            yield return Ouvrir(colorId, sombre);

            yield return Regarder();

            var couleur = Hexadecimale(CouleursDesTuiles.Aplat(AplatDeTuile.Toit, PaletteDesJoueurs.Contient(colorId) ? colorId : (int?)null, sombre));
            Attendre(Pixel(Milieu), couleur, "le corps");
            Attendre(Pixel(Milieu + new Vector2(18f, 0f)), Color.Lerp(couleur, Hexadecimale(Encre), 0.3f), "le flanc", tolerance: 1);
            Attendre(Pixel(Milieu + new Vector2(-10f, 5f)), Hexadecimale(Papier), "le reflet");
            Attendre(Pixel(new Vector2(0f, -8f)), Color.Lerp(Oeil.backgroundColor, Hexadecimale(Encre), 0.18f), "le disque de contact", tolerance: 1);
        }

        // Un toit entre lui et la caméra, qui le cacherait s'il se dessinait à sa profondeur.
        [UnityTest]
        public IEnumerator Il_passe_devant_un_immeuble_plus_proche_que_lui([Values] bool sombre)
        {
            yield return Ouvrir(Moi, sombre);
            Poser(Matiere("Bâti"), Vector3.zero, new Vector3(0.4f, 0.1f, 0.6f));

            yield return Regarder();

            var toit = Hexadecimale(CouleursDuFond.Hexadecimale(SurfaceDuFond.ToitLibre, sombre));
            Attendre(Pixel(Milieu + new Vector2(50f, 0f)), toit, "le toit, à côté");
            Attendre(Pixel(Milieu), Hexadecimale(PaletteDesJoueurs.Hexadecimale(Moi)), "le corps");
        }

        Color32 Pixel(Vector2 place)
        {
            var (colonne, ligne) = ((PanneauDeRendu.Largeur / 2f + place.x) * PixelsParDp, (PanneauDeRendu.Hauteur / 2f + place.y) * PixelsParDp);
            return _vue[(int)ligne * PanneauDeRendu.Largeur * PixelsParDp + (int)colonne];
        }

        void VerifierLesLiseres(string cas)
        {
            foreach (var (point, normale) in Bord())
            {
                Attendre(Pixel(point + normale * Lisere / 2f), Hexadecimale(Encre), $"le liseré, {cas}, en {point}", tolerance: 1);
                Attendre(Pixel(point + normale * (Lisere + 0.9f * Lisere)), Hexadecimale(Papier), $"le contour, {cas}, en {point}", tolerance: 1);
            }
        }

        // La longueur du corps au travers de son centre, jusqu'au liseré, à un pixel près.
        float Etendue(Vector2 direction)
        {
            bool DansLeCorps(int pas) => ((Color)Pixel(Milieu + direction * pas / PixelsParDp)).maxColorComponent > 0.4f;
            return (Enumerable.Range(0, 100).TakeWhile(DansLeCorps).Count() + Enumerable.Range(1, 100).TakeWhile(pas => DansLeCorps(-pas)).Count()) / (float)PixelsParDp;
        }

        // Le tour de la capsule, un point tous les 5 degrés ou les 2 dp, avec sa normale.
        static IEnumerable<(Vector2 Point, Vector2 Normale)> Bord()
        {
            var demiAxe = Hauteur / 2f - Rayon;
            for (var degres = 0; degres < 360; degres += 5)
            {
                var normale = new Vector2(Mathf.Cos(degres * Mathf.Deg2Rad), Mathf.Sin(degres * Mathf.Deg2Rad));
                yield return (Milieu + new Vector2(0f, degres < 180 ? demiAxe : -demiAxe) + normale * Rayon, normale);
            }
            for (var hauteur = -demiAxe; hauteur < demiAxe; hauteur += 2f)
            {
                yield return (Milieu + new Vector2(Rayon, hauteur), Vector2.right);
                yield return (Milieu + new Vector2(-Rayon, hauteur), Vector2.left);
            }
        }
    }
}
