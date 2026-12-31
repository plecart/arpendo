using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// Le choix du pseudo, de la frappe à la séquence à reprendre, sur un faux relais et une fausse
    /// tentative HTTP derrière le client du compte. Le test tient l'heure et le réseau, et appelle
    /// <see cref="PiloteDuPseudo.Tic"/> à la place du planificateur.
    /// </summary>
    public class PiloteDuPseudoTests
    {
        const string Aide = "3 à 16 caractères, lettres, chiffres, tiret et souligné.";
        // Affiché, puis annoncé : la coche suffit à l'écran.
        const string Definitif = "Définitif", Disponible = "Alex est disponible";
        const string Pris = "Alex est déjà pris.";
        const string Injoignable = "Le serveur ne répond pas.";
        const string Continuer = "Continuer", Reessayer = "Réessayer";

        FauxRelais _relais;
        FausseTentative _serveur;
        PanneauDeTest _panneau;
        PiloteDuPseudo _pilote;
        TimeSpan _maintenant;
        bool _reseauPresent;
        List<string> _annonces;
        int _reprises;

        [SetUp]
        public void Arriver()
        {
            _relais = new FauxRelais { Reponse = new Jeton("jeton", 1) };
            // Le même corps vaut pour les deux lectures : un compte sans pseudo, et un pseudo disponible.
            _serveur = new FausseTentative { Corps = @"{""id"":""compte-1"",""disponible"":true}" };
            (_maintenant, _reseauPresent, _reprises) = (TimeSpan.FromMinutes(1), true, 0);
            _annonces = new List<string>();
            var client = new ClientHttp(_serveur, new Reprises(_ => Task.CompletedTask), 42);
            _pilote = new PiloteDuPseudo(Textes.Fr, new ClientDuCompte(new ClientAuthentifie(_relais, client, "https://api.example")),
                () => _reseauPresent, () => _maintenant, _annonces.Add);
            _pilote.SequenceAReprendre += () => _reprises++;
            _panneau = new PanneauDeTest(_pilote.Ecran);
            _pilote.Arriver();
        }

        [TearDown]
        public void Ranger() => _panneau.Dispose();

        [Test]
        public void Le_pseudo_tape_verifie_et_enregistre_rend_la_main_a_la_sequence()
        {
            Assert.That((Message, Le(Continuer).Actif), Is.EqualTo((Aide, false)));

            Taper("Alex", inactivite: 399);
            Assert.That((Message, _serveur.Requetes.Count), Is.EqualTo((Aide, 0)));
            Patienter(1);
            Assert.That((Message, Le(Continuer).Actif), Is.EqualTo((Definitif, true)));

            Toucher(Continuer);
            Assert.That(_serveur.Envoyes, Is.EqualTo(new[] { @"PUT {""pseudo"":""Alex""}" }));
            Assert.That(_reprises, Is.EqualTo(1));
        }

        [Test]
        public void Un_refus_a_l_enregistrement_se_dit_au_champ()
        {
            Taper("Alex");
            (_serveur.Statut, _serveur.Corps) = (409, @"{""detail"":{""code"":""pseudo_indisponible""}}");
            Toucher(Continuer);
            Assert.That((Message, Le(Continuer).Actif, _reprises), Is.EqualTo((Pris, false, 0)));
            Assert.That(_annonces, Is.EqualTo(new[] { Disponible, Pris }), "un verdict s'annonce une fois");
        }

        // Le clavier ne réserve jamais un pseudo : il ne rend que le verdict du format (#250, décision 2).
        [Test]
        public void La_validation_du_clavier_n_envoie_rien([Values] bool toucheDAction)
        {
            Taper("Al", inactivite: 0);
            Valider(toucheDAction);
            Assert.That(Message, Is.EqualTo("Il faut au moins 3 caractères."));

            Taper("Alex");
            Valider(toucheDAction);
            Assert.That((Message, Le(Continuer).Actif), Is.EqualTo((Definitif, true)));
            Assert.That(_serveur.Envoyes, Is.Empty);
        }

        [Test]
        public void Hors_ligne_rien_ne_part_sous_le_bandeau_et_la_verification_suit_le_retour_du_reseau()
        {
            _reseauPresent = false;
            Taper("Alex");
            Assert.That((Message, Le(Continuer).Actif, _serveur.Requetes.Count), Is.EqualTo(("Ton pseudo sera vérifié au retour du réseau.", false, 0)));
            Assert.That(_pilote.Conditions.Keys, Is.EqualTo(new[] { ConditionDuBandeau.PasDeReseau }));

            _reseauPresent = true;
            _pilote.Tic();
            Assert.That((Message, _pilote.Conditions.Count), Is.EqualTo((Definitif, 0)));
            Assert.That(_annonces, Is.EqualTo(new[] { "Ton pseudo sera vérifié au retour du réseau.", Disponible }));
        }

        [Test]
        public void Une_exception_se_journalise_par_sa_classe_et_reessayer_reprend()
        {
            _relais.Exception = new InvalidOperationException("jeton-secret");
            LogAssert.Expect(LogType.Error, "choix du pseudo : InvalidOperationException");
            Taper("Alex");
            Assert.That((Message, Affiche(Reessayer)), Is.EqualTo((Injoignable, true)));

            _relais.Exception = null;
            Toucher(Reessayer);
            Assert.That((Message, Affiche(Reessayer)), Is.EqualTo((Definitif, false)));
        }

        string Message => _pilote.Ecran.Champ.Message;

        Bouton Le(string libelle) => _pilote.Ecran.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        bool Affiche(string libelle) => Le(libelle).style.display != DisplayStyle.None;

        void Toucher(string libelle) => Le(libelle).Appuyer();

        // La touche d'action du clavier logiciel, ou la soumission de navigation.
        void Valider(bool toucheDAction)
        {
            using var validation = toucheDAction ? (EventBase)KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None) : NavigationSubmitEvent.GetPooled();
            validation.target = _pilote.Ecran.Champ.Saisie;
            validation.target.SendEvent(validation);
        }

        void Taper(string pseudo, int inactivite = 400)
        {
            _pilote.Ecran.Champ.Saisie.value = pseudo;
            Patienter(inactivite);
        }

        void Patienter(int ms)
        {
            _maintenant += TimeSpan.FromMilliseconds(ms);
            _pilote.Tic();
        }
    }
}
