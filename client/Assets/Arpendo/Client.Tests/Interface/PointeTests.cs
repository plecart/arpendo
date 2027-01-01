using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>La surface en pointe d'un bouton (spec UX §1.3).</summary>
    public class PointeTests
    {
        [Test]
        public void Les_pointes_avancent_d_autant_quelle_que_soit_la_hauteur([Values(48f, 112f)] float hauteur)
        {
            Assert.That(Pointe.Sommets(new Vector2(328f, hauteur), 16f, 16f, 0f), Is.EqualTo(new[]
            {
                new Vector2(16f, 0f), new Vector2(312f, 0f), new Vector2(328f, hauteur / 2f),
                new Vector2(312f, hauteur), new Vector2(16f, hauteur), new Vector2(0f, hauteur / 2f),
            }));
        }

        // Le champ du code est droit à gauche ; la flèche emboîtée y est entaillée de ce dont le champ avance (§1.9).
        [TestCase(0f, 0f, 0f)]
        [TestCase(-16f, 0f, 16f)]
        public void Le_bord_gauche_est_droit_ou_entaille(float gauche, float epaule, float milieu)
        {
            var sommets = Pointe.Sommets(new Vector2(84f, 60f), gauche, 16f, 0f);
            Assert.That(new[] { sommets[4], sommets[5], sommets[0] }, Is.EqualTo(new[] { new Vector2(epaule, 60f), new Vector2(milieu, 30f), new Vector2(epaule, 0f) }));
            Assert.That(sommets[2], Is.EqualTo(new Vector2(84f, 30f)));
        }

        // Le contour se trace à une demi-épaisseur en dedans : aucun de ses bords ne sort de la surface.
        [Test]
        public void Un_retrait_rentre_les_six_bords_de_la_meme_distance([Values(16f, 0f, -16f)] float gauche)
        {
            var taille = new Vector2(328f, 48f);
            var (bords, rentres) = (Pointe.Sommets(taille, gauche, 16f, 0f), Pointe.Sommets(taille, gauche, 16f, 1f));
            for (var rang = 0; rang < 6; rang++)
            {
                var (depart, arete) = (bords[rang], (bords[(rang + 1) % 6] - bords[rang]).normalized);
                var ecarts = new[] { rentres[rang], rentres[(rang + 1) % 6] }.Select(sommet => arete.x * (sommet - depart).y - arete.y * (sommet - depart).x);
                Assert.That(ecarts, Is.All.EqualTo(1f).Within(0.001f), $"bord {rang}");
            }
        }
    }
}
