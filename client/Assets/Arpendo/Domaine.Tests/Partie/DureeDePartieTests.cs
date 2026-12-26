using System.Linq;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// L'ordre du sélecteur de durée et sa présélection (spec UX §5.1). Les paires durée → verrou sont
    /// épinglées par <c>contrats/durees-partie.json</c>, une table sans ordre
    /// (<c>Depot/DureesDePartieContratTests.cs</c>). Ce fichier tourne par <c>dotnet test</c> et en
    /// EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class DureeDePartieTests
    {
        // 30 min, 1 h, 2 h, 4 h, 24 h, 48 h, 1 semaine, 1 mois.
        [Test]
        public void Les_durees_sont_dans_l_ordre_du_selecteur()
        {
            Assert.That(DureeDePartie.Toutes.Select(duree => duree.Secondes),
                Is.EqualTo(new[] { 1800, 3600, 7200, 14400, 86400, 172800, 604800, 2592000 }));
        }

        [Test]
        public void La_preselection_est_24_h_l_une_des_durees()
        {
            Assert.That(DureeDePartie.Preselection.Secondes, Is.EqualTo(86400));
            Assert.That(DureeDePartie.Toutes.Contains(DureeDePartie.Preselection), Is.True);
        }
    }
}
