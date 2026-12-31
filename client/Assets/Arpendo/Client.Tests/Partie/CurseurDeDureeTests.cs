using System;
using System.Reflection;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine.Accessibility;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>Le cran sous le doigt, et ce que le lecteur d'écran lit et fait du curseur (spec UX §5.1).</summary>
    public class CurseurDeDureeTests
    {
        [TestCase(0f, 0)]
        [TestCase(49f, 0)]
        [TestCase(51f, 1)]
        [TestCase(649f, 6)]
        [TestCase(700f, 7)]
        [TestCase(-80f, 0)]
        [TestCase(900f, 7)]
        public void Le_cran_est_le_plus_proche_et_les_extremites_au_dela_du_rail(float abscisse, int attendu)
        {
            Assert.That(CurseurDeDuree.CranLePlusProche(abscisse, 700f, 8), Is.EqualTo(attendu));
        }

        [Test]
        public void Le_lecteur_d_ecran_lit_la_duree_en_toutes_lettres_et_l_incremente()
        {
            var (curseur, hierarchie) = (new CurseurDeDuree(Textes.Fr), new AccessibilityHierarchy());
            curseur.DureeChoisie += duree => curseur.Duree = duree;
            curseur.AjouterA(hierarchie);
            Assert.That(hierarchie.rootNodes[0].label, Is.EqualTo("Créer ta partie"));
            var noeud = hierarchie.rootNodes[1];
            Assert.That((noeud.role, noeud.label, noeud.value), Is.EqualTo((AccessibilityRole.Slider, "Durée de la partie", "24 heures")));

            Lever(noeud, nameof(AccessibilityNode.incremented));
            Assert.That(noeud.value, Is.EqualTo("48 heures"));
            Lever(noeud, nameof(AccessibilityNode.decremented));
            Lever(noeud, nameof(AccessibilityNode.decremented));
            Assert.That((noeud.value, curseur.Duree.Secondes), Is.EqualTo(("4 heures", 4 * 3600)));
        }

        // Le curseur affiche ce qu'on lui donne : qui le tient peut refuser un geste.
        [Test]
        public void Une_duree_refusee_reste_celle_d_avant()
        {
            var (curseur, hierarchie) = (new CurseurDeDuree(Textes.Fr), new AccessibilityHierarchy());
            curseur.AjouterA(hierarchie);
            Lever(hierarchie.rootNodes[1], nameof(AccessibilityNode.incremented));
            Assert.That((curseur.Duree, hierarchie.rootNodes[1].value), Is.EqualTo((DureeDePartie.Preselection, "24 heures")));
        }

        // Seul le lecteur d'écran lève les événements d'un nœud ; ici, sa réflexion.
        static void Lever(AccessibilityNode noeud, string evenement) =>
            ((Action)typeof(AccessibilityNode).GetField(evenement, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(noeud))();
    }
}
