using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>La paire action / annulation de la boîte modale et le retour Android (spec UX §2.6).</summary>
    public class ModaleTests
    {
        readonly Bouton _action = Bouton.DAction("Garder ce pseudo");
        readonly Bouton _annulation = Bouton.Secondaire("Modifier");
        PanneauDeTest _panneau;
        Calques _calques;
        int _actions;
        int _annulations;

        public ModaleTests()
        {
            _action.clicked += () => _actions++;
            _annulation.clicked += () => _annulations++;
        }

        [SetUp]
        public void Poser()
        {
            (_actions, _annulations) = (0, 0);
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
        }

        [TearDown]
        public void Retirer() => _panneau.Dispose();

        [Test]
        public void L_action_est_au_dessus_de_l_annulation()
        {
            var boite = Ouvrir(_annulation);
            Assert.That(boite.Query<Bouton>().ToList(), Is.EqualTo(new[] { _action, _annulation }));
        }

        [Test]
        public void Le_retour_appuie_l_annulation_sauf_boite_fermee()
        {
            var boite = Ouvrir(_annulation);
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 1)));

            boite.Fermer();
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 1)));
        }

        [Test]
        public void Sans_annulation_le_retour_ne_fait_rien()
        {
            var boite = Ouvrir(annulation: null);
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 0)));
        }

        [Test]
        public void En_cours_l_action_montre_son_indicateur_et_rien_ne_repond_plus()
        {
            var boite = Ouvrir(_annulation);
            boite.EnCours = true;
            Assert.That((_action.EnCours, _annulation.Actif), Is.EqualTo((true, false)));
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 0)));

            boite.EnCours = false;
            Assert.That((_action.EnCours, _annulation.Actif), Is.EqualTo((false, true)));
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 1)));
        }

        Modale Ouvrir(Bouton annulation)
        {
            var boite = new Modale("Ce pseudo sera définitif", "Corps", _action, annulation);
            boite.Ouvrir(_calques);
            return boite;
        }

        // Le panneau envoie le retour à l'élément qui a le focus.
        void Retour(Modale boite)
        {
            using var retour = NavigationCancelEvent.GetPooled();
            retour.target = _calques.panel.focusController.focusedElement ?? _calques;
            boite.SendEvent(retour);
        }
    }
}
