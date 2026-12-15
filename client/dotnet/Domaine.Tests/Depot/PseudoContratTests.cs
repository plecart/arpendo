using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Arpendo.Domaine.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Depot
{
    /// <summary>
    /// La table <c>contrats/pseudo.json</c>, appliquée au format du pseudo. Le serveur la lira aussi,
    /// mais n'en retiendra que valide ou non valide (#154) : chaque code garde ses valeurs, et la table
    /// rougit chez celui qu'elle contredit (ADR client-03, « Décision », point 4).
    /// </summary>
    public class PseudoContratTests
    {
        // Épinglé : sans lui, un cas retiré de la table passerait sans un mot.
        const int NombreDeCas = 33;

        // La `sortie` d'un cas, liée à la nature du verdict qu'elle nomme.
        static readonly IReadOnlyDictionary<string, NatureDuVerdict> Natures = new Dictionary<string, NatureDuVerdict>
        {
            { "valide", NatureDuVerdict.Valide },
            { "trop_court", NatureDuVerdict.TropCourt },
            { "trop_long", NatureDuVerdict.TropLong },
            { "hors_du_jeu", NatureDuVerdict.HorsDuJeu },
        };

        static IEnumerable<JsonElement> LesCas() => Contrats.Lire("pseudo.json").GetProperty("cas").EnumerateArray();

        static IEnumerable<TestCaseData> Cas() =>
            LesCas().Select(cas =>
                new TestCaseData(cas.GetProperty("entree").GetString(), cas.GetProperty("sortie").GetString())
                    .SetName(cas.GetProperty("nom").GetString()));

        [Test]
        public void La_table_porte_ses_cas_aux_noms_uniques()
        {
            var noms = LesCas().Select(cas => cas.GetProperty("nom").GetString()).ToList();

            Assert.That(noms.Count, Is.EqualTo(NombreDeCas));
            Assert.That(noms, Is.Unique);
        }

        // Chaque nature a son identifiant, et la table les emploie tous : un verdict qu'elle ne
        // saurait pas nommer, ou qu'aucun cas n'atteint, se voit ici.
        [Test]
        public void La_table_emploie_l_identifiant_de_chaque_nature_du_verdict()
        {
            Assert.That(Natures.Values, Is.EquivalentTo(Enum.GetValues(typeof(NatureDuVerdict))));
            Assert.That(LesCas().Select(cas => cas.GetProperty("sortie").GetString()).Distinct(), Is.EquivalentTo(Natures.Keys));
        }

        [TestCaseSource(nameof(Cas))]
        public void Le_format_du_pseudo_rend_la_sortie_du_cas(string entree, string sortie)
        {
            Assert.That(Pseudo.Valider(entree).Nature, Is.EqualTo(Natures[sortie]));
        }
    }
}
