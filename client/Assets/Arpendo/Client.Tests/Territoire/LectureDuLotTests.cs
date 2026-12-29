using System;
using System.Linq;
using Arpendo.Client.Territoire;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Territoire
{
    /// <summary>La lecture de la réponse d'un lot de positions (<c>api/README.md</c>, « Territoire »).</summary>
    public class LectureDuLotTests
    {
        const string UneCapture = @"{""cell"":""8a1fb4662b17fff"",""captured_at"":""2026-12-27T09:59:55Z""}";

        static string Reponse(string captures = UneCapture, string tropRapide = "false", string tuiles = "1", string score = "100") =>
            $@"{{""captures"":[{captures}],""trop_rapide"":{tropRapide},""tuiles"":{tuiles},""score"":{score}}}";

        [Test]
        public void Une_reponse_se_lit_avec_l_instant_qu_elle_couvre()
        {
            var lot = LectureDuLot.Lire(5000, Reponse());

            Assert.That((lot.JusquaMs, lot.TropRapide, lot.Tuiles, lot.Score), Is.EqualTo((5000L, false, 1, 100)));
            Assert.That(lot.Captures.Select(capture => (capture.Tuile, capture.Heure)),
                Is.EqualTo(new[] { ("8a1fb4662b17fff", new DateTimeOffset(2026, 12, 27, 9, 59, 55, TimeSpan.Zero)) }));
        }

        [Test]
        public void Un_lot_qui_ne_prend_rien_se_lit_a_zero()
        {
            var lot = LectureDuLot.Lire(5000, Reponse("", "true", "0", "0"));

            Assert.That((lot.Captures.Count, lot.TropRapide, lot.Tuiles, lot.Score), Is.EqualTo((0, true, 0, 0)));
        }

        // Aucun objet, puis chaque champ absent, à null ou hors de ses valeurs.
        static readonly string[] Illisibles =
        {
            "", "[", "[]", "null", "{}",
            @"{""trop_rapide"":false,""tuiles"":1,""score"":100}",
            @"{""captures"":[],""tuiles"":1,""score"":100}",
            @"{""captures"":[],""trop_rapide"":false,""score"":100}",
            @"{""captures"":[],""trop_rapide"":false,""tuiles"":1}",
            Reponse(tropRapide: "null"), Reponse(tropRapide: @"""oui"""), Reponse(tuiles: "-2"), Reponse(score: "-2"),
            Reponse(UneCapture + ",null"), Reponse(@"{""captured_at"":""2026-12-27T09:59:55Z""}"),
            Reponse(@"{""cell"":""8a1fb4662b17fff""}"), Reponse(@"{""cell"":""8a1fb4662b17fff"",""captured_at"":""hier""}"),
        };

        [TestCaseSource(nameof(Illisibles))]
        public void Une_reponse_illisible_ne_rend_pas_de_lot(string reponse)
        {
            Assert.That(LectureDuLot.Lire(5000, reponse), Is.Null);
        }
    }
}
