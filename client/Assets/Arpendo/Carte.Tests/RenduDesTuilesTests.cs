using System.Collections;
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
    /// Les pixels de la couche des tuiles (spec UX §3.3), sur des tuiles qui ont chacune une rue, un bâtiment et du sol.
    /// </summary>
    public class RenduDesTuilesTests : BancDeLaCarte
    {
        const int Moi = TuilesDEssai.Moi;

        // Depuis le centre d'une tuile, en unités du monde.
        static readonly Vector3 Sol = new Vector3(-0.04f, 0f, 0.02f);
        static readonly Vector3 Rue = new Vector3(0f, 0f, -0.04f);
        static readonly Vector3 Immeuble = new Vector3(0.03f, 0f, 0.02f);
        static readonly Vector3 TailleDeLImmeuble = new Vector3(0.03f, 0.015f, 0.03f);
        static readonly Vector3 ToitARas = new Vector3(0.006f, 0.0002f, 0.006f);

        CoucheDesTuiles _couche;
        double _maintenant;

        [UnityTest]
        public IEnumerator Chaque_surface_a_sa_couleur_dans_la_tuile_possedee_dans_celle_a_prendre_et_dans_la_libre([Values] bool sombre)
        {
            yield return OuvrirSurMaTuile(sombre);
            // Les six à prendre d'abord, puis la mienne.
            var mienne = Sommet(6, 0);
            var aPrendre = Enumerable.Range(0, 6).Select(tuile => Sommet(tuile, 0)).OrderBy(centre => Mathf.Abs(centre.x - mienne.x)).First();
            var libre = 2 * aPrendre - mienne;
            Batir(mienne, aPrendre, libre);
            // À 2 dp de deux côtés opposés, dans les 3,6 dp de mon bord : le sol, et un toit à ras du sol.
            var (auBord, toitAuBord) = (PresDuCote(0, mienne, 0.0036f), PresDuCote(3, mienne, 0.0036f));
            Poser(Matiere("Bâti"), toitAuBord, ToitARas);

            yield return Rendre();

            Attendre(Vu(auBord), Hexadecimale(CouleursDesTuiles.Bord(Moi, sombre)), "mon bord, au sol", tolerance: 0);
            Attendre(Vu(toitAuBord), Hexadecimale(MesAplats(sombre)[(int)AplatDeTuile.Toit]), "mon bord, sous un toit", tolerance: 0);

            string Fond(SurfaceDuFond surface) => CouleursDuFond.Hexadecimale(surface, sombre);
            var fond = new[] { Fond(SurfaceDuFond.Sol), Fond(SurfaceDuFond.Route), Fond(SurfaceDuFond.ToitLibre), Fond(SurfaceDuFond.Mur) };
            var (voile, opacite) = CouleursDesTuiles.Paleur(Moi, sombre);
            Verifier("la mienne", mienne, MesAplats(sombre));
            Verifier("à prendre", aPrendre, fond, couleur => Color.Lerp(couleur, Hexadecimale(voile), (float)opacite), tolerance: 1);
            Verifier("libre", libre, fond);

            _couche.Remplacer(Moi, Enumerable.Empty<EtatDeTuile>());
            yield return Rendre();

            Verifier("rendue", mienne, fond);
            Verifier("qui ne l'est plus", aPrendre, fond);
        }

        [UnityTest]
        public IEnumerator Une_tuile_capturee_fond_vers_sa_couleur_pulse_et_finit_comme_sans_animation(
            [ValueSource(typeof(TuilesDEssai), nameof(TuilesDEssai.CasDeCapture))] string cas, [Values] bool sombre)
        {
            yield return OuvrirSurMaTuile(sombre);
            var centre = Sommet(6, 0);
            // À 5 dp du côté : au-delà des 3,6 dp du bord, en deçà des 11 de la pulsation.
            var (sousLaPulsation, toitSousLaPulsation) = (PresDuCote(0, centre, 0.009f), PresDuCote(3, centre, 0.009f));
            Batir(centre);
            Poser(Matiere("Bâti"), toitSousLaPulsation, ToitARas);
            var avant = TuilesDEssai.AvantLaCapture[cas];
            _couche.Remplacer(Moi, avant);
            yield return Rendre();
            var departs = Points(centre).Select(Vu).ToArray();

            _couche.Capturer(TuilesDEssai.Ici);
            yield return Rendre();
            Assert.That(Points(centre).Select(Vu), Is.EqualTo(departs), "à la première image");

            _maintenant += 0.2;
            yield return Rendre();
            // 1 - (1/3)³ : aux deux tiers de motion-map.
            const float Part = 26 / 27f;
            var (points, arrivees) = (Points(centre), MesAplats(sombre));
            for (var surface = 0; surface < points.Length; surface++)
                Attendre(Vu(points[surface]), Color.Lerp(departs[surface], Hexadecimale(arrivees[surface]), Part), $"à 200 ms, surface {surface}", tolerance: 1);
            // À 1/27 près de l'ancienne couleur, dix niveaux au plus.
            Attendre(Vu(sousLaPulsation), Hexadecimale(CouleursDesTuiles.Bord(Moi, sombre)), "la pulsation", tolerance: 10);
            Attendre(Vu(toitSousLaPulsation), Hexadecimale(arrivees[(int)AplatDeTuile.Toit]), "la pulsation, sous un toit", tolerance: 10);

            _maintenant += 0.2;
            yield return Rendre();
            var animee = Image();
            _couche.Remplacer(Moi, avant);
            yield return MiseEnPage();
            _couche.Changer(new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return Rendre();
            Assert.That(animee.SequenceEqual(Image()), "à la fin, au pixel près");
            Verifier("capturée", centre, MesAplats(sombre));
        }

        IEnumerator OuvrirSurMaTuile(bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            TeintesDesTuiles.Suivre(Calques);
            var camera = CameraDEssai.Creer();
            Ajouter<SuiviDeLaVue>().Suivre(camera);
            _couche = Ajouter<CoucheDesTuiles>();
            _couche.Suivre(camera, Materiaux, vibrer: null, () => _maintenant);
            _couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return MiseEnPage();
        }

        // Le sommet d'une tuile du maillage : au rang 0, son centre ; aux rangs 1 et 2, les bouts d'un côté.
        Vector3 Sommet(int tuile, int rang)
        {
            var maillage = _couche.GetComponentInChildren<MeshFilter>();
            return maillage.transform.TransformPoint(maillage.sharedMesh.vertices[18 * tuile + rang]);
        }

        // Un point de ma tuile, à cette distance du milieu d'un de ses côtés.
        Vector3 PresDuCote(int cote, Vector3 centre, float distance) =>
            Vector3.MoveTowards((Sommet(6, 3 * cote + 1) + Sommet(6, 3 * cote + 2)) / 2, centre, distance);

        void Batir(params Vector3[] centres)
        {
            Poser(Matiere("Sol"), Vector3.zero, new Vector3(5f, 0f, 5f));
            foreach (var centre in centres)
            {
                Poser(Matiere("Routes"), centre + Rue, new Vector3(0.05f, 0f, 0.02f));
                Poser(Matiere("Bâti"), centre + Immeuble, TailleDeLImmeuble);
            }
        }

        // Ceux d'une de mes tuiles, dans l'ordre de Points.
        static string[] MesAplats(bool sombre) => new[] { AplatDeTuile.Sol, AplatDeTuile.Rue, AplatDeTuile.Toit, AplatDeTuile.Mur }
            .Select(aplat => CouleursDesTuiles.Aplat(aplat, Moi, sombre)).ToArray();

        // Un point du sol, de la rue, du toit et du mur d'une tuile.
        static Vector3[] Points(Vector3 centre) => new[]
        {
            centre + Sol,
            centre + Rue,
            centre + Immeuble + Vector3.up * TailleDeLImmeuble.y,
            centre + Immeuble + new Vector3(0f, TailleDeLImmeuble.y / 2f, -TailleDeLImmeuble.z / 2f),
        };

        // Les couleurs du sol, de la rue, du toit et du mur d'une tuile ; mêlées au fond, à un arrondi près.
        void Verifier(string tuile, Vector3 centre, string[] couleurs, System.Func<Color, Color> melange = null, int tolerance = 0)
        {
            foreach (var (point, couleur) in Points(centre).Zip(couleurs, (point, couleur) => (point, couleur)))
            {
                var attendue = Hexadecimale(couleur);
                Attendre(Vu(point), melange?.Invoke(attendue) ?? attendue, $"tuile {tuile}, {point - centre}", tolerance);
            }
        }
    }
}
