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
    /// Les pixels de la couche des tuiles (spec UX §3.3) : dans chacune de trois tuiles, une rue, un bâtiment et du sol.
    /// </summary>
    public class RenduDesTuilesTests : BancDeLaCarte
    {
        const int Moi = 7;

        // Depuis le centre d'une tuile, en unités du monde.
        static readonly Vector3 Sol = new Vector3(-0.04f, 0f, 0.02f);
        static readonly Vector3 Rue = new Vector3(0f, 0f, -0.04f);
        static readonly Vector3 Immeuble = new Vector3(0.03f, 0f, 0.02f);
        static readonly Vector3 TailleDeLImmeuble = new Vector3(0.03f, 0.015f, 0.03f);

        [UnityTest]
        public IEnumerator Chaque_surface_a_sa_couleur_dans_la_tuile_possedee_dans_celle_a_prendre_et_dans_la_libre([Values] bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            TeintesDesTuiles.Suivre(Calques);
            var camera = CameraDEssai.Creer();
            Ajouter<SuiviDeLaVue>().Suivre(camera);
            var couche = Ajouter<CoucheDesTuiles>();
            couche.Suivre(camera, Materiaux.Tuiles);

            couche.Remplacer(Moi, new[] { EtatDeTuile.Possedee(TuilesDEssai.Ici, Moi) });
            yield return MiseEnPage();
            var maillage = couche.GetComponentInChildren<MeshFilter>();
            Vector3 Centre(int tuile) => maillage.transform.TransformPoint(maillage.sharedMesh.vertices[18 * tuile]);
            // Les six à prendre d'abord, puis la mienne.
            var mienne = Centre(6);
            var aPrendre = Enumerable.Range(0, 6).Select(Centre).OrderBy(centre => Mathf.Abs(centre.x - mienne.x)).First();
            var libre = 2 * aPrendre - mienne;
            Poser(Matiere("Sol"), Vector3.zero, new Vector3(5f, 0f, 5f));
            foreach (var centre in new[] { mienne, aPrendre, libre })
            {
                Poser(Matiere("Routes"), centre + Rue, new Vector3(0.05f, 0f, 0.02f));
                Poser(Matiere("Bâti"), centre + Immeuble, TailleDeLImmeuble);
            }

            yield return Rendre();

            string Fond(SurfaceDuFond surface) => CouleursDuFond.Hexadecimale(surface, sombre);
            string Teinte(AplatDeTuile aplat) => CouleursDesTuiles.Aplat(aplat, Moi, sombre);
            var fond = new[] { Fond(SurfaceDuFond.Sol), Fond(SurfaceDuFond.Route), Fond(SurfaceDuFond.ToitLibre), Fond(SurfaceDuFond.Mur) };
            var (voile, opacite) = CouleursDesTuiles.Paleur(Moi, sombre);
            Verifier("la mienne", mienne, new[]
            {
                Teinte(AplatDeTuile.Sol), Teinte(AplatDeTuile.Rue), PaletteDesJoueurs.Hexadecimale(Moi), Teinte(AplatDeTuile.Mur),
            });
            Verifier("à prendre", aPrendre, fond, couleur => Color.Lerp(couleur, Hexadecimale(voile), (float)opacite), tolerance: 1);
            Verifier("libre", libre, fond);

            couche.Remplacer(Moi, Enumerable.Empty<EtatDeTuile>());
            yield return Rendre();

            Verifier("rendue", mienne, fond);
            Verifier("qui ne l'est plus", aPrendre, fond);
        }

        // Les couleurs du sol, de la rue, du toit et du mur d'une tuile ; mêlées au fond, à un arrondi près.
        void Verifier(string tuile, Vector3 centre, string[] couleurs, System.Func<Color, Color> melange = null, int tolerance = 0)
        {
            var toit = centre + Immeuble + Vector3.up * TailleDeLImmeuble.y;
            var mur = centre + Immeuble + new Vector3(0f, TailleDeLImmeuble.y / 2f, -TailleDeLImmeuble.z / 2f);
            var points = new[] { ("sol", centre + Sol), ("rue", centre + Rue), ("toit", toit), ("mur", mur) };
            foreach (var ((surface, point), couleur) in points.Zip(couleurs, (point, couleur) => (point, couleur)))
            {
                var attendue = Hexadecimale(couleur);
                Attendre(Vu(point), melange?.Invoke(attendue) ?? attendue, $"{surface}, tuile {tuile}", tolerance);
            }
        }
    }
}
