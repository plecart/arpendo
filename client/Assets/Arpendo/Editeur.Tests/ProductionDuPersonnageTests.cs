using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arpendo.Client;
using Arpendo.Client.Carte;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Le personnage tel qu'il est commité (spec UX §3.4.1) : la composition de son prefab, les formes de son maillage, sa
    /// place dans l'ordre du peintre, et un script de production qui se rejoue sans rien changer.
    /// </summary>
    public class ProductionDuPersonnageTests
    {
        const string Dossier = "Assets/Personnage";
        const string CheminDuPrefab = Dossier + "/Resources/Personnage.prefab";

        static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(CheminDuPrefab);

        static Mesh Maillage => Prefab.GetComponent<MeshFilter>().sharedMesh;

        [Test]
        public void Le_prefab_porte_un_seul_maillage_et_son_attache()
        {
            var composition = Prefab.GetComponentsInChildren<Transform>()
                .Select(objet => $"{objet.name} : {string.Join(", ", objet.GetComponents<Component>().Select(composant => composant.GetType().Name))}");

            Assert.That(composition, Is.EqualTo(new[]
            {
                "Personnage : Transform, MeshFilter, MeshRenderer, Personnage",
                "socket_top : Transform",
            }));
            Assert.That(Prefab.GetComponent<MeshRenderer>().sharedMaterials, Has.Length.EqualTo(1));
        }

        [Test]
        public void Les_deux_coques_sont_le_corps_agrandi_et_retourne_dans_son_budget_de_triangles()
        {
            var formes = Formes();

            Assert.That(formes, Has.Count.EqualTo(4), "le disque de contact, le contour, le liseré et le corps");
            foreach (var coque in formes.Skip(1))
            {
                Assert.That(coque, Has.Count.InRange(320, 400));
                VerifierFermee(coque);
            }
            var volumes = formes.Skip(1).Select(Volume).ToArray();
            Assert.That(volumes[2], Is.Positive, "le corps se montre de l'extérieur");
            Assert.That(-volumes[1], Is.GreaterThan(volumes[2]), "le liseré, retourné, dépasse du corps");
            Assert.That(volumes[0], Is.LessThan(volumes[1]), "le contour, retourné, dépasse du liseré");
        }

        // Un disque posé au sol, tel que le montre la caméra du jeu : 36 dp de large, moins haut du sinus de son inclinaison.
        [Test]
        public void Le_disque_de_contact_est_au_sol_a_l_angle_de_la_camera()
        {
            var sommets = Maillage.vertices;
            var disque = Formes().First().SelectMany(triangle => new[] { triangle.A, triangle.B, triangle.C }).Select(rang => sommets[rang]).ToArray();

            Assert.That(disque.Max(sommet => sommet.x), Is.EqualTo(18f).Within(1e-3f));
            Assert.That(disque.Max(sommet => sommet.y), Is.EqualTo(18f * Mathf.Sin((float)Amorce.Inclinaison * Mathf.Deg2Rad)).Within(1e-3f));
            Assert.That(disque.Min(sommet => sommet.y), Is.EqualTo(-disque.Max(sommet => sommet.y)).Within(1e-3f));
        }

        [Test]
        public void L_attache_est_au_centre_d_un_sommet_plat_de_6_dp()
        {
            var attache = Prefab.transform.Find("socket_top").localPosition;
            var sommets = Maillage.vertices;
            var corps = Formes().Last().SelectMany(triangle => new[] { triangle.A, triangle.B, triangle.C }).Distinct().Select(rang => sommets[rang]).ToArray();
            var plat = corps.Where(sommet => sommet.y > attache.y - 1e-3f).ToArray();

            Assert.That(corps.Max(sommet => sommet.y), Is.EqualTo(attache.y).Within(1e-3f));
            Assert.That((attache.x, attache.z), Is.EqualTo((0f, 0f)));
            Assert.That(plat.Max(sommet => new Vector2(sommet.x, sommet.z).magnitude), Is.EqualTo(3f).Within(1e-3f));
        }

        [Test]
        public void Il_se_peint_apres_toutes_les_surfaces_de_la_carte()
        {
            var carte = AssetDatabase.LoadAllAssetRepresentationsAtPath("Assets/Carte/Resources/ReglagesCarte.asset").OfType<Material>()
                .Select(materiau => materiau.renderQueue).ToArray();

            Assert.That(carte, Is.Not.Empty);
            Assert.That(Prefab.GetComponent<MeshRenderer>().sharedMaterial.renderQueue, Is.GreaterThan(carte.Max()));
        }

        // Unity n'enregistre qu'en LF, et `.gitattributes` extrait ces fichiers de même.
        [Test]
        public void Rejoue_le_script_ne_change_ni_les_fichiers_ni_leurs_GUID()
        {
            var avant = Contenus();

            ProductionDuPersonnage.Produire();

            Assert.That(avant, Has.Count.EqualTo(7), "trois assets, un dossier, et leurs .meta");
            Assert.That(Contenus(), Is.EqualTo(avant));
        }

        static Dictionary<string, string> Contenus() =>
            Directory.GetFiles(Dossier, "*", SearchOption.AllDirectories).ToDictionary(chemin => chemin, File.ReadAllText);

        // Les triangles, par forme : ceux qui se touchent par un sommet se suivent.
        static List<List<(int A, int B, int C)>> Formes()
        {
            var indices = Maillage.triangles;
            var formes = new List<List<(int, int, int)>>();
            var sommets = new HashSet<int>();
            for (var rang = 0; rang < indices.Length; rang += 3)
            {
                var triangle = new[] { indices[rang], indices[rang + 1], indices[rang + 2] };
                if (!triangle.Any(sommets.Contains))
                {
                    formes.Add(new List<(int, int, int)>());
                    sommets.Clear();
                }
                sommets.UnionWith(triangle);
                formes.Last().Add((triangle[0], triangle[1], triangle[2]));
            }
            return formes;
        }

        // Chaque arête sert à deux triangles, une fois dans chaque sens.
        static void VerifierFermee(List<(int A, int B, int C)> coque)
        {
            var aretes = coque.SelectMany(triangle => new[] { (triangle.A, triangle.B), (triangle.B, triangle.C), (triangle.C, triangle.A) }).ToArray();
            Assert.That(aretes, Is.Unique);
            Assert.That(aretes.Select(arete => (arete.Item2, arete.Item1)), Is.EquivalentTo(aretes));
        }

        // Positif si ses faces regardent dehors, dans le repère d'Unity.
        static float Volume(List<(int A, int B, int C)> coque)
        {
            var sommets = Maillage.vertices;
            return coque.Sum(triangle => Vector3.Dot(sommets[triangle.A], Vector3.Cross(sommets[triangle.B], sommets[triangle.C]))) / 6f;
        }
    }
}
