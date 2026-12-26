using System.Linq;
using Arpendo.Domaine.Partie;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/durees-partie.json</c>, appliquée aux durées de partie et à leur verrou de vol
    /// (cadrage §4.2). Le serveur l'applique aux siennes (<c>api/tests/test_durees.py</c>) : une durée
    /// ajoutée, retirée ou changée d'un seul côté rougit, un verrou changé aussi (ADR client-03,
    /// « Décision », point 4).
    /// </summary>
    public class DureesDePartieContratTests
    {
        // Épinglé : sans lui, une durée retirée des deux côtés passerait sans un mot.
        const int NombreDeDurees = 8;

        [Test]
        public void La_table_porte_les_durees_du_domaine_et_leur_verrou()
        {
            var table = Contrats.Lire("durees-partie.json").GetProperty("verrous").EnumerateObject()
                .Select(paire => (paire.Name, paire.Value.GetInt32())).ToList();

            Assert.That(table.Count, Is.EqualTo(NombreDeDurees));
            Assert.That(DureeDePartie.Toutes.Select(duree => (duree.Secondes.ToString(), duree.VerrouSecondes)), Is.EquivalentTo(table));
        }
    }
}
