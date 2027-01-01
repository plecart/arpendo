using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>
    /// La boîte modale, ses deux formes, avec et sans mot à écrire : la paire action / annulation, le retour Android,
    /// l'envoi et son échec (spec UX §2.6).
    /// </summary>
    public class ModaleTests
    {
        const string Echec = "Le serveur ne répond pas.";

        readonly Bouton _action = Bouton.DAction("Action");
        readonly Bouton _annulation = Bouton.Texte("Annuler");
        readonly List<string> _annonces = new List<string>();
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
            _annonces.Clear();
            (_action.EnCours, _action.Actif, _annulation.Actif) = (false, true, true);
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
        }

        [TearDown]
        public void Retirer() => _panneau.Dispose();

        object Focus => _calques.panel.focusController.focusedElement;

        [Test]
        public void L_action_est_au_dessus_de_l_annulation([Values] bool avecMot)
        {
            var boite = Ouvrir(_annulation, avecMot);
            Assert.That(boite.Query<Bouton>().ToList(), Is.EqualTo(new[] { _action, _annulation }));
        }

        [Test]
        public void Le_retour_appuie_l_annulation_sauf_boite_fermee([Values] bool avecMot)
        {
            var boite = Ouvrir(_annulation, avecMot);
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
            var boite = Ouvrir(_annulation, avecMot: true);
            Saisie(boite).value = "supprimer";
            boite.EnCours = true;
            Assert.That((_action.EnCours, _annulation.Actif, Saisie(boite).enabledInHierarchy), Is.EqualTo((true, false, false)));
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 0)));

            boite.EnCours = false;
            Assert.That((_action.EnCours, _action.Actif, _annulation.Actif, Saisie(boite).enabledInHierarchy), Is.EqualTo((false, true, true, true)));
            Assert.That(Saisie(boite).value, Is.EqualTo("supprimer"), "le mot reste");
            Retour(boite);
            Assert.That((_actions, _annulations), Is.EqualTo((0, 1)));
        }

        [Test]
        public void Sans_mot_a_ecrire_l_action_repond_des_l_ouverture()
        {
            var boite = Ouvrir(_annulation);
            Assert.That((Saisie(boite), _action.Actif), Is.EqualTo(((TextField)null, true)));
        }

        // Ce qui vaut le mot est à MotAConfirmer, et à ses tests.
        [Test]
        public void L_action_attend_le_mot()
        {
            var boite = Ouvrir(_annulation, avecMot: true);
            Assert.That(_action.Actif, Is.False);
            foreach (var (saisie, actif) in new[] { ("supprime", false), ("Supprimer ", true), ("supprimera", false) })
            {
                Saisie(boite).value = saisie;
                Assert.That(_action.Actif, Is.EqualTo(actif), saisie);
            }
        }

        [Test]
        public void Chaque_ouverture_part_d_un_champ_vide_sans_echec_ni_focus_au_champ()
        {
            var boite = Ouvrir(_annulation, avecMot: true);
            Saisie(boite).value = "supprimer";
            boite.Echec = Echec;
            Saisie(boite).Focus();
            boite.Fermer();
            Assert.That(Focus, Is.Not.SameAs(Saisie(boite)), "le clavier se ferme avec la boîte");

            boite.Ouvrir(_calques);
            Assert.That((Saisie(boite).value, boite.Echec, _action.Actif, Focus), Is.EqualTo(("", "", false, (object)boite)));
        }

        [Test]
        public void Un_echec_s_annonce_et_s_efface_a_la_frappe_et_au_nouvel_envoi()
        {
            var boite = Ouvrir(_annulation, avecMot: true);
            boite.Echec = Echec;
            Assert.That(boite.Echec, Is.EqualTo(Echec));
            Saisie(boite).value = "supprimer";
            Assert.That(boite.Echec, Is.Empty, "à la frappe");

            boite.Echec = Echec;
            boite.EnCours = true;
            Assert.That(boite.Echec, Is.Empty, "au nouvel envoi");
            Assert.That(_annonces, Is.EqualTo(new[] { Echec, Echec }), "effacé, il ne s'annonce pas");
        }

        [Test]
        public void Le_lecteur_d_ecran_lit_la_boite_de_haut_en_bas_sans_balise()
        {
            Ouvrir(_annulation, avecMot: true);
            Assert.That(AssistiveSupport.activeHierarchy.rootNodes.Where(noeud => noeud.label.Length > 0).Select(noeud => noeud.label),
                Is.EqualTo(new[] { "Titre", "Corps", "Une", "Deux", "Écris supprimer pour confirmer", "Écris supprimer pour confirmer", "Action", "Annuler" }));
        }

        Modale Ouvrir(Bouton annulation, bool avecMot = false)
        {
            var boite = avecMot
                ? new Modale("Titre", "Corps", _action, annulation, new[] { "Une", "Deux" }, ("Écris {0} pour confirmer", "supprimer"), _annonces.Add)
                : new Modale("Titre", "Corps", _action, annulation);
            boite.Ouvrir(_calques);
            return boite;
        }

        static TextField Saisie(Modale boite) => boite.Q<TextField>();

        // Le panneau envoie le retour à l'élément qui a le focus.
        void Retour(Modale boite)
        {
            using var retour = NavigationCancelEvent.GetPooled();
            retour.target = (VisualElement)Focus ?? _calques;
            boite.SendEvent(retour);
        }
    }
}
