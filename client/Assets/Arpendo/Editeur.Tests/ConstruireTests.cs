using NUnit.Framework;

namespace Arpendo.Editeur.Tests
{
    /// <summary>
    /// Les deux refus de la build (ADR client-02, décision 4.11), et le cas où elle part.
    /// </summary>
    public class ConstruireTests
    {
        [Test]
        public void Sans_le_symbole_Mapbox_la_build_est_refusee()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: false, fichierJetonPresent: false), Is.Not.Null.And.Contains("ARPENDO_MAPBOX"));
        }

        [Test]
        public void Avec_le_fichier_de_jeton_la_build_est_refusee()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: true, fichierJetonPresent: true), Is.Not.Null.And.Contains("MapboxConfiguration.txt"));
        }

        [Test]
        public void Avec_le_symbole_et_sans_fichier_de_jeton_la_build_part()
        {
            Assert.That(Construire.MotifDeRefus(symboleMapboxDefini: true, fichierJetonPresent: false), Is.Null);
        }
    }
}
