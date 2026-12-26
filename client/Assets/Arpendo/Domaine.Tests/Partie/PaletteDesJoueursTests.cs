using System;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// La palette des joueurs, recopiée une à une de la table de la spec UX §3.1. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class PaletteDesJoueursTests
    {
        [TestCase(1, "#E9878A")]
        [TestCase(2, "#BD3216")]
        [TestCase(3, "#A6841D")]
        [TestCase(4, "#97C425")]
        [TestCase(5, "#007559")]
        [TestCase(6, "#56C4CA")]
        [TestCase(7, "#3B6DF4")]
        [TestCase(8, "#BE85F9")]
        [TestCase(9, "#773B95")]
        [TestCase(10, "#EB31A5")]
        public void Chaque_color_id_a_sa_couleur_a_son_rang(int colorId, string couleur)
        {
            Assert.That(PaletteDesJoueurs.Contient(colorId), Is.True);
            Assert.That(PaletteDesJoueurs.Hexadecimale(colorId), Is.EqualTo(couleur));
            Assert.That(PaletteDesJoueurs.Hexadecimales[colorId - 1], Is.EqualTo(couleur));
        }

        [TestCase(int.MinValue)]
        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(11)]
        public void Hors_de_1_a_10_il_n_y_a_pas_de_couleur(int colorId)
        {
            Assert.That(PaletteDesJoueurs.Contient(colorId), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => PaletteDesJoueurs.Hexadecimale(colorId));
        }
    }
}
