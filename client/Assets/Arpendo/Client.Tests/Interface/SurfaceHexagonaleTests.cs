using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>L'hexagone d'un joueur et des boutons de la carte (spec UX §1.3).</summary>
    public class SurfaceHexagonaleTests
    {
        static readonly Vector2 Taille = new Vector2(54f, 62f);

        [Test]
        public void Il_remplit_son_rectangle_la_pointe_en_haut()
        {
            Assert.That(SurfaceHexagonale.Sommets(Taille, 0f), Is.EqualTo(new[]
            {
                new Vector2(27f, 0f), new Vector2(54f, 15.5f), new Vector2(54f, 46.5f), new Vector2(27f, 62f), new Vector2(0f, 46.5f), new Vector2(0f, 15.5f),
            }));
        }

        // 62 pour 54 n'est régulier qu'à un demi-pour-cent près : ses bords obliques aussi.
        [Test]
        public void Un_retrait_rentre_les_six_bords_de_la_meme_distance()
        {
            var (bords, rentres) = (SurfaceHexagonale.Sommets(Taille, 0f), SurfaceHexagonale.Sommets(Taille, 2f));
            for (var rang = 0; rang < 6; rang++)
            {
                var (depart, arete) = (bords[rang], (bords[(rang + 1) % 6] - bords[rang]).normalized);
                var ecarts = new[] { rentres[rang], rentres[(rang + 1) % 6] }.Select(sommet => arete.x * (sommet - depart).y - arete.y * (sommet - depart).x);
                Assert.That(ecarts, Is.All.EqualTo(2f).Within(0.02f), $"bord {rang}");
            }
        }
    }
}
