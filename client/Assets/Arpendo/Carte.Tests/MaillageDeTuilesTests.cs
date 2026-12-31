using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// Les sommets d'un paquet de tuiles, au triangle près, et les tampons qui servent d'un paquet à l'autre.
    /// </summary>
    public class MaillageDeTuilesTests
    {
        // Un rectangle de 4 km sur 2, un sommet de plus au milieu du côté nord : son centre est à 1,2 km du côté sud.
        static readonly TuileDessinee ACinqCotes = new TuileDessinee(
            0, aPrendre: false, 7, new[] { (-2000f, -1000f), (2000f, -1000f), (2000f, 1000f), (0f, 1000f), (-2000f, 1000f) },
            new[] { TraitDeTuile.Bord, TraitDeTuile.Interne, TraitDeTuile.Tirete, TraitDeTuile.Rien, TraitDeTuile.Bord });

        static readonly TuileDessinee APrendre = new TuileDessinee(
            0, aPrendre: true, null, new[] { (0f, 0f), (3000f, 0f), (3000f, 3000f) }, Enumerable.Repeat(TraitDeTuile.Tirete, 3).ToArray());

        MaillageDeTuiles _sommets;
        Mesh _maillage;

        [SetUp]
        public void Installer() => (_sommets, _maillage) = (new MaillageDeTuiles(), new Mesh());

        [TearDown]
        public void Ranger() => Object.DestroyImmediate(_maillage);

        [Test]
        public void Une_tuile_a_cinq_cotes_fait_cinq_triangles_du_centre_a_chaque_cote()
        {
            _sommets.Remplir(_maillage, Paquet(ACinqCotes));

            Assert.That(_maillage.vertexCount, Is.EqualTo(15));
            // Le premier triangle, au côté sud : à gauche le côté ouest, à droite le côté est.
            var (positions, places) = (_maillage.vertices, Places(_maillage));
            var attendus = new[]
            {
                (new Vector3(0f, 0f, 0.2f), new Vector4(2f, 1.2f, 2f, 0f)),
                (new Vector3(-2f, 0f, -1f), new Vector4(0f, 0f, 4f, -0.5f)),
                (new Vector3(2f, 0f, -1f), new Vector4(4f, 0f, 0f, 0.5f)),
            };
            for (var rang = 0; rang < attendus.Length; rang++)
            {
                Assert.That(Vector3.Distance(positions[rang], attendus[rang].Item1), Is.Zero.Within(1e-6f), $"position {rang}");
                Assert.That(Vector4.Distance(places[rang], attendus[rang].Item2), Is.Zero.Within(1e-6f), $"distances {rang}");
            }

            // Le trait du côté d'avant, le sien, celui d'après.
            Assert.That(_maillage.colors32.Where((_, rang) => rang % 3 == 0), Is.EqualTo(new[]
            {
                new Color32(7, 255, 255, 0), new Color32(7, 255, 0, 255), new Color32(7, 0, 255, 0),
                new Color32(7, 255, 0, 255), new Color32(7, 0, 255, 255),
            }));
        }

        [Test]
        public void Les_tuiles_a_prendre_passent_devant_et_chaque_sommet_ne_sert_qu_une_fois()
        {
            _sommets.Remplir(_maillage, Paquet(ACinqCotes, APrendre));

            Assert.That(_maillage.GetIndices(0), Is.EqualTo(Enumerable.Range(0, 9)));
            Assert.That(_maillage.GetIndices(1), Is.EqualTo(Enumerable.Range(9, 15)));
            Assert.That(_maillage.colors32.Select(genre => genre.r), Is.EqualTo(Enumerable.Repeat((byte)0, 9).Concat(Enumerable.Repeat((byte)7, 15))));
        }

        [Test]
        public void Un_paquet_ne_garde_rien_du_precedent()
        {
            var grand = Paquet(ACinqCotes, APrendre, ACinqCotes);
            foreach (var paquet in new[] { Paquet(), Paquet(APrendre), grand, Paquet(ACinqCotes), Paquet(), grand })
            {
                _sommets.Remplir(_maillage, paquet);
                var seul = new Mesh();
                new MaillageDeTuiles().Remplir(seul, paquet);

                Assert.That(Contenu(_maillage), Is.EqualTo(Contenu(seul)));
                Object.DestroyImmediate(seul);
            }
        }

        [Test]
        public void Refaire_un_paquet_n_alloue_rien()
        {
            var paquet = Paquet(ACinqCotes, APrendre);
            _sommets.Remplir(_maillage, paquet);

            Assert.That(() => _sommets.Remplir(_maillage, paquet), Is.Not.AllocatingGCMemory());
        }

        static PaquetDeTuiles Paquet(params TuileDessinee[] tuiles) => new PaquetDeTuiles(default, tuiles);

        static List<Vector4> Places(Mesh maillage)
        {
            var places = new List<Vector4>();
            maillage.GetUVs(0, places);
            return places;
        }

        static object[] Contenu(Mesh maillage) => new object[]
        {
            maillage.vertices, Places(maillage), maillage.colors32, maillage.GetIndices(0), maillage.GetIndices(1),
        };
    }
}
