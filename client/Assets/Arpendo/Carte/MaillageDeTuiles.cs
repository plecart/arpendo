using System;
using System.Collections.Generic;
using Arpendo.Client.Carte;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Carte
{
    /// <summary>
    /// Les sommets d'un paquet de tuiles, à plat, que dessine <c>Tuiles.shader</c>. Chaque tuile fait un triangle par côté,
    /// du centre à ce côté ; ses sommets portent les distances dont le shader tire les traits.
    /// Ses tampons servent d'un paquet à l'autre : fil principal seulement.
    /// </summary>
    sealed class MaillageDeTuiles
    {
        readonly List<Vector3> _positions = new List<Vector3>();
        readonly List<Vector4> _places = new List<Vector4>();
        readonly List<Color32> _genres = new List<Color32>();
        // La suite des entiers : elle s'allonge et ne se réécrit pas.
        readonly List<ushort> _indices = new List<ushort>();

        /// <summary>Remplace le contenu du maillage par celui du paquet, à l'échelle du monde, depuis son origine.</summary>
        /// <param name="maillage">Le maillage. Ses sous-maillages : les tuiles à prendre, puis les tuiles possédées.</param>
        /// <param name="paquet">Le paquet.</param>
        public void Remplir(Mesh maillage, PaquetDeTuiles paquet)
        {
            _positions.Clear();
            _places.Clear();
            _genres.Clear();
            Ajouter(paquet.Tuiles, aPrendre: true);
            var aPrendre = _positions.Count;
            Ajouter(paquet.Tuiles, aPrendre: false);
            Poser(maillage, aPrendre);
        }

        // Par rang : un foreach sur l'interface alloue son énumérateur.
        void Ajouter(IReadOnlyList<TuileDessinee> tuiles, bool aPrendre)
        {
            for (var rang = 0; rang < tuiles.Count; rang++)
            {
                if (tuiles[rang].APrendre == aPrendre)
                    Ajouter(tuiles[rang]);
            }
        }

        void Ajouter(TuileDessinee tuile)
        {
            Span<Cote> cotes = stackalloc Cote[tuile.Sommets.Count];
            var somme = Vector2.zero;
            for (var rang = 0; rang < cotes.Length; rang++)
            {
                cotes[rang] = new Cote(Sommet(tuile, rang), Sommet(tuile, (rang + 1) % cotes.Length));
                somme += cotes[rang].Depart;
            }

            var centre = somme / cotes.Length;
            for (var cote = 0; cote < cotes.Length; cote++)
            {
                var (avant, apres) = ((cote + cotes.Length - 1) % cotes.Length, (cote + 1) % cotes.Length);
                var genre = new Color32((byte)(tuile.ColorId ?? 0), Trace(tuile, avant), Trace(tuile, cote), Trace(tuile, apres));
                Ajouter(centre, 0f, cotes[avant], cotes[cote], cotes[apres], genre);
                Ajouter(cotes[cote].Depart, -0.5f, cotes[avant], cotes[cote], cotes[apres], genre);
                Ajouter(cotes[apres].Depart, 0.5f, cotes[avant], cotes[cote], cotes[apres], genre);
            }
        }

        void Ajouter(Vector2 point, float place, Cote avant, Cote cote, Cote apres, Color32 genre)
        {
            _positions.Add(new Vector3(point.x, 0f, point.y));
            _places.Add(new Vector4(avant.Distance(point), cote.Distance(point), apres.Distance(point), place));
            _genres.Add(genre);
        }

        void Poser(Mesh maillage, int aPrendre)
        {
            maillage.Clear();
            maillage.SetVertices(_positions);
            maillage.SetUVs(0, _places);
            maillage.SetColors(_genres);
            // Aucun sommet partagé : deux triangles voisins n'ont pas les mêmes côtés d'avant et d'après.
            while (_indices.Count < _positions.Count)
                _indices.Add((ushort)_indices.Count);
            maillage.subMeshCount = 2;
            maillage.SetIndices(_indices, 0, aPrendre, MeshTopology.Triangles, 0);
            maillage.SetIndices(_indices, aPrendre, _positions.Count - aPrendre, MeshTopology.Triangles, 1);
        }

        static byte Trace(TuileDessinee tuile, int cote) =>
            tuile.Traits[cote] is TraitDeTuile.Bord or TraitDeTuile.Tirete ? byte.MaxValue : (byte)0;

        static Vector2 Sommet(TuileDessinee tuile, int rang)
        {
            var (est, nord) = tuile.Sommets[rang];
            return new Vector2(est, nord) / SuiviDeLaVue.Echelle;
        }

        readonly struct Cote
        {
            public readonly Vector2 Depart;
            readonly Vector2 _direction;

            public Cote(Vector2 depart, Vector2 arrivee) => (Depart, _direction) = (depart, (arrivee - depart).normalized);

            public float Distance(Vector2 point)
            {
                var chemin = point - Depart;
                return Mathf.Abs(_direction.x * chemin.y - _direction.y * chemin.x);
            }
        }
    }
}
