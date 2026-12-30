using System.Collections;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>L'ordre du peintre des surfaces du fond : les routes au-dessus de l'eau, sous le bâti.</summary>
    public class OrdreDuFondTests : BancDeLaCarte
    {
        // Toutes au même plan, la route sous l'eau même : seule la file les ordonne.
        [UnityTest]
        public IEnumerator La_route_passe_sur_l_eau_et_sous_le_bati_a_tout_zoom([Values(6, 12, 18)] int zoom)
        {
            var camera = CameraDEssai.Creer(zoom);
            Ajouter<SuiviDeLaVue>().Suivre(camera);
            var echelle = (float)camera.Distance / SuiviDeLaVue.Echelle;
            Poser(Matiere("Bâti"), new Vector3(0.1f, 0f, 0f) * echelle, new Vector3(0.05f, 0.05f, 0.05f) * echelle);
            Poser(Matiere("Routes"), Vector3.down * 0.001f, new Vector3(1f, 0f, 0.1f) * echelle);
            Poser(Matiere("Eau"), Vector3.zero, new Vector3(0.4f, 0f, 1f) * echelle);
            Poser(Matiere("Sol"), Vector3.zero, new Vector3(5f, 0f, 5f) * echelle);

            yield return Rendre();

            for (var place = -0.19f; place < 0.07f; place += 0.01f)
                Attendre(Vu(new Vector3(place, 0f, 0f) * echelle), Couleur(SurfaceDuFond.Route), $"la route sur l'eau, à {place}");
            Attendre(Vu(new Vector3(0f, 0f, 0.1f) * echelle), Couleur(SurfaceDuFond.Eau), "l'eau");
            Attendre(Vu(new Vector3(-0.3f, 0f, 0.1f) * echelle), Couleur(SurfaceDuFond.Sol), "le sol");
            Attendre(Vu(new Vector3(0.1f, 0.05f, 0f) * echelle), Couleur(SurfaceDuFond.ToitLibre), "le toit");
            Attendre(Vu(new Vector3(0.1f, 0.025f, -0.025f) * echelle), Couleur(SurfaceDuFond.Mur), "le mur");
        }

        static Color Couleur(SurfaceDuFond surface) => Hexadecimale(CouleursDuFond.Hexadecimale(surface, sombre: false));
    }
}
