using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>Le contenu des Paramètres, au Menu et en partie (spec UX §8).</summary>
    public class VueDesParametresTests
    {
        static readonly string[] Communes = { "Permissions", "Confidentialité", "Conditions d'utilisation", "Signaler un joueur" };

        static readonly TestCaseData[] Contextes =
        {
            new TestCaseData(false, new[] { "Se déconnecter de Google", "Supprimer mon compte" }).SetName("Au Menu"),
            new TestCaseData(true, new string[0]).SetName("En partie"),
        };

        [TestCaseSource(nameof(Contextes))]
        public void Les_lignes_se_lisent_de_haut_en_bas(bool enPartie, string[] propres)
        {
            var hierarchie = new AccessibilityHierarchy();
            var vue = new VueDesParametres(Textes.Fr, enPartie, "1.0");
            vue.Identifier("Théo", "theo@gmail.com");
            vue.AjouterA(hierarchie);
            Assert.That(hierarchie.rootNodes.Select(noeud => noeud.label).Where(libelle => libelle.Length > 0),
                Is.EqualTo(new[] { "Théo", "theo@gmail.com" }.Concat(Communes).Concat(propres).Append("Version 1.0")));
        }

        [Test]
        public void Chaque_lien_porte_sa_fleche_et_l_action_de_suppression_n_en_a_pas([Values] bool enPartie)
        {
            var vue = new VueDesParametres(Textes.Fr, enPartie, "1.0");
            var fleches = vue.Query<Bouton>().Where(ligne => ligne.Query<Icone>().ToList().Any(icone => icone.text == Icone.Sortie)).ToList().Select(ligne => ligne.Libelle);
            Assert.That(fleches, Is.EqualTo(Communes.Skip(1)));
        }

        [Test]
        public void Supprimer_mon_compte_leve_sa_ligne()
        {
            var touchees = new List<LigneDesParametres>();
            var vue = new VueDesParametres(Textes.Fr, enPartie: false, "1.0");
            using var panneau = new PanneauDeTest(vue);
            vue.LigneTouchee += touchees.Add;
            vue.Query<Bouton>().Where(ligne => ligne.Libelle == "Supprimer mon compte").First().Appuyer();
            Assert.That(touchees, Is.EqualTo(new[] { LigneDesParametres.Suppression }));
        }

        [Test]
        public void Sans_adresse_connue_sa_ligne_est_absente()
        {
            var vue = new VueDesParametres(Textes.Fr, enPartie: false, "1.0");
            vue.Identifier("Théo", null);
            Assert.That(vue.Q(className: "parametres__adresse").style.display.value, Is.EqualTo(DisplayStyle.None));
        }
    }
}
