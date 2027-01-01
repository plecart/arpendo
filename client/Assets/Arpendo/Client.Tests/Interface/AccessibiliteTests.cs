using System;
using System.Linq;
using System.Reflection;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Les nœuds que l'interface donne au lecteur d'écran.</summary>
    public class AccessibiliteTests
    {
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();

        [Test]
        public void Le_noeud_d_un_texte_suit_son_contenu()
        {
            var texte = new Texte(Texte.Corps, "avant");
            using var panneau = new PanneauDeTest(texte);
            var noeud = Accessibilite.AjouterLeTexte(_hierarchie, texte);
            Assert.That((noeud.role, noeud.label), Is.EqualTo((AccessibilityRole.StaticText, "avant")));

            texte.text = "après";
            Assert.That(noeud.label, Is.EqualTo("après"));
        }

        [Test]
        public void Un_trait_d_union_conditionnel_ne_se_lit_pas()
        {
            Assert.That(Bouton.DAction("définitive\u00ADment").AjouterA(_hierarchie).label, Is.EqualTo("définitivement"));
        }

        [Test]
        public void Activer_le_noeud_d_un_bouton_l_appuie_sauf_desactive()
        {
            var bouton = Bouton.DAction("Réessayer");
            using var panneau = new PanneauDeTest(bouton);
            var appuis = 0;
            bouton.clicked += () => appuis++;
            var noeud = bouton.AjouterA(_hierarchie);
            Assert.That((noeud.role, noeud.label, noeud.state), Is.EqualTo((AccessibilityRole.Button, "Réessayer", AccessibilityState.None)));

            Assert.That(Activer(noeud), Is.True);
            Assert.That(appuis, Is.EqualTo(1));

            bouton.Actif = false;
            Assert.That(noeud.state, Is.EqualTo(AccessibilityState.Disabled));
            Assert.That(Activer(noeud), Is.False);
            Assert.That(appuis, Is.EqualTo(1));
        }

        // Le bouton de connexion se désactive dans l'appui même (Bouton.EnCours) : l'appui a eu lieu.
        [Test]
        public void Un_appui_qui_desactive_le_bouton_reste_un_appui()
        {
            var bouton = Bouton.DAction("Se connecter");
            using var panneau = new PanneauDeTest(bouton);
            bouton.clicked += () => bouton.EnCours = true;
            var noeud = bouton.AjouterA(_hierarchie);

            Assert.That(Activer(noeud), Is.True);
            Assert.That(noeud.state, Is.EqualTo(AccessibilityState.Disabled));
        }

        // Le bandeau du démarrage est dans deux hiérarchies, celle de l'attente et celle de Connexion.
        [Test]
        public void Un_bouton_dans_deux_hierarchies_y_annonce_son_activite()
        {
            var bouton = Bouton.Texte("Réessayer");
            var noeuds = new[] { bouton.AjouterA(_hierarchie), bouton.AjouterA(new AccessibilityHierarchy()) };

            bouton.Actif = false;
            Assert.That(noeuds.Select(noeud => noeud.state), Is.All.EqualTo(AccessibilityState.Disabled));
        }

        // Seul le lecteur d'écran lève l'événement `invoked` d'un nœud ; ici, sa réflexion.
        static bool Activer(AccessibilityNode noeud)
        {
            var invoque = (Func<bool>)typeof(AccessibilityNode).GetField(nameof(AccessibilityNode.invoked), BindingFlags.NonPublic | BindingFlags.Instance).GetValue(noeud);
            return invoque();
        }
    }
}
