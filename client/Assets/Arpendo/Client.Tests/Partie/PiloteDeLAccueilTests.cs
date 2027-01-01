using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>
    /// Les trois pages du parcours, menées sur un faux relais et une fausse tentative HTTP derrière le client de la
    /// partie : ce que chaque refus et chaque panne montrent, et où (spec UX §5 à §6).
    /// </summary>
    public class PiloteDeLAccueilTests
    {
        const string LeCode = "K7MP2Q";
        const string Injoignable = "Le serveur ne répond pas.";
        const string Parametres = "Paramètres", Creer = "Créer la partie", Rejoindre = "Rejoindre", Coller = "Coller", Suivant = "Suivant", Jouer = "Jouer", Reessayer = "Réessayer";
        const string LirePartie = "GET /v1/partie", LireCode = "GET /v1/invitation", CreerPartie = "POST /v1/partie", RejoindrePartie = "POST /v1/invitation";

        FauxRelais _relais;
        FausseTentative _serveur;
        Calques _calques;
        PanneauDeTest _panneau;
        PiloteDeLAccueil _pilote;
        List<string> _annonces;
        DateTimeOffset _maintenant;
        string _pressePapiers;
        int _reprises;
        List<string> _parametres;

        [SetUp]
        public void Arriver()
        {
            _relais = new FauxRelais { Reponse = new Jeton("jeton", 1) };
            _serveur = new FausseTentative
            {
                Routes =
                {
                    [LirePartie] = (200, @"{""partie"":null,""avertissement_lu"":true}"),
                    [LireCode] = (200, @"{""couleurs_prises"":[3]}"),
                },
            };
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
            (_reprises, _maintenant) = (0, new DateTimeOffset(2026, 8, 13, 16, 42, 0, TimeSpan.Zero));
            _annonces = new List<string>();
            var client = new ClientHttp(_serveur, new Reprises(_ => throw new InvalidOperationException("une reprise")), 42);
            _pilote = new PiloteDeLAccueil(_calques, Textes.Fr, new Configuration(), new ClientDeLaPartie(new ClientAuthentifie(_relais, client, "https://api.example")),
                () => _maintenant, TimeZoneInfo.CreateCustomTimeZone("essai", TimeSpan.FromHours(2), "essai", "essai"), _annonces.Add, () => _pressePapiers);
            _pilote.SequenceAReprendre += () => _reprises++;
            _parametres = new List<string>();
            _pilote.ParametresDemandes += _parametres.Add;
            _calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver(avertissementLu: true, "Alex");
        }

        [TearDown]
        public void Ranger() => _panneau.Dispose();

        [Test]
        public void La_ligne_de_fin_suit_la_duree_et_l_heure_du_telephone()
        {
            Assert.That(Fin, Is.EqualTo("fin demain, 18 h 42"));

            Glisser(NavigationMoveEvent.Direction.Left);
            Assert.That(Fin, Is.EqualTo("fin aujourd'hui, 22 h 42"));

            _maintenant += TimeSpan.FromMinutes(1);
            _pilote.Arriver(avertissementLu: true, "Alex");
            Assert.That(Fin, Is.EqualTo("fin demain, 18 h 43"), "24 h, de nouveau");
        }

        static readonly TestCaseData[] Refus =
        {
            new TestCaseData(404, "code_inconnu", "Ce code n'existe pas."),
            new TestCaseData(409, "partie_terminee", "Cette partie est terminée."),
            new TestCaseData(409, "partie_complete", "Cette partie a déjà 10 joueurs."),
            new TestCaseData(409, "deja_dans_une_partie", "Tu es déjà dans une partie."),
        };

        [TestCaseSource(nameof(Refus))]
        public void Un_refus_du_code_se_dit_sous_le_champ_garde_et_annonce(int statut, string code, string phrase)
        {
            _serveur.Routes[LireCode] = (statut, @"{""detail"":{""code"":""" + code + @"""}}");
            Saisir(LeCode);
            Toucher(Rejoindre);
            Verifier(sousLeChamp: phrase);

            Saisir("K7MP2");
            Assert.That((_pilote.Ecran.Champ.Message, Le(Rejoindre).Actif), Is.EqualTo(("", false)));
        }

        // Le contour du champ ne dit que le refus ; une panne, seule son icône (décision 7 de #251).
        [Test]
        public void Un_refus_marque_le_champ_une_panne_non([Values] bool refus)
        {
            _serveur.Routes[LireCode] = refus ? (404, @"{""detail"":{""code"":""code_inconnu""}}") : (500, "{}");
            Saisir(LeCode);
            Toucher(Rejoindre);
            Assert.That(_pilote.Ecran.Champ.ClassListContains("champ--erreur"), Is.EqualTo(refus));
            Assert.That(_pilote.Ecran.Champ.Q<LigneDeMessage>().Q<Icone>().text, Is.EqualTo(refus ? Icone.Invalide : Icone.Avertissement));
        }

        // La page que l'action ouvrira arriverait sous la feuille (décision 11 de #191).
        [Test]
        public void L_icone_Parametres_ferme_le_clavier_et_attend_la_fin_d_une_action()
        {
            _pilote.Ecran.Champ.Saisie.Focus();
            Toucher(Parametres);
            Assert.That(_parametres, Is.EqualTo(new[] { "Alex" }));
            Assert.That(_calques.panel.focusController.focusedElement, Is.Not.SameAs(_pilote.Ecran.Champ.Saisie));

            _relais.Attente = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Creer);
            Toucher(Parametres);
            Assert.That(_parametres.Count, Is.EqualTo(1));
            _serveur.Routes[LirePartie] = (500, "{}");
            _relais.Attente.SetResult(_relais.Reponse);
            Toucher(Parametres);
            Assert.That(_parametres.Count, Is.EqualTo(2));
        }

        // Rien n'attend l'envoi de la date : le joueur a pu se déconnecter depuis (issue #191).
        [Test]
        public void Une_reponse_arrivee_apres_le_depart_de_l_Accueil_ne_reprend_pas_la_sequence([Values] bool parti)
        {
            Toucher(Creer);
            Couleur(4);
            Retour();
            _relais.Attente = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Creer);
            if (parti)
                _calques[Calque.Ecran].Clear();
            _relais.Attente.SetResult(new AucuneSession());
            Assert.That(_reprises, Is.EqualTo(parti ? 0 : 1));
        }

        // Le code remplace la saisie, rien ne part et le clavier ne s'ouvre pas ; un texte sans code ne change rien (décision 6 de #251).
        [Test]
        public void Coller_remplit_le_champ_sans_rien_envoyer_ni_ouvrir_le_clavier()
        {
            Saisir("K7");
            _pressePapiers = "Rejoins ma partie sur Arpendo";
            Toucher(Coller);
            Assert.That((_pilote.Ecran.Champ.Code, Le(Rejoindre).Actif), Is.EqualTo(("K7", false)));

            _pressePapiers = "k7m-p2q";
            Toucher(Coller);
            Assert.That((_pilote.Ecran.Champ.Code, Le(Rejoindre).Actif, Le(Rejoindre).EnCours), Is.EqualTo((LeCode, true, false)));
            Assert.That(_serveur.Envoyes, Is.Empty);
            Assert.That(_calques.panel.focusController.focusedElement, Is.Not.SameAs(_pilote.Ecran.Champ.Saisie));
        }

        // Aucun bandeau, le bouton de nouveau actif, et ce que le joueur a choisi gardé.
        [TestCase(500, Injoignable, Injoignable)]
        [TestCase(429, Injoignable, Injoignable)]
        [TestCase(FausseTentative.Perdue, Injoignable, Injoignable)]
        [TestCase(0, "Pas de réseau. La partie n'est pas créée.", "Pas de réseau. Le code n'est pas vérifié.")]
        public void Une_panne_se_dit_au_bloc_qui_l_a_eue(int statut, string aLaCreation, string auRejoint)
        {
            _serveur.Routes[LirePartie] = _serveur.Routes[LireCode] = (statut, "{}");
            Glisser(NavigationMoveEvent.Direction.Right);
            Saisir(LeCode);
            Toucher(Creer);
            Verifier(sousCreer: aLaCreation);
            Assert.That(_pilote.Ecran.Query<LigneDeMessage>().Last().Q<Icone>().text, Is.EqualTo(Icone.Avertissement));

            Toucher(Rejoindre);
            Verifier(sousLeChamp: auRejoint);
            Assert.That(Fin, Is.EqualTo("fin le 15 août, 18 h 42"), "48 h");
        }

        [Test]
        public void Une_meme_panne_s_annonce_a_chaque_echec()
        {
            _serveur.Routes[LirePartie] = (500, "{}");
            Toucher(Creer);
            Toucher(Creer);
            Assert.That(_annonces, Is.EqualTo(new[] { Injoignable, Injoignable }));
        }

        [Test]
        public void Suivant_mene_a_Leve_la_tete_et_le_retour_Android_ramene_aux_couleurs_puis_a_l_Accueil()
        {
            _pilote.Arriver(avertissementLu: false, "Alex");
            Saisir(LeCode);
            Toucher(Rejoindre);
            Assert.That((Page, Le(Suivant).Actif), Is.EqualTo((typeof(EcranDeLaCouleur), false)));
            Couleur(4);

            Toucher(Suivant);
            Assert.That((Page, _serveur.Envoyes.Count), Is.EqualTo((typeof(EcranLeveLaTete), 0)));

            Retour();
            Assert.That((Page, Le(Suivant).Actif, ColorId), Is.EqualTo((typeof(EcranDeLaCouleur), true, (int?)4)));

            Retour();
            Assert.That(Page, Is.EqualTo(typeof(EcranDAccueil)));
            Retour();
            Assert.That((Page, _serveur.Envoyes.Count, _reprises), Is.EqualTo((typeof(EcranDAccueil), 0, 0)));
            Toucher(Rejoindre);
            Assert.That(Le(Suivant).Actif, Is.False, "revenu à l'Accueil, la couleur est à choisir de nouveau");
        }

        // Après un échec, « Lève la tête » reste, et la page des couleurs dit « Jouer » (décision 2 de #251).
        [Test]
        public void Une_panne_sur_Leve_la_tete_se_dit_la_et_les_couleurs_disent_ensuite_Jouer()
        {
            _serveur.Routes[LirePartie] = (200, @"{""partie"":null,""avertissement_lu"":false}");
            _pilote.Arriver(avertissementLu: false, "Alex");
            Toucher(Creer);
            Couleur(4);
            Toucher(Suivant);
            _serveur.Routes[CreerPartie] = (500, "{}");
            Toucher(Jouer);
            Assert.That((_calques.Q<EcranLeveLaTete>().Message, Le(Jouer).Actif), Is.EqualTo((Injoignable, true)));
            Assert.That(_annonces, Is.EqualTo(new[] { Injoignable }));

            Retour();
            Assert.That((_calques.Q<EcranDeLaCouleur>().Message, Le(Jouer).Actif), Is.EqualTo(("", true)));
        }

        [Test]
        public void Le_retour_au_choix_de_la_couleur_n_envoie_rien()
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(4);
            Retour();
            Assert.That(_serveur.Envoyes, Is.Empty);
            Assert.That(_reprises, Is.Zero);
            Toucher(Rejoindre);
            Assert.That(Le(Jouer).Actif, Is.False, "la couleur est à choisir de nouveau");
        }

        [Test]
        public void Une_couleur_prise_entre_temps_se_raye_et_la_page_reste()
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(3);
            Assert.That(Le(Jouer).Actif, Is.False, "prise");
            Couleur(4);
            Assert.That((Le(Jouer).Actif, ColorId), Is.EqualTo((true, (int?)4)));

            _serveur.Routes[RejoindrePartie] = (409, @"{""detail"":{""code"":""couleur_prise""}}");
            _serveur.Routes[LireCode] = (200, @"{""couleurs_prises"":[3,4]}");
            Toucher(Jouer);
            Assert.That((Page, Le(Jouer).Actif, Pastille(4).enabledSelf), Is.EqualTo((typeof(EcranDeLaCouleur), false, false)));
            Assert.That(_annonces, Is.EqualTo(new[] { "Cette couleur vient d'être prise. Choisis-en une autre." }));
            Assert.That(ColorId, Is.Null);
        }

        [TestCase("partie_complete", "Cette partie a déjà 10 joueurs.")]
        [TestCase("partie_terminee", "Cette partie est terminée.")]
        public void Une_partie_pleine_ou_finie_entre_temps_ramene_a_l_Accueil_sur_sa_phrase(string code, string phrase)
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(4);
            _serveur.Routes[RejoindrePartie] = (409, @"{""detail"":{""code"":""" + code + @"""}}");
            Toucher(Jouer);
            Verifier(sousLeChamp: phrase);
        }

        [Test]
        public void Une_panne_a_l_entree_se_dit_sur_la_page_des_couleurs_la_couleur_gardee()
        {
            Toucher(Creer);
            Couleur(4);
            _serveur.Routes[CreerPartie] = (500, "{}");
            Toucher(Jouer);
            Assert.That((_calques.Q<EcranDeLaCouleur>().Message, Le(Jouer).Actif, ColorId), Is.EqualTo((Injoignable, true, (int?)4)));
            Assert.That(_annonces, Is.EqualTo(new[] { Injoignable }));
        }

        [Test]
        public void Les_couleurs_se_relisent_au_premier_plan_et_leur_echec_se_reessaie()
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            _serveur.Routes[LireCode] = (500, "{}");
            _pilote.RevenirAuPremierPlan();
            Assert.That(_annonces, Is.EqualTo(new[] { "Les couleurs disponibles ne sont pas arrivées." }));

            _serveur.Routes[LireCode] = (200, @"{""couleurs_prises"":[3,4]}");
            Toucher(Reessayer);
            Assert.That((Pastille(4).enabledSelf, Pastille(5).enabledSelf), Is.EqualTo((false, true)));
        }

        [Test]
        public void Une_exception_du_relais_est_une_panne_que_le_journal_nomme_par_sa_classe()
        {
            _relais.Exception = new InvalidOperationException("jeton-secret");
            LogAssert.Expect(LogType.Error, "entrée en partie : InvalidOperationException");
            Toucher(Creer);
            Verifier(sousCreer: Injoignable);
        }

        // Ses espaces insécables en espaces simples.
        string Fin => _pilote.Ecran.Fin.Replace('\u00A0', ' ');

        // La seule page posée.
        Type Page => _calques[Calque.Ecran].Children().Single().GetType();

        // La couleur que montre la carte.
        int? ColorId => _calques.Q<MorceauDeCarte>().ColorId;

        // Un seul message, à sa place et annoncé, les boutons actifs, le code gardé, sur l'Accueil.
        void Verifier(string sousLeChamp = "", string sousCreer = "")
        {
            Assert.That((_pilote.Ecran.Champ.Message, _pilote.Ecran.MessageDeCreer), Is.EqualTo((sousLeChamp, sousCreer)));
            Assert.That(_annonces.Last(), Is.EqualTo(sousLeChamp + sousCreer));
            Assert.That(Page, Is.EqualTo(typeof(EcranDAccueil)));
            Assert.That((Le(Creer).Actif, Le(Creer).EnCours, Le(Rejoindre).EnCours), Is.EqualTo((true, false, false)));
            Assert.That(Le(Rejoindre).Actif, Is.EqualTo(_pilote.Ecran.Champ.Code == LeCode));
            Assert.That(_calques.Q(className: "bandeau"), Is.Null);
            Assert.That(_reprises, Is.Zero);
        }

        void Saisir(string code) => _pilote.Ecran.Champ.Saisie.value = code;

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        void Toucher(string libelle) => Le(libelle).Appuyer();

        VisualElement Pastille(int colorId) => _calques.Query(className: "pastille").AtIndex(colorId - 1);

        void Couleur(int colorId) => Envoyer(NavigationSubmitEvent.GetPooled(), Pastille(colorId));

        void Glisser(NavigationMoveEvent.Direction sens) => Envoyer(NavigationMoveEvent.GetPooled(sens), _calques.Q(className: "curseur__ligne"));

        // À la page affichée, qui a le focus ; l'Accueil n'en a pas besoin.
        void Retour() => Envoyer(NavigationCancelEvent.GetPooled(), _calques[Calque.Ecran].Children().Single());

        static void Envoyer(EventBase evenement, VisualElement cible)
        {
            using (evenement)
            {
                evenement.target = cible;
                cible.SendEvent(evenement);
            }
        }
    }
}
