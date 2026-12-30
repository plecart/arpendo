using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// Les sommets d'un paquet de tuiles, à plat, que dessine <c>Tuiles.shader</c>. Chaque tuile fait un triangle par côté,
    /// du centre à ce côté ; ses sommets portent les distances dont le shader tire les traits.
    /// </summary>
    sealed class MaillageDeTuiles
    {
        readonly List<Vector3> _positions = new List<Vector3>();
        readonly List<Vector4> _places = new List<Vector4>();
        readonly List<Color32> _genres = new List<Color32>();

        /// <summary>Remplace le contenu du maillage par celui du paquet, à l'échelle du monde, depuis son origine.</summary>
        /// <param name="maillage">Le maillage. Ses sous-maillages : les tuiles à prendre, puis les tuiles possédées.</param>
        /// <param name="paquet">Le paquet.</param>
        public static void Remplir(Mesh maillage, PaquetDeTuiles paquet)
        {
            var sommets = new MaillageDeTuiles();
            foreach (var tuile in paquet.Tuiles.Where(tuile => tuile.APrendre))
                sommets.Ajouter(tuile);
            var aPrendre = sommets._positions.Count;
            foreach (var tuile in paquet.Tuiles.Where(tuile => !tuile.APrendre))
                sommets.Ajouter(tuile);
            sommets.Poser(maillage, aPrendre);
        }

        void Ajouter(TuileDessinee tuile)
        {
            var contour = tuile.Sommets.Select(sommet => new Vector2(sommet.Est, sommet.Nord) / SuiviDeLaVue.Echelle).ToArray();
            var centre = contour.Aggregate((somme, sommet) => somme + sommet) / contour.Length;
            for (var cote = 0; cote < contour.Length; cote++)
            {
                var (avant, apres) = ((cote + contour.Length - 1) % contour.Length, (cote + 1) % contour.Length);
                var genre = new Color32((byte)(tuile.ColorId ?? 0), Trace(tuile, avant), Trace(tuile, cote), Trace(tuile, apres));
                foreach (var (point, place) in new[] { (centre, 0f), (contour[cote], -0.5f), (contour[apres], 0.5f) })
                {
                    _positions.Add(new Vector3(point.x, 0f, point.y));
                    _places.Add(new Vector4(Distance(point, contour, avant), Distance(point, contour, cote), Distance(point, contour, apres), place));
                    _genres.Add(genre);
                }
            }
        }

        void Poser(Mesh maillage, int aPrendre)
        {
            maillage.Clear();
            maillage.SetVertices(_positions);
            maillage.SetUVs(0, _places);
            maillage.SetColors(_genres);
            // Aucun sommet partagé : deux triangles voisins n'ont pas les mêmes côtés d'avant et d'après.
            var indices = Enumerable.Range(0, _positions.Count).Select(rang => (ushort)rang).ToArray();
            maillage.subMeshCount = 2;
            maillage.SetIndices(indices, 0, aPrendre, MeshTopology.Triangles, 0);
            maillage.SetIndices(indices, aPrendre, indices.Length - aPrendre, MeshTopology.Triangles, 1);
        }

        static byte Trace(TuileDessinee tuile, int cote) =>
            tuile.Traits[cote] is TraitDeTuile.Bord or TraitDeTuile.Tirete ? byte.MaxValue : (byte)0;

        // Au côté qui part du sommet de ce rang.
        static float Distance(Vector2 point, Vector2[] contour, int cote)
        {
            var (depart, arrivee) = (contour[cote], contour[(cote + 1) % contour.Length]);
            var (direction, chemin) = ((arrivee - depart).normalized, point - depart);
            return Mathf.Abs(direction.x * chemin.y - direction.y * chemin.x);
        }
    }
}
