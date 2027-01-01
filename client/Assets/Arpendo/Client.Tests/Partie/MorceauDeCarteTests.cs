using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Surface = Arpendo.Client.Partie.MorceauDeCarte.Surface;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>Le morceau de carte de la page des couleurs : son fichier et ses teintes (spec UX §3.2, §3.3, §5.3).</summary>
    public class MorceauDeCarteTests
    {
        static readonly Surface[] Surfaces = (Surface[])Enum.GetValues(typeof(Surface));

        static TextAsset Quartier => AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Arpendo/Client/Interface/Formes/quartier.bytes");

        [Test]
        public void Le_quartier_du_depot_a_chaque_surface_les_traits_sous_les_immeubles()
        {
            var (couches, places, indices) = MorceauDeCarte.Lire(Quartier);
            var ordre = couches.Select(couche => couche.Surface).ToList();
            Assert.That(ordre.Distinct(), Is.EquivalentTo(Surfaces));
            Assert.That(ordre[0], Is.EqualTo(Surface.Sol));
            var premierMur = ordre.FindIndex(surface => surface is Surface.Mur or Surface.MurPossede);
            Assert.That(ordre.Skip(premierMur), Is.All.Matches<Surface>(surface => surface is Surface.Mur or Surface.MurPossede or Surface.Toit or Surface.ToitPossede));
            // Dessinés dans l'ordre du fichier, les triangles suivent celui des couches.
            var couche = couches.SelectMany((une, rang) => Enumerable.Repeat(rang, une.Sommets)).ToArray();
            Assert.That(couche.Length, Is.EqualTo(places.Length / 2));
            Assert.That(indices.Select(sommet => couche[sommet]), Is.Ordered);
            Assert.That(indices.Distinct().Count(), Is.EqualTo(places.Length / 2), "chaque sommet sert");
        }

        // Chaque sommet et le milieu de chaque côté : un triangle à cheval sur l'anneau en sortirait par là.
        [Test]
        public void Le_quartier_tient_entre_l_anneau_et_l_oeuf()
        {
            const float Jeu = 0.01f, SousLOeuf = 0.05f;
            var (_, places, indices) = MorceauDeCarte.Lire(Quartier);
            var points = Enumerable.Range(0, places.Length / 2).Select(rang => new Vector2(places[2 * rang], places[2 * rang + 1]) * Signe.Cote + Signe.Coin).ToArray();
            var milieux = indices.Select((indice, rang) => (points[indice] + points[indices[rang % 3 == 2 ? rang - 2 : rang + 1]]) / 2f);
            var oeuf = Signe.Oeuf;
            // L'œuf est convexe : dedans, un point est du même côté de chacun de ses traits.
            float DansLOeuf(Vector2 point) => Enumerable.Range(0, oeuf.Count).Min(rang =>
            {
                var (debut, trait) = (oeuf[rang], oeuf[(rang + 1) % oeuf.Count] - oeuf[rang]);
                return (trait.x * (point.y - debut.y) - trait.y * (point.x - debut.x)) / trait.magnitude;
            });

            Assert.That(DansLOeuf(Signe.Centre), Is.GreaterThan(0f));
            foreach (var point in points.Concat(milieux))
                if (Vector2.Distance(point, Signe.Centre) < Signe.RayonDeLAnneau + Signe.Trait / 2f - Jeu || DansLOeuf(point) < Signe.Trait / 2f - SousLOeuf - Jeu)
                    Assert.Fail($"{point} déborde : à {Vector2.Distance(point, Signe.Centre)} du centre de l'anneau, à {DansLOeuf(point)} du bord de l'œuf");
        }

        // Une couche de trois sommets, puis sa forme, un triangle.
        static readonly int[] Triangle = { 1, 0, 3, 3, 3, 0, 0, 0, 0, 0, 0, 0, 1, 2 };

        static byte[] Octets(params int[] mots) => mots.SelectMany(BitConverter.GetBytes).ToArray();

        static IEnumerable<TestCaseData> MalFormes()
        {
            TestCaseData Cas(string nom, int rang, int mot) => new TestCaseData(Octets(Triangle.Select((ancien, place) => place == rang ? mot : ancien).ToArray())).SetName("Quartier mal formé : " + nom);
            yield return new TestCaseData(Array.Empty<byte>()).SetName("Quartier mal formé : vide");
            yield return new TestCaseData(new byte[45]).SetName("Quartier mal formé : des octets en trop");
            yield return new TestCaseData(Octets(Triangle.Take(3).ToArray())).SetName("Quartier mal formé : sans forme");
            yield return Cas("aucune couche", 0, 0);
            yield return Cas("un nombre de couches négatif", 0, -1);
            yield return Cas("plus de couches que de mots", 0, int.MaxValue);
            yield return Cas("une surface inconnue", 1, Surfaces.Length);
            yield return Cas("une couche vide", 2, 0);
            yield return Cas("des sommets sans couche", 3, 4);
            yield return Cas("un indice hors des sommets", 13, 3);
        }

        [TestCaseSource(nameof(MalFormes))]
        public void Un_quartier_mal_forme_se_refuse_et_se_nomme(byte[] octets) =>
            Assert.That(() => MorceauDeCarte.Lire(new TextAsset(octets) { name = "essai" }), Throws.TypeOf<FormatException>().With.Message.Contains("« essai »"));

        [Test]
        public void Un_triangle_se_lit() =>
            Assert.That(MorceauDeCarte.Lire(new TextAsset(Octets(Triangle))).Couches, Is.EqualTo(new[] { (Surface.Sol, 3) }));

        static string Teinte(Surface surface, int? colorId, bool sombre)
        {
            var teinte = MorceauDeCarte.Teinte(surface, colorId, sombre);
            return teinte.a == 0f ? null : "#" + ColorUtility.ToHtmlStringRGB(teinte);
        }

        [Test]
        public void Le_territoire_prend_la_couleur_choisie([NUnit.Framework.Range(1, 10)] int colorId, [Values] bool sombre)
        {
            Assert.That(Teinte(Surface.ToitPossede, colorId, sombre), Is.EqualTo(PaletteDesJoueurs.Hexadecimale(colorId)), "le toit, à la couleur exacte");
            Assert.That(Teinte(Surface.MurPossede, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Aplat(AplatDeTuile.Mur, colorId, sombre)));
            Assert.That(Teinte(Surface.SolPossede, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Aplat(AplatDeTuile.Sol, colorId, sombre)));
            Assert.That(Teinte(Surface.RuePossedee, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Aplat(AplatDeTuile.Rue, colorId, sombre)));
            Assert.That(Teinte(Surface.TraitAuSol, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Aplat(AplatDeTuile.Sol, colorId, sombre, sousLeTraitInterne: true)));
            Assert.That(Teinte(Surface.TraitDansLaRue, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Aplat(AplatDeTuile.Rue, colorId, sombre, sousLeTraitInterne: true)));
            Assert.That(Teinte(Surface.Bord, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Bord(colorId, sombre)));
            Assert.That(Teinte(Surface.Cheveu, colorId, sombre), Is.EqualTo(CouleursDesTuiles.Cheveu(sombre)));
        }

        [Test]
        public void Sans_choix_les_trois_tuiles_sont_libres([Values] bool sombre)
        {
            Assert.That(Teinte(Surface.MurPossede, null, sombre), Is.EqualTo(CouleursDuFond.Hexadecimale(SurfaceDuFond.Mur, sombre)));
            Assert.That(Teinte(Surface.ToitPossede, null, sombre), Is.EqualTo(CouleursDuFond.Hexadecimale(SurfaceDuFond.ToitLibre, sombre)));
            foreach (var surface in new[] { Surface.SolPossede, Surface.RuePossedee, Surface.TraitAuSol, Surface.TraitDansLaRue, Surface.Bord, Surface.Cheveu })
                Assert.That(Teinte(surface, null, sombre), Is.Null, $"{surface} : le fond se voit");
        }

        // La table de la spec UX §3.2.
        [TestCase(false, new[] { "#EAE5D8", "#CCDCE4", "#FDFBF6", "#D7D2C5", "#E3E0D7" })]
        [TestCase(true, new[] { "#1B201B", "#142F3D", "#3C433C", "#171B17", "#2A302A" })]
        public void Le_fond_ne_depend_pas_de_la_couleur(bool sombre, string[] attendues)
        {
            foreach (var colorId in new int?[] { null, 1, 10 })
                Assert.That(new[] { Surface.Sol, Surface.Eau, Surface.Route, Surface.Mur, Surface.Toit }.Select(surface => Teinte(surface, colorId, sombre)), Is.EqualTo(attendues));
        }
    }
}
