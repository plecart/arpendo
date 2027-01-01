using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>L'hexagone dessiné d'un joueur et des boutons de la carte (spec UX §1.3).</summary>
    public class SurfaceHexagonaleTests
    {
        static readonly Vector2 Taille = new Vector2(54f, 62f);

        [Test]
        public void Un_retrait_rentre_les_six_bords_de_la_meme_distance()
        {
            var (bords, rentres) = (SurfaceHexagonale.Sommets(Taille, 0f), SurfaceHexagonale.Sommets(Taille, 2f));
            for (var rang = 0; rang < 6; rang++)
            {
                var (depart, arete) = (bords[rang], (bords[(rang + 1) % 6] - bords[rang]).normalized);
                var ecarts = new[] { rentres[rang], rentres[(rang + 1) % 6] }.Select(sommet => arete.x * (sommet - depart).y - arete.y * (sommet - depart).x);
                Assert.That(ecarts, Is.All.EqualTo(2f).Within(1e-3f), $"bord {rang}");
            }
        }
    }
}
