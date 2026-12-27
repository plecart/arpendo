using System.Linq;
using Arpendo.Client.Partie;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>Le tour des trois hexagones de l'aperçu (spec UX §3.3, §5.3).</summary>
    public class ApercuDeLaCouleurTests
    {
        [Test]
        public void Le_contour_suit_douze_aretes_exterieures_du_meme_cote_et_enclot_trois_hexagones()
        {
            var sommets = ApercuDeLaCouleur.Contour(new Vector2(50f, 40f), 20f);
            var suivants = sommets.Skip(1).Append(sommets[0]).ToArray();
            var aretes = sommets.Zip(suivants, (un, autre) => Vector2.Distance(un, autre)).ToArray();
            Assert.That(aretes, Is.EqualTo(Enumerable.Repeat(20f, 12)).Within(0.001f));

            // L'aire du tour : un sommet mal rangé la croiserait.
            var aire = sommets.Zip(suivants, (un, autre) => un.x * autre.y - autre.x * un.y).Sum() / 2f;
            Assert.That(aire, Is.EqualTo(3f * 1.5f * Mathf.Sqrt(3f) * 400f).Within(0.1f));
            Assert.That((sommets.Min(sommet => sommet.y), sommets.Max(sommet => sommet.y)), Is.EqualTo((0f, 70f)));
        }
    }
}
