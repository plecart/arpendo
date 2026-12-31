using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;
using TextAsset = UnityEngine.TextAsset;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Les dessins de la page verte : les formes en maillage, le tracé du signe et la mesure du nom.</summary>
    public class FormeTests
    {
        const string Interface = "Assets/Arpendo/Client/Interface/";

        [TestCase("relief-lumiere")]
        [TestCase("relief-ombre")]
        [TestCase("trame")]
        public void Chaque_forme_du_depot_se_lit_et_tient_dans_un_maillage(string nom)
        {
            var (places, indices) = Forme.Lire(AssetDatabase.LoadAssetAtPath<TextAsset>(Interface + "Formes/" + nom + ".bytes"));
            Assert.That(places.Length / 2, Is.InRange(3, Forme.SommetsAuPlus));
            Assert.That(places.All(place => float.IsNaN(place) || float.IsInfinity(place)), Is.False);
            Assert.That(indices.Distinct().Count(), Is.EqualTo(places.Length / 2), "chaque sommet sert");
        }

        // Un triangle : trois sommets, puis trois indices.
        static readonly int[] Triangle = { 3, 3, 0, 0, 0, 0, 0, 0, 0, 1, 2 };

        static IEnumerable<TestCaseData> MalFormes()
        {
            TestCaseData Cas(string nom, params int[] mots) => new TestCaseData(mots.SelectMany(BitConverter.GetBytes).ToArray()).SetName("Mal formée : " + nom);
            yield return Cas("vide");
            yield return Cas("l'en-tête seul coupé", 3);
            yield return new TestCaseData(new byte[45]).SetName("Mal formée : des octets en trop");
            yield return Cas("aucun sommet", 0, 0);
            yield return Cas("un nombre de sommets négatif", -1, 3);
            yield return Cas("trop de sommets", new[] { 65536, 3 }.Concat(new int[2 * 65536 + 3]).ToArray());
            yield return Cas("un triangle incomplet", Triangle.Select((mot, rang) => rang == 1 ? 4 : mot).Append(0).ToArray());
            yield return Cas("coupée", Triangle.Take(10).ToArray());
            yield return Cas("des mots en trop", Triangle.Append(0).ToArray());
            yield return Cas("un indice hors des sommets", Triangle.Select((mot, rang) => rang == 10 ? 3 : mot).ToArray());
            yield return Cas("un indice négatif", Triangle.Select((mot, rang) => rang == 10 ? -1 : mot).ToArray());
        }

        [TestCaseSource(nameof(MalFormes))]
        public void Une_forme_mal_formee_se_refuse_et_se_nomme(byte[] octets) =>
            Assert.That(() => Forme.Lire(new TextAsset(octets) { name = "essai" }), Throws.TypeOf<FormatException>().With.Message.Contains("« essai »"));

        [Test]
        public void Un_triangle_se_lit() =>
            Assert.That(Forme.Lire(new TextAsset(Triangle.SelectMany(BitConverter.GetBytes).ToArray())).Indices.ToArray(), Is.EqualTo(new[] { 0, 1, 2 }));

        // Le tracé du C# est celui de l'identité, nombre par nombre.
        [Test]
        public void Le_signe_est_celui_du_fichier()
        {
            var fichier = File.ReadAllText(Path.Combine(Application.dataPath, "../../documents/assets/signe-arpendo.svg"));
            IEnumerable<float> Nombres(string motif) => Regex.Matches(Regex.Match(fichier, motif).Groups[1].Value, @"\d+\.?\d*")
                .Select(nombre => float.Parse(nombre.Value, CultureInfo.InvariantCulture));
            IEnumerable<float> Places(IEnumerable<Vector2> points) => points.SelectMany(point => new[] { point.x, point.y });

            Assert.That(Nombres("viewBox=\"([^\"]+)\""), Is.EqualTo(new[] { Signe.Coin.x, Signe.Coin.y, Signe.Cote, Signe.Cote }));
            Assert.That(Nombres("<path d=\"([^\"]+)\" opacity"), Is.EqualTo(Places(Signe.Oeuf)));
            Assert.That(Nombres("<circle ([^>]+?) opacity"), Is.EqualTo(new[] { Signe.Centre.x, Signe.Centre.y, Signe.RayonDeLAnneau }));
            Assert.That(Nombres("<path d=\"([^\"]+)\"\\s+fill"), Is.EqualTo(Places(Signe.Hexagone)));
            Assert.That(Nombres("(stroke-width=\"[^\"]+\")"), Is.EqualTo(new[] { Signe.Trait }));
        }

        [Test]
        public void Le_carre_du_signe_met_l_hexagone_a_son_centre()
        {
            var carre = Signe.Carre(new Vector2(100f, 200f), 124f);
            Assert.That((carre.position, carre.size), Is.EqualTo((new Vector2(100f - 59.4f, 200f - 57.4f), new Vector2(124f, 124f))).Using<(Vector2, Vector2)>((une, autre) =>
                Vector2.Distance(une.Item1, autre.Item1) + Vector2.Distance(une.Item2, autre.Item2) < 0.001f ? 0 : 1));
        }

        // Roboto Medium, en unités de sa table hmtx sur 2 048 : lu dans la police, non dans l'atlas.
        [Test]
        public void Le_trait_d_un_mot_va_de_sa_premiere_lettre_a_sa_derniere()
        {
            var police = AssetDatabase.LoadAssetAtPath<FontAsset>(Interface + "Polices/Roboto-Medium.asset");
            var (blanc, largeur) = Logotype.Trait(police, "Ao", 0.02f);
            Assert.That(blanc, Is.EqualTo(17f / 2048f).Within(0.001f));
            Assert.That(largeur, Is.EqualTo((1358f - 17f + 1084f) / 2048f + 0.02f).Within(0.002f));
        }
    }
}
