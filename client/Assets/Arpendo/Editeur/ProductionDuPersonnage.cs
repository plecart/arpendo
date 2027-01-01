using System.Collections.Generic;
using System.Linq;
using Arpendo.Client;
using Arpendo.Client.Carte;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arpendo.Editeur
{
    /// <summary>
    /// Produit le personnage (spec UX §3.4.1) : son maillage, son matériau, et le prefab que charge <see cref="Personnage"/>,
    /// avec son nœud <c>socket_top</c>. Ils sont la conséquence de ce script, jamais écrits à la main : le dessin se change
    /// ici, puis se rejoue.
    /// </summary>
    public static class ProductionDuPersonnage
    {
        const string Dossier = "Assets/Personnage/";
        const string CheminDuPrefab = Dossier + "Resources/" + nameof(Personnage) + ".prefab";

        // Où s'accroche un accessoire futur.
        const string Attache = "socket_top";

        // Le dessin, en dp à l'écran, comme les unités du maillage : x à droite, y en haut depuis le point suivi, la caméra
        // du côté des z négatifs. Ce qu'UX §3.4.1 ne chiffre pas vient du dessin de l'identité visuelle, §1.6, où la capsule
        // fait 48 sur 88.
        const float Hauteur = 83f;
        const float Rayon = Hauteur / 1.7f / 2f;
        const float RayonDuSommet = 3f;
        const float Lisere = 0.03f * Hauteur;
        const float Contour = 1.8f * Lisere;
        const float Vol = 0.09f * Hauteur;
        const float RayonDuDisque = 18f;

        // Un disque posé au sol, vu sous l'angle de la caméra.
        static readonly float AplatissementDuDisque = Mathf.Sin((float)Amorce.Inclinaison * Mathf.Deg2Rad);
        const float DebutDuFlanc = 13f / 24f * Rayon;
        const float AxeDuReflet = -10f / 24f * Rayon;
        const float LargeurDuReflet = 5f / 24f * Rayon;
        const float BasDuReflet = Hauteur * 32f / 88f;
        const float HautDuReflet = Hauteur * 66f / 88f;

        static readonly Color Papier = new Color32(0xFD, 0xFB, 0xF6, 0xFF);
        static readonly Color Encre = new Color32(0x1A, 0x1D, 0x18, 0xFF);
        const float OpaciteDuDisque = 0.18f;
        const float PartDeLOmbre = 0.3f;

        // 380 triangles par coque. Vue de face, la silhouette tient aux anneaux ; les côtés comptent quand le personnage est
        // loin du centre de la vue, où la perspective le montre un peu de biais.
        const int Cotes = 10;
        const int PasParDemiSphere = 9;
        const int CotesDuDisque = 24;

        /// <summary>
        /// Écrit le maillage, le matériau et le prefab sous <c>Assets/Personnage/</c>, créés s'ils manquent, en gardant leurs
        /// GUID ; rejoué, il ne change rien. Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.ProductionDuPersonnage.Produire</c>.
        /// </summary>
        public static void Produire()
        {
            CoreUtils.EnsureFolderTreeInAssetFilePath(CheminDuPrefab);

            var maillage = Asset(Dossier + "Personnage.asset", () => new Mesh());
            Dessiner(maillage);
            EditorUtility.SetDirty(maillage);

            var materiau = Asset(Dossier + "Personnage.mat", () => new Material(Shader.Find("Arpendo/Personnage")));
            materiau.SetColor("_Ombre", new Color(Encre.r, Encre.g, Encre.b, PartDeLOmbre));
            materiau.SetFloat("_DebutDuFlanc", DebutDuFlanc);
            materiau.SetColor("_CouleurDuReflet", Papier);
            materiau.SetVector("_Reflet", new Vector4(AxeDuReflet, Vol + BasDuReflet, Vol + HautDuReflet, LargeurDuReflet / 2f));
            EditorUtility.SetDirty(materiau);
            AssetDatabase.SaveAssets();

            Assembler(maillage, materiau);
        }

        // Retouché en place, le prefab garde les identifiants de ses objets, qu'Unity tire au hasard.
        static void Assembler(Mesh maillage, Material materiau)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminDuPrefab) == null)
            {
                var vide = new GameObject(nameof(Personnage), typeof(MeshFilter), typeof(MeshRenderer), typeof(Personnage));
                new GameObject(Attache).transform.SetParent(vide.transform);
                PrefabUtility.SaveAsPrefabAsset(vide, CheminDuPrefab);
                Object.DestroyImmediate(vide);
            }

            using var edition = new PrefabUtility.EditPrefabContentsScope(CheminDuPrefab);
            var racine = edition.prefabContentsRoot;
            racine.GetComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = racine.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            (rendu.shadowCastingMode, rendu.receiveShadows) = (ShadowCastingMode.Off, false);
            racine.transform.Find(Attache).localPosition = Vector3.up * Coque.Sommet(marge: 0f);
        }

        static T Asset<T>(string chemin, System.Func<T> creer) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(chemin);
            if (asset == null)
                AssetDatabase.CreateAsset(asset = creer(), chemin);
            return asset;
        }

        // L'ordre des triangles est celui où ils se peignent.
        static void Dessiner(Mesh maillage)
        {
            var trace = new Trace();
            Disque(trace);
            Coque.Tracer(trace, Lisere + Contour, Papier, retournee: true);
            Coque.Tracer(trace, Lisere, Encre, retournee: true);
            Coque.Tracer(trace, marge: 0f, couleur: null, retournee: false);
            trace.Remplir(maillage);
        }

        static void Disque(Trace trace)
        {
            var encre = new Color(Encre.r, Encre.g, Encre.b, OpaciteDuDisque);
            var bord = Enumerable.Range(0, CotesDuDisque).Select(rang => -2f * Mathf.PI * rang / CotesDuDisque)
                .Select(angle => trace.Sommet(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * AplatissementDuDisque) * RayonDuDisque, encre)).ToArray();
            for (var rang = 2; rang < bord.Length; rang++)
                trace.Triangle(bord[0], bord[rang - 1], bord[rang]);
        }

        // La capsule, tronquée à son sommet, agrandie d'une marge le long de ses normales. Retournée, elle ne montre que son
        // fond : ce qui dépasse du corps.
        static class Coque
        {
            const float DemiAxe = Hauteur / 2f - Rayon;
            const float Milieu = Vol + Hauteur / 2f;
            static readonly float Ouverture = Mathf.Asin(RayonDuSommet / Rayon);

            public static float Sommet(float marge) => Milieu + DemiAxe + (Rayon + marge) * Mathf.Cos(Ouverture);

            /// <param name="couleur"><c>null</c> pour celle du joueur.</param>
            public static void Tracer(Trace trace, float marge, Color? couleur, bool retournee)
            {
                var rayon = Rayon + marge;
                var anneaux = Anneaux().Select(anneau => Enumerable.Range(0, Cotes).Select(cote =>
                {
                    var (autour, largeur) = (2f * Mathf.PI * cote / Cotes, rayon * Mathf.Sin(anneau.Angle));
                    var hauteur = anneau.Centre - rayon * Mathf.Cos(anneau.Angle);
                    return trace.Sommet(new Vector3(largeur * Mathf.Cos(autour), hauteur, largeur * Mathf.Sin(autour)), couleur);
                }).ToArray()).ToArray();
                var pointe = trace.Sommet(Vector3.up * (Milieu - DemiAxe - rayon), couleur);
                var sommet = trace.Sommet(Vector3.up * Sommet(marge), couleur);

                for (var cote = 0; cote < Cotes; cote++)
                {
                    var suivant = (cote + 1) % Cotes;
                    Face(pointe, anneaux[0][cote], anneaux[0][suivant]);
                    foreach (var (dessous, dessus) in anneaux.Zip(anneaux.Skip(1), (dessous, dessus) => (dessous, dessus)))
                    {
                        Face(dessous[cote], dessus[cote], dessus[suivant]);
                        Face(dessous[cote], dessus[suivant], dessous[suivant]);
                    }
                    Face(sommet, anneaux[^1][suivant], anneaux[^1][cote]);
                }

                void Face(int a, int b, int c)
                {
                    if (retournee)
                        trace.Triangle(a, c, b);
                    else
                        trace.Triangle(a, b, c);
                }
            }

            // De bas en haut : l'angle de chacun depuis la verticale, et la hauteur du centre de sa demi-sphère.
            static IEnumerable<(float Angle, float Centre)> Anneaux()
            {
                for (var pas = 1; pas <= PasParDemiSphere; pas++)
                    yield return (Mathf.PI / 2f * pas / PasParDemiSphere, Milieu - DemiAxe);
                for (var pas = 0; pas <= PasParDemiSphere; pas++)
                    yield return (Mathf.Lerp(Mathf.PI / 2f, Mathf.PI - Ouverture, (float)pas / PasParDemiSphere), Milieu + DemiAxe);
            }
        }

        // Des sommets et des triangles en cours de tracé.
        sealed class Trace
        {
            readonly List<Vector3> _positions = new List<Vector3>();
            readonly List<Color32> _couleurs = new List<Color32>();

            // En x, 1 pour un sommet du corps.
            readonly List<Vector2> _corps = new List<Vector2>();
            readonly List<int> _indices = new List<int>();

            /// <param name="couleur"><c>null</c> pour celle du joueur.</param>
            public int Sommet(Vector3 position, Color? couleur)
            {
                _positions.Add(position);
                _couleurs.Add(couleur ?? Color.white);
                _corps.Add(couleur == null ? Vector2.right : Vector2.zero);
                return _positions.Count - 1;
            }

            public void Triangle(int a, int b, int c) => _indices.AddRange(new[] { a, b, c });

            public void Remplir(Mesh maillage)
            {
                maillage.Clear();
                maillage.SetVertices(_positions);
                maillage.SetColors(_couleurs);
                maillage.SetUVs(0, _corps);
                maillage.SetTriangles(_indices, 0);
            }
        }
    }
}
