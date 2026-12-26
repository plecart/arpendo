using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Tests.Reseau;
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
        const string Disponible = "Alex est disponible.";
        const string Pris = "Alex est déjà pris.";
        const string Injoignable = "Le serveur ne répond pas.";
        const string Continuer = "Continuer", Garder = "Garder ce pseudo", Modifier = "Modifier", Reessayer = "Réessayer";

        FauxRelais _relais;
        FausseTentative _serveur;
        Calques _calques;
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
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
            (_maintenant, _reseauPresent, _reprises) = (TimeSpan.FromMinutes(1), true, 0);
            _annonces = new List<string>();
            var client = new ClientHttp(_serveur, new Reprises(_ => Task.CompletedTask), 42);
            _pilote = new PiloteDuPseudo(_calques, Textes.Fr, new ClientDuCompte(_relais, client, "https://api.example"),
                () => _reseauPresent, () => _maintenant, _annonces.Add);
            _pilote.SequenceAReprendre += () => _reprises++;
            _calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver();
        }

        [TearDown]
        public void Ranger() => _panneau.Dispose();

        [Test]
        public void Le_pseudo_tape_verifie_confirme_et_enregistre_rend_la_main_a_la_sequence()
        {
            Assert.That((Message, Le(Continuer).Actif), Is.EqualTo((Aide, false)));

            Taper("Alex", inactivite: 399);
            Assert.That((Message, _serveur.Requetes.Count), Is.EqualTo((Aide, 0)));
            Patienter(1);
            Assert.That((Message, Le(Continuer).Actif), Is.EqualTo((Disponible, true)));

            Toucher(Continuer);
            Assert.That(CorpsDeLaBoite, Is.EqualTo("Tu ne pourras plus changer Alex. Vérifie l'orthographe."));
            Toucher(Garder);
            Assert.That(_serveur.Envoyes, Is.EqualTo(new[] { @"PUT {""pseudo"":""Alex""}" }));
            Assert.That((BoiteOuverte, _reprises), Is.EqualTo((false, 1)));
        }

        [Test]
        public void Un_refus_a_l_enregistrement_ferme_la_boite_et_se_dit_au_champ()
        {
            Taper("Alex");
            Toucher(Continuer);
            (_serveur.Statut, _serveur.Corps) = (409, @"{""detail"":{""code"":""pseudo_indisponible""}}");
            Toucher(Garder);
            Assert.That((BoiteOuverte, Message, Le(Continuer).Actif, _reprises), Is.EqualTo((false, Pris, false, 0)));
            Assert.That(_annonces, Is.EqualTo(new[] { Disponible, Pris }), "un verdict s'annonce une fois");
        }

        [Test]
        public void Modifier_ferme_la_boite_sans_envoyer_et_la_suivante_porte_le_nouveau_pseudo()
        {
            Taper("Alex");
            Toucher(Continuer);
            Toucher(Modifier);
            Assert.That((BoiteOuverte, _pilote.Ecran.Champ.Valeur, Le(Continuer).Actif), Is.EqualTo((false, "Alex", true)));

            Taper("Alix");
            Toucher(Continuer);
            Assert.That(CorpsDeLaBoite, Does.Contain("Alix"));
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
            Assert.That((Message, _pilote.Conditions.Count), Is.EqualTo((Disponible, 0)));
            Assert.That(_annonces, Is.EqualTo(new[] { "Ton pseudo sera vérifié au retour du réseau.", Disponible }));

            Toucher(Continuer);
            _reseauPresent = false;
            _pilote.Tic();
            Assert.That((BoiteOuverte, _pilote.Conditions.Count), Is.EqualTo((true, 1)), "boîte ouverte comprise");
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
            Assert.That((Message, Affiche(Reessayer)), Is.EqualTo((Disponible, false)));
        }

        string Message => _pilote.Ecran.Champ.Message;

        // Fermée, la boîte reste dans son calque le temps de sa sortie, qui demande un rendu, mais ses
        // boutons ne se touchent plus.
        bool BoiteOuverte => _calques.Query<Modale>().ToList().Any(boite => boite.Q<Bouton>().pickingMode == PickingMode.Position);

        string CorpsDeLaBoite => _calques.Query<Modale>().Last().Q<Texte>(className: Texte.Corps).text;

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).Last();

        bool Affiche(string libelle) => Le(libelle).style.display != DisplayStyle.None;

        void Toucher(string libelle) => Le(libelle).Appuyer();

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
