using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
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
    /// Le démarrage, l'écran Connexion et le parcours d'entrée en partie, menés par la vraie séquence sur un faux
    /// relais et une fausse tentative HTTP : l'écran que voit le joueur à chaque arrêt, à chaque issue de sa
    /// connexion et à chaque état du réseau.
    /// </summary>
    public class PiloteDuDemarrageTests
    {
        const string PasDeReseau = "Pas de réseau. La reprise est automatique.";
        const string AutreTelephone = "Ton compte est connecté sur un autre téléphone.";
        const string Reconnecte = "Capture interrompue : reconnecte-toi.";
        const string Fermer = "Fermer";
        const string Reessayer = "Réessayer";
        const string SeConnecter = "Se connecter avec Google";

        const string AucunePartie = @"{""partie"":null,""avertissement_lu"":false}";
        const string Partie = @"{""id"":""partie-1"",""code"":""K7MP2Q"",""ends_at"":""2026-12-28T10:00:00Z"",""steal_cooldown_seconds"":300,""color_id"":3,""pattern_id"":""plein""}";
        const string EnPartie = @"{""partie"":" + Partie + @",""avertissement_lu"":true}";

        const string LireLaPartie = "GET /v1/partie", CreerLaPartie = "POST /v1/partie";

        FauxRelais _relais;
        FausseTentative _serveur;
        TaskCompletionSource<bool> _espacement;
        ClientHttp _client;
        Calques _calques;
        PanneauDeTest _panneau;
        PiloteDuPseudo _pseudo;
        PiloteDeLAccueil _accueil;
        PiloteDuDemarrage _pilote;
        PiloteDesParametres _parametres;
        TimeSpan _maintenant;
        bool _reseauPresent;
        int _fins;
        List<string> _annonces;
        FauxSysteme _systeme;

        [SetUp]
        public void Preparer()
        {
            _systeme = new FauxSysteme();
            _systeme.Appliquer();
            _relais = new FauxRelais { Reponse = new AucuneSession() };
            _serveur = new FausseTentative { Corps = @"{""id"":""compte-1"",""pseudo"":""Alex""}", Routes = { [LireLaPartie] = (200, EnPartie) } };
            _espacement = new TaskCompletionSource<bool>();
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
            _reseauPresent = true;
            _fins = 0;
            _annonces = new List<string>();
            var reprises = new Reprises(_ => _espacement.Task);
            _client = new ClientHttp(_serveur, reprises, 42);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, new Configuration(), _relais, () => _reseauPresent);
            var authentifie = new ClientAuthentifie(_relais, _client, "https://api.example");
            var compte = new ClientDuCompte(authentifie);
            _pseudo = new PiloteDuPseudo(Textes.Fr, compte, () => _reseauPresent, () => _maintenant);
            var partie = new ClientDeLaPartie(authentifie);
            _accueil = new PiloteDeLAccueil(_calques, Textes.Fr, new Configuration(), partie, annoncer: _annonces.Add);
            var sequence = SequenceDeDemarrage.DuJeu(_client, "https://api.example", _relais, compte, partie, reprises, _ => { });
            _pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, _client, connexion, _pseudo, _accueil);
            _pilote.Termine += () => _fins++;
            _parametres = new PiloteDesParametres(_calques, Textes.Fr, new Configuration(), new RelaisAvecAdresse(_relais), _ => { }, () => { }, (_, _) => true, _annonces.Add);
            _accueil.ParametresDemandes += _parametres.Ouvrir;
            _accueil.SequenceAReprendre += _parametres.Fermer;
            _parametres.SessionQuittee += _pilote.Montrer;
        }

        [TearDown]
        public void Ranger()
        {
            _panneau.Dispose();
            _systeme.Dispose();
        }

        static readonly TestCaseData[] Arrets =
        {
            new TestCaseData(500, new AucuneSession(), "EcranDAttente", null).SetName("Serveur injoignable"),
            new TestCaseData(426, new AucuneSession(), "EcranDAttente, EcranDeMiseAJour", null).SetName("Mise à jour, du serveur"),
            new TestCaseData(200, new MiseAJourRequise(), "EcranDAttente, EcranDeMiseAJour", null).SetName("Mise à jour, du relais"),
            new TestCaseData(200, new AucuneSession(), "EcranDeConnexion", null).SetName("Aucune session"),
            new TestCaseData(200, new SessionPerdue("session_remplacee"), "EcranDeConnexion", AutreTelephone).SetName("Session remplacée"),
            new TestCaseData(200, new SessionPerdue("session_expiree"), "EcranDeConnexion", Reconnecte).SetName("Session expirée"),
            new TestCaseData(200, new SessionPerdue("compte_banni"), "EcranDeConnexion, Modale", null).SetName("Compte banni"),
            new TestCaseData(200, new Jeton("jeton", 1), "", null).SetName("Joueur en partie"),
        };

        [TestCaseSource(nameof(Arrets))]
        public void Chaque_arret_de_la_sequence_a_son_ecran(int statut, ReponseDuRelais jeton, string ecrans, string bandeau)
        {
            (_serveur.Statut, _relais.Reponse) = (statut, jeton);
            _pilote.Derouler();
            Assert.That((Ecrans(), LeBandeau()), Is.EqualTo((ecrans, bandeau)));
            Assert.That((_fins, _calques[Calque.Bandeau].childCount), Is.EqualTo(ecrans == "" ? (1, 0) : (0, 1)));
            Assert.That(_systeme.Barres.Last().Visibles, Is.EqualTo(ecrans != ""), "les barres du système, masquées sur l'écran Jeu seul");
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
            Assert.That(Lus(), Does.Contain(Textes.Fr["pseudoAide"]));
            var bandeau = _calques.Q<VueDuBandeau>();
            Assert.That(bandeau.LigneAuDessus, Is.SameAs(_pseudo.Ecran.Titre));

            _pseudo.Ecran.Champ.Saisie.value = "Alex";
            _maintenant += TimeSpan.FromSeconds(1);
            _pseudo.Tic();
            _serveur.Corps = @"{""id"":""compte-1"",""pseudo"":""Alex""}";
            Toucher("Continuer");
            Assert.That((_calques[Calque.Ecran].childCount, _fins), Is.EqualTo((0, 1)));
            Assert.That(bandeau.LigneAuDessus, Is.Null, "les autres écrans n'ont pas de titre en haut");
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

        // Le même bandeau, posé une fois : la première fin l'avait retiré.
        [Test]
        public void Une_sequence_relancee_apres_sa_fin_retrouve_ses_ecrans_et_son_bandeau()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _pilote.Derouler();
            for (var retour = 1; retour <= 2; retour++)
            {
                _relais.Reponse = new SessionPerdue("session_remplacee");
                _pilote.Derouler();
                Assert.That((Ecrans(), LeBandeau(), _calques[Calque.Bandeau].childCount), Is.EqualTo(("EcranDeConnexion", AutreTelephone, 1)));

                _relais.Reponse = new Jeton("jeton", 1);
                _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
                Toucher(SeConnecter);
                _relais.Connexion.SetResult(new SessionOuverte("jeton", 1, "compte", null, null));
                Assert.That((Ecrans(), _calques[Calque.Bandeau].childCount, _fins), Is.EqualTo(("", 0, 1 + retour)));
            }
        }

        // ─── L'entrée en partie ─────────────────────────────────────────────────────────────────

        // Le premier lancement, jusqu'à la carte ; l'attente, qui ne dure pas ici, n'est pas vue.
        [Test]
        public void Un_joueur_sans_partie_en_cree_une_depuis_l_Accueil_et_arrive_a_la_carte()
        {
            ArriverSurLAccueil();
            Assert.That((Ecrans(), LeBandeau(), _fins), Is.EqualTo(("EcranDAccueil", (string)null, 0)));
            Assert.That(Lus(), Does.Contain(Textes.Fr["rejoindreTitre"]));

            Toucher("Créer la partie");
            Assert.That(Ecrans(), Is.EqualTo("EcranDeLaCouleur"));
            Assert.That(Lus().First(), Is.EqualTo("Choisis ta couleur"));
            Assert.That(Le("Suivant").Actif, Is.False);

            ToucherLaCouleur(3);
            Toucher("Suivant");
            Assert.That(Ecrans(), Is.EqualTo("EcranLeveLaTete"));
            // Le message au-dessus de « Jouer » a son nœud, vide et muet.
            Assert.That(Lus().Where(libelle => libelle.Length > 0), Is.EqualTo(new[] { "Lève la tête", "Jamais au volant", "Jamais dans un lieu privé", "Jouer", "Conditions d'utilisation" }));

            _serveur.Routes[CreerLaPartie] = (201, Partie);
            _serveur.Routes[LireLaPartie] = (200, EnPartie);
            Toucher("Jouer");
            Assert.That((Ecrans(), _fins), Is.EqualTo(("", 1)));
            Assert.That(_serveur.Envoyes, Is.EqualTo(new[] { "PUT {}", @"POST {""duration_seconds"":86400,""color_id"":3}" }));
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
        }

        // L'Accueil n'est jamais posé, même le temps d'une image.
        [Test]
        public void Un_joueur_en_partie_arrive_a_la_carte_sans_voir_l_Accueil()
        {
            var poses = 0;
            _accueil.Ecran.RegisterCallback<AttachToPanelEvent>(_ => poses++);
            _relais.Reponse = new Jeton("jeton", 1);
            _pilote.Derouler();
            Assert.That((Ecrans(), _fins, poses), Is.EqualTo(("", 1, 0)));
        }

        [TestCase(FausseTentative.Perdue)]
        [TestCase(500)]
        [TestCase(200)]
        public void Une_reponse_perdue_a_l_entree_d_un_joueur_inscrit_mene_a_la_carte_sans_message(int statut)
        {
            ArriverSurLAccueil();
            AllerALeveLaTete();
            _serveur.Routes[CreerLaPartie] = (statut, "");
            _serveur.Routes[LireLaPartie] = (200, EnPartie);
            Toucher("Jouer");
            Assert.That((Ecrans(), _fins, string.Join(", ", _annonces)), Is.EqualTo(("", 1, "")));
        }

        // Serveur en panne à la relecture : jamais l'Accueil par défaut (spec UX §2.1).
        [Test]
        public void Une_partie_active_illisible_mene_a_reessayer_et_non_a_l_Accueil([Values(500, 200)] int statut)
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _serveur.Routes[LireLaPartie] = (statut, "{}");
            _pilote.Derouler();
            Assert.That((Ecrans(), Affiche(Reessayer)), Is.EqualTo(("EcranDAttente", true)));
        }

        [Test]
        public void La_mise_a_jour_passe_par_dessus_l_Accueil_et_Leve_la_tete([Values] bool leveLaTete)
        {
            ArriverSurLAccueil();
            if (leveLaTete)
                AllerALeveLaTete();
            _serveur.Statut = 426;
            _serveur.Routes.Clear();
            Toucher(leveLaTete ? "Jouer" : "Créer la partie");
            Assert.That(Ecrans(), Does.EndWith("EcranDeMiseAJour").And.Not.Contains("EcranLeveLaTete"));
            Assert.That(Lus(), Does.Contain(Textes.Fr["miseAJourAction"]));
        }

        [Test]
        public void Une_session_perdue_sur_Leve_la_tete_mene_a_Connexion()
        {
            ArriverSurLAccueil();
            AllerALeveLaTete();
            _relais.Reponse = new SessionPerdue("session_remplacee");
            Toucher("Jouer");
            Assert.That((Ecrans(), LeBandeau()), Is.EqualTo(("EcranDeConnexion", AutreTelephone)));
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
            Assert.That(_systeme.Barres.Last().Visibles, Is.False);

            _serveur.Statut = 426;
            _client.Obtenir("https://api.example/v1/compte");
            Assert.That(Ecrans(), Is.EqualTo("EcranDeMiseAJour"));
            Assert.That(_systeme.Barres.Last().Visibles, Is.True, "en sortant de l'écran Jeu");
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

        // ─── Les Paramètres ─────────────────────────────────────────────────────────────────────

        [Test]
        public void La_deconnexion_mene_droit_a_Connexion_meme_hors_ligne_sans_rejouer_la_sequence()
        {
            ArriverSurLAccueil();
            Toucher("Paramètres");
            Assert.That(Ecrans(), Is.EqualTo("EcranDAccueil, FeuilleModale"));
            Assert.That(Lus().Skip(1).First(), Is.EqualTo("Alex"), "après le titre, le pseudo que la séquence a lu");

            (_serveur.Statut, _reseauPresent) = (0, false);
            _serveur.Routes.Clear();
            _relais.Deconnexion = new Fait();
            Toucher("Se déconnecter de Google");
            Assert.That((Ecran(), LeBandeau(), Accroche()), Is.EqualTo(("EcranDeConnexion", PasDeReseau, "prends du terrain")));
            Assert.That(Lus(), Does.Contain(SeConnecter));
        }

        [Test]
        public void Un_compte_supprime_le_dit_sur_Connexion_jusqu_a_l_appui_sur_son_bouton()
        {
            ArriverSurLAccueil();
            Toucher("Paramètres");
            Supprimer(new Fait());
            Assert.That((Ecran(), LeBandeau(), Accroche(), Message()), Is.EqualTo(("EcranDeConnexion", (string)null, "Ton compte a été supprimé.", "")));
            Assert.That(Lus(), Does.Contain("Ton compte a été supprimé."));

            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(SeConnecter);
            Assert.That(Accroche(), Is.EqualTo("prends du terrain"));
        }

        // Une réponse tardive de l'Accueil a pu relancer la séquence pendant la suppression.
        [Test]
        public void Un_deroule_en_cours_n_efface_pas_l_ecran_ou_menent_les_Parametres()
        {
            _serveur.Statut = 0;
            _pilote.Derouler();
            _pilote.Montrer(ArretDuDemarrage.CompteSupprime);
            Assert.That(Accroche(), Is.EqualTo("Ton compte a été supprimé."));

            _serveur.Statut = 200;
            _espacement.SetResult(true);
            Assert.That((Ecrans(), Accroche()), Is.EqualTo(("EcranDeConnexion", "Ton compte a été supprimé.")));

            _pilote.Derouler();
            Assert.That(Accroche(), Is.EqualTo("prends du terrain"), "la séquence peut repartir");
        }

        static readonly TestCaseData[] Suppressions =
        {
            new TestCaseData(new Echec("session_remplacee"), AutreTelephone, 0, 0).SetName("Suppression, session remplacée"),
            new TestCaseData(new Echec("compte_banni"), null, 1, 0).SetName("Suppression, compte banni"),
            new TestCaseData(new Echec("mise_a_jour_requise"), null, 0, 1).SetName("Suppression, mise à jour"),
        };

        // La confirmation et la feuille sortent ; une boîte peut rester, celle du compte banni.
        [TestCaseSource(nameof(Suppressions))]
        public void Une_suppression_sans_session_mene_ou_le_dit_sa_raison(ReponseDuRelais reponse, string bandeau, int boitesDuBanni, int misesAJour)
        {
            ArriverSurLAccueil();
            Toucher("Paramètres");
            Supprimer(reponse);
            Assert.That((Ecran(), LeBandeau()), Is.EqualTo((misesAJour > 0 ? "EcranDAccueil" : "EcranDeConnexion", bandeau)));
            Assert.That(_calques[Calque.Bloquant].childCount, Is.EqualTo(misesAJour));
            Assert.That(Lus().Count(lu => lu == "Ce compte ne peut plus accéder au jeu."), Is.EqualTo(boitesDuBanni));
            Assert.That(Lus(), Does.Not.Contain("Paramètres").And.Not.Contains("Annuler"));
        }

        [Test]
        public void Un_retour_au_premier_plan_ne_change_pas_la_page_sous_les_Parametres()
        {
            ArriverSurLAccueil();
            Toucher("Paramètres");
            _relais.Reponse = new SessionPerdue("session_remplacee");
            _accueil.RevenirAuPremierPlan();
            Assert.That(Ecrans(), Is.EqualTo("EcranDAccueil, FeuilleModale"));
        }

        void Supprimer(ReponseDuRelais reponse)
        {
            Toucher("Supprimer mon compte");
            _calques[Calque.Modale].Q<TextField>().value = "supprimer";
            (_relais.Reponse, _relais.Deconnexion) = (reponse, new Fait());
            Toucher(Textes.Fr["supprimerAction"]);
        }

        // La page seule : ce qui se ferme au-dessus d'elle attend la fin de sa transition.
        string Ecran() => _calques[Calque.Ecran].Children().Single().GetType().Name;

        string Accroche() => _calques.Q(className: "ecran-de-marque__defilement").Q<Texte>().text;

        void ArriverSurLAccueil()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _serveur.Routes[LireLaPartie] = (200, AucunePartie);
            _pilote.Derouler();
        }

        // Les vues posées, du calque du bas à celui du haut ; le bandeau, posé en permanence, est à part.
        string Ecrans() => string.Join(", ", new[] { Calque.Ecran, Calque.Feuille, Calque.Modale, Calque.Bloquant }
            .SelectMany(calque => _calques[calque].Children()).Select(vue => vue.GetType().Name));

        // Le texte du bandeau, ou null s'il ne s'est pas ouvert : sa fermeture demande un rendu.
        string LeBandeau()
        {
            var bandeau = _calques.Q(className: "bandeau");
            return bandeau != null && bandeau.style.display == DisplayStyle.Flex ? bandeau.Q<Texte>(className: "bandeau__message").text : null;
        }

        string Message() => _calques.Q(className: "ecran-de-marque__message").Q<Texte>().text;

        Bouton BoutonDeConnexion => Le(SeConnecter);

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        bool Affiche(string libelle) => Le(libelle).style.display != DisplayStyle.None;

        void Toucher(string libelle) => Le(libelle).Appuyer();

        // De l'Accueil à « Lève la tête », d'une partie à créer.
        void AllerALeveLaTete()
        {
            Toucher("Créer la partie");
            ToucherLaCouleur(3);
            Toucher("Suivant");
        }

        void ToucherLaCouleur(int colorId)
        {
            using var appui = NavigationSubmitEvent.GetPooled();
            appui.target = _calques.Query(className: "pastille").AtIndex(colorId - 1);
            appui.target.SendEvent(appui);
        }

        static IEnumerable<string> Lus() => AssistiveSupport.activeHierarchy.rootNodes.Select(noeud => noeud.label);
    }
}
