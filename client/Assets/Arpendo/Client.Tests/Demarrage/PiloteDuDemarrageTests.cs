using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Tests.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Demarrage
{
    /// <summary>
    /// Le démarrage et l'écran Connexion, menés par la vraie séquence sur un faux relais et une fausse
    /// tentative HTTP : l'écran que voit le joueur à chaque arrêt, à chaque issue de sa connexion et à
    /// chaque état du réseau.
    /// </summary>
    public class PiloteDuDemarrageTests
    {
        const string PasDeReseau = "Pas de réseau. La reprise est automatique.";
        const string AutreTelephone = "Ton compte est connecté sur un autre téléphone.";
        const string Reconnecte = "Capture interrompue : reconnecte-toi.";
        const string Fermer = "Fermer";
        const string Reessayer = "Réessayer";
        const string SeConnecter = "Se connecter avec Google";

        FauxRelais _relais;
        FausseTentative _serveur;
        TaskCompletionSource<bool> _espacement;
        ClientHttp _client;
        Calques _calques;
        PanneauDeTest _panneau;
        PiloteDuPseudo _pseudo;
        PiloteDuDemarrage _pilote;
        TimeSpan _maintenant;
        bool _reseauPresent;
        int _fins;

        [SetUp]
        public void Preparer()
        {
            _relais = new FauxRelais { Reponse = new AucuneSession() };
            _serveur = new FausseTentative { Corps = @"{""id"":""compte-1"",""pseudo"":""Alex""}" };
            _espacement = new TaskCompletionSource<bool>();
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
            _reseauPresent = true;
            _fins = 0;
            var reprises = new Reprises(_ => _espacement.Task);
            _client = new ClientHttp(_serveur, reprises, 42);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, new Configuration(), _relais, () => _reseauPresent);
            var compte = new ClientDuCompte(_relais, _client, "https://api.example");
            _pseudo = new PiloteDuPseudo(_calques, Textes.Fr, compte, () => _reseauPresent, () => _maintenant);
            var sequence = SequenceDeDemarrage.DuJeu(_client, "https://api.example", _relais, compte, reprises);
            _pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, _client, connexion, _pseudo);
            _pilote.Termine += () => _fins++;
        }

        [TearDown]
        public void Ranger() => _panneau.Dispose();

        static readonly TestCaseData[] Arrets =
        {
            new TestCaseData(500, new AucuneSession(), "EcranDAttente", null).SetName("Serveur injoignable"),
            new TestCaseData(426, new AucuneSession(), "EcranDAttente, EcranDeMiseAJour", null).SetName("Mise à jour, du serveur"),
            new TestCaseData(200, new MiseAJourRequise(), "EcranDAttente, EcranDeMiseAJour", null).SetName("Mise à jour, du relais"),
            new TestCaseData(200, new AucuneSession(), "EcranDeConnexion", null).SetName("Aucune session"),
            new TestCaseData(200, new SessionPerdue("session_remplacee"), "EcranDeConnexion", AutreTelephone).SetName("Session remplacée"),
            new TestCaseData(200, new SessionPerdue("session_expiree"), "EcranDeConnexion", Reconnecte).SetName("Session expirée"),
            new TestCaseData(200, new SessionPerdue("compte_banni"), "EcranDeConnexion, Modale", null).SetName("Compte banni"),
            new TestCaseData(200, new Jeton("jeton", 1), "", null).SetName("Session valide"),
        };

        [TestCaseSource(nameof(Arrets))]
        public void Chaque_arret_de_la_sequence_a_son_ecran(int statut, ReponseDuRelais jeton, string ecrans, string bandeau)
        {
            (_serveur.Statut, _relais.Reponse) = (statut, jeton);
            _pilote.Derouler();
            Assert.That((Ecrans(), LeBandeau()), Is.EqualTo((ecrans, bandeau)));
            Assert.That((_fins, _calques[Calque.Bandeau].childCount), Is.EqualTo(ecrans == "" ? (1, 0) : (0, 1)));
        }

        [Test]
        public void L_attente_reste_seule_le_temps_du_deroule_et_dit_le_reseau_absent()
        {
            _serveur.Statut = 0;
            _pilote.Derouler();
            Assert.That((Ecrans(), LeBandeau(), Affiche(Reessayer)), Is.EqualTo(("EcranDAttente", PasDeReseau, false)));

            _serveur.Statut = 200;
            _espacement.SetResult(true);
            Assert.That(Ecrans(), Is.EqualTo("EcranDeConnexion"));
        }

        [Test]
        public void Reessayer_relance_la_sequence()
        {
            _serveur.Statut = 500;
            _pilote.Derouler();
            Assert.That(Affiche(Reessayer), Is.True);

            _serveur.Statut = 0;
            Toucher(Reessayer);
            Assert.That((Ecrans(), Affiche(Reessayer)), Is.EqualTo(("EcranDAttente", false)));

            _serveur.Statut = 200;
            _espacement.SetResult(true);
            Assert.That(Ecrans(), Is.EqualTo("EcranDeConnexion"));
        }

        // Caché par le premier appui, le bouton répond encore au second.
        [Test]
        public void Un_second_appui_sur_reessayer_ne_finit_pas_la_sequence_deux_fois()
        {
            _serveur.Statut = 500;
            _pilote.Derouler();
            (_serveur.Statut, _relais.Reponse) = (0, new Jeton("jeton", 1));
            Toucher(Reessayer);
            Toucher(Reessayer);

            _serveur.Statut = 200;
            _espacement.SetResult(true);
            Assert.That((Ecrans(), _fins), Is.EqualTo(("", 1)));
        }

        static readonly TestCaseData[] Connexions =
        {
            new TestCaseData(new Annule(), "EcranDeConnexion", null, "").SetName("Annulée"),
            new TestCaseData(new Echec("PasDeReseau"), "EcranDeConnexion", PasDeReseau, "").SetName("Pas de réseau"),
            new TestCaseData(new Echec("ErreurServeur"), "EcranDeConnexion", null, "Le serveur ne répond pas.").SetName("Serveur injoignable"),
            new TestCaseData(new Echec("aucun_compte_google"), "EcranDeConnexion", null, "La connexion a échoué. Réessaie.").SetName("Échec"),
            new TestCaseData(new Echec("compte_banni"), "EcranDeConnexion, Modale", null, "").SetName("Banni"),
            new TestCaseData(new Echec("mise_a_jour_requise"), "EcranDeConnexion, EcranDeMiseAJour", null, "").SetName("Mise à jour"),
        };

        [TestCaseSource(nameof(Connexions))]
        public void Chaque_issue_de_la_connexion_a_son_rendu_et_le_geste_suivant_l_efface(ReponseDuRelais reponse, string ecrans, string bandeau, string message)
        {
            _relais.Reponse = new SessionPerdue("session_remplacee");
            _pilote.Derouler();
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(SeConnecter);
            Assert.That((BoutonDeConnexion.EnCours, BoutonDeConnexion.Actif), Is.EqualTo((true, false)));

            _relais.Connexion.SetResult(reponse);
            Assert.That((Ecrans(), Message()), Is.EqualTo((ecrans, message)));
            if (bandeau != null)
                Assert.That(LeBandeau(), Is.EqualTo(bandeau));
            Assert.That((BoutonDeConnexion.EnCours, BoutonDeConnexion.Actif), Is.EqualTo((false, true)));

            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(SeConnecter);
            Assert.That(Message(), Is.Empty);
        }

        [Test]
        public void Une_connexion_ouverte_reprend_la_sequence()
        {
            _pilote.Derouler();
            _relais.Reponse = new Jeton("jeton", 1);
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(SeConnecter);
            _relais.Connexion.SetResult(new SessionOuverte("jeton", 1, "compte", null, null));
            Assert.That((Ecrans(), _fins), Is.EqualTo(("", 1)));
        }

        [Test]
        public void Un_compte_sans_pseudo_le_choisit_puis_la_sequence_finit()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _serveur.Corps = @"{""id"":""compte-1"",""disponible"":true}";
            _pilote.Derouler();
            Assert.That((Ecrans(), LeBandeau(), _fins), Is.EqualTo(("EcranDuPseudo", (string)null, 0)));
            Assert.That(Lus(), Does.Contain(Textes.Fr["pseudoSousTitre"]));

            _pseudo.Ecran.Champ.Saisie.value = "Alex";
            _maintenant += TimeSpan.FromSeconds(1);
            _pseudo.Tic();
            Toucher("Continuer");
            _serveur.Corps = @"{""id"":""compte-1"",""pseudo"":""Alex""}";
            Toucher("Garder ce pseudo");
            Assert.That((_calques[Calque.Ecran].childCount, _fins), Is.EqualTo((0, 1)));
        }

        [Test]
        public void Le_choix_du_pseudo_dit_le_reseau_absent()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _serveur.Corps = @"{""id"":""compte-1""}";
            _pilote.Derouler();
            _reseauPresent = false;
            _pseudo.Tic();
            Assert.That((Ecrans(), LeBandeau()), Is.EqualTo(("EcranDuPseudo", PasDeReseau)));
        }

        [Test]
        public void Hors_ligne_le_bouton_est_desactive_sous_le_bandeau()
        {
            _reseauPresent = false;
            _pilote.Derouler();
            Assert.That((Ecrans(), LeBandeau(), BoutonDeConnexion.Actif), Is.EqualTo(("EcranDeConnexion", PasDeReseau, false)));
        }

        [Test]
        public void La_mise_a_jour_bloque_meme_apres_la_sequence()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _pilote.Derouler();
            Assert.That(Ecrans(), Is.Empty);

            _serveur.Statut = 426;
            _client.Obtenir("https://api.example/v1/compte");
            Assert.That(Ecrans(), Is.EqualTo("EcranDeMiseAJour"));
            Assert.That(Lus(), Does.Contain(Textes.Fr["miseAJourAction"]));
        }

        // Le journal ne porte que la classe, et l'écran sert encore.
        [Test]
        public void Une_exception_du_relais_est_un_echec_que_le_journal_nomme_par_sa_classe()
        {
            var secret = new InvalidOperationException("jeton-secret alice@example.org");
            _pilote.Derouler();
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            _relais.Connexion.SetException(secret);
            LogAssert.Expect(LogType.Error, "connexion : InvalidOperationException");
            Toucher(SeConnecter);
            Assert.That((Message(), BoutonDeConnexion.Actif), Is.EqualTo(("La connexion a échoué. Réessaie.", true)));

            _relais.Exception = secret;
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            LogAssert.Expect(LogType.Error, "démarrage : InvalidOperationException");
            Toucher(SeConnecter);
            _relais.Connexion.SetResult(new SessionOuverte("jeton", 1, "compte", null, null));
            Assert.That((Ecrans(), Affiche(Reessayer)), Is.EqualTo(("EcranDAttente", true)));
        }

        [Test]
        public void Le_lecteur_d_ecran_lit_l_ecran_affiche_puis_la_modale_puis_l_ecran()
        {
            _relais.Reponse = new SessionPerdue("compte_banni");
            _pilote.Derouler();
            Assert.That(Lus(), Is.EqualTo(new[] { "Ce compte ne peut plus accéder au jeu.", Fermer }));

            Toucher(Fermer);
            Assert.That(Lus(), Does.Contain(SeConnecter));
            Assert.That(BoutonDeConnexion.Actif, Is.True);

            _relais.Reponse = new Jeton("jeton", 1);
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            _relais.Connexion.SetResult(new SessionOuverte("jeton", 1, "compte", null, null));
            Toucher(SeConnecter);
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
        }

        [Test]
        public void Le_lecteur_d_ecran_lit_le_bandeau_avant_l_ecran()
        {
            _relais.Reponse = new SessionPerdue("session_remplacee");
            _pilote.Derouler();
            Assert.That(Lus().First(), Is.EqualTo(AutreTelephone));
        }

        // Les vues posées, du calque du bas à celui du haut ; le bandeau, posé en permanence, est à part.
        string Ecrans() => string.Join(", ", new[] { Calque.Ecran, Calque.Modale, Calque.Bloquant }
            .SelectMany(calque => _calques[calque].Children()).Select(vue => vue.GetType().Name));

        // Le texte du bandeau, ou null s'il ne s'est pas ouvert : sa fermeture demande un rendu.
        string LeBandeau()
        {
            var bandeau = _calques.Q(className: "bandeau");
            return bandeau != null && bandeau.style.display == DisplayStyle.Flex ? bandeau.Q<Texte>(className: "bandeau__message").text : null;
        }

        string Message() => _calques.Q(className: "connexion__message").Q<Texte>().text;

        Bouton BoutonDeConnexion => Le(SeConnecter);

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        bool Affiche(string libelle) => Le(libelle).style.display != DisplayStyle.None;

        void Toucher(string libelle) => Le(libelle).Appuyer();

        static IEnumerable<string> Lus() => AssistiveSupport.activeHierarchy.rootNodes.Select(noeud => noeud.label);
    }
}
