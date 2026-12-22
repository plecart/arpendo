using System;
using System.Reflection;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine.Accessibility;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Ce que la pile de calques offre au lecteur d'écran.</summary>
    public class CalquesTests
    {
        readonly AccessibilityHierarchy _ecran = new AccessibilityHierarchy();
        readonly AccessibilityHierarchy _modale = new AccessibilityHierarchy();
        PanneauDeTest _panneau;
        Calques _calques;

        [SetUp]
        public void Poser()
        {
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
        }

        [TearDown]
        public void Retirer() => _panneau.Dispose();

        [Test]
        public void Le_calque_le_plus_haut_est_seul_offert_et_celui_du_dessous_change_sans_le_remplacer()
        {
            _calques.Offrir(Calque.Modale, _modale);
            _calques.Offrir(Calque.Ecran, _ecran);
            Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(_modale));

            _calques.Offrir(Calque.Modale, null);
            Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(_ecran));

            _calques.Offrir(Calque.Ecran, null);
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
        }

        // Unity retire la hiérarchie active quand le lecteur s'éteint.
        [Test]
        public void Le_lecteur_d_ecran_qui_s_allume_retrouve_la_hierarchie_offerte()
        {
            _calques.Offrir(Calque.Ecran, _ecran);
            _calques.Offrir(Calque.Modale, _modale);
            AssistiveSupport.activeHierarchy = null;
            Basculer(allume: false);
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);

            Basculer(allume: true);
            Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(_modale));
        }

        [Test]
        public void Une_pile_retiree_n_offre_plus_rien_et_ne_suit_plus_le_lecteur_d_ecran()
        {
            _calques.Offrir(Calque.Ecran, _ecran);
            _calques.RemoveFromHierarchy();
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);

            Basculer(allume: true);
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
        }

        // Seul le système allume le lecteur d'écran ; ici, l'événement qu'il lève.
        static void Basculer(bool allume)
        {
            var evenement = typeof(AssistiveSupport).GetField(nameof(AssistiveSupport.screenReaderStatusChanged), BindingFlags.NonPublic | BindingFlags.Static);
            ((Action<bool>)evenement.GetValue(null))?.Invoke(allume);
        }
    }
}
