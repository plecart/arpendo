using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>La géométrie de l'hexagone de l'interface (spec UX §1.3).</summary>
    public class HexagoneTests
    {
        [Test]
        public void Ses_six_cotes_sont_egaux_et_l_allongement_ne_change_que_les_deux_verticaux()
        {
            float[] Cotes(float allongement)
            {
                var sommets = Hexagone.Sommets(new Vector2(5f, 3f), 26f, allongement);
                return sommets.Select((sommet, rang) => Vector2.Distance(sommet, sommets[(rang + 1) % 6])).ToArray();
            }

            Assert.That(Cotes(0f), Is.All.EqualTo(15.011f).Within(0.001f));
            Assert.That(Cotes(4f).Select(cote => cote - 15.011f), Is.EqualTo(new[] { 0f, 4f, 0f, 0f, 4f, 0f }).Within(0.001f));
        }

        // Dans son rectangle de 52 × 60 : la pointe, l'épaule, le milieu d'un côté, et juste au-delà.
        [TestCase(26f, 0.1f, true)]
        [TestCase(0.1f, 30f, true)]
        [TestCase(1f, 15.8f, true)]
        [TestCase(13f, 8f, true)]
        [TestCase(13f, 7f, false)]
        [TestCase(1f, 1f, false)]
        [TestCase(51f, 59f, false)]
        [TestCase(-1f, 30f, false)]
        [TestCase(26f, 61f, false)]
        public void Il_contient_ce_que_ses_bords_entourent(float x, float y, bool dedans) =>
            Assert.That(Hexagone.Contient(new Vector2(x, y), 52f), Is.EqualTo(dedans));

        [Test]
        public void Une_droite_en_garde_un_cote_tout_ou_rien()
        {
            var carre = new[] { Vector2.zero, new Vector2(4f, 0f), new Vector2(4f, 4f), new Vector2(0f, 4f) };
            Assert.That(Hexagone.Couper(carre, Vector2.right, 1f), Is.EqualTo(new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(1f, 4f), new Vector2(0f, 4f) }));
            Assert.That(Hexagone.Couper(carre, Vector2.right, 4f), Is.EqualTo(carre));
            Assert.That(Hexagone.Couper(carre, Vector2.right, -1f), Is.Empty);
        }
    }
}
