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
    /// L'Accueil et sa feuille, menés sur un faux relais et une fausse tentative HTTP derrière le client de la
    /// partie : ce que chaque refus et chaque panne montrent, et où (spec UX §5 à §6).
    /// </summary>
    public class PiloteDeLAccueilTests
    {
        const string LeCode = "K7MP2Q";
        const string Injoignable = "Le serveur ne répond pas.";
        const string Creer = "Créer une partie", Rejoindre = "Rejoindre", Compris = "J'ai compris", Entrer = "Entrer dans la partie", Reessayer = "Réessayer";
        const string LirePartie = "GET /v1/partie", LireCode = "GET /v1/invitation", CreerPartie = "POST /v1/partie", RejoindrePartie = "POST /v1/invitation";

        FauxRelais _relais;
        FausseTentative _serveur;
        Calques _calques;
        PanneauDeTest _panneau;
        PiloteDeLAccueil _pilote;
        List<string> _annonces;
        DateTimeOffset _maintenant;
        int _reprises;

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
                () => _maintenant, TimeZoneInfo.CreateCustomTimeZone("essai", TimeSpan.FromHours(2), "essai", "essai"), _annonces.Add);
            _pilote.SequenceAReprendre += () => _reprises++;
            _calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver(avertissementLu: true);
        }

        [TearDown]
        public void Ranger() => _panneau.Dispose();

        [Test]
        public void L_encart_suit_la_duree_et_l_heure_du_telephone()
        {
            Assert.That(Encart, Is.EqualTo("La partie démarre tout de suite et se termine le 14 août à 18 h 42. Tu peux voler une tuile au même joueur toutes les 5 min."));

            Glisser(NavigationMoveEvent.Direction.Left);
            Assert.That(Encart, Does.Contain("le 13 août à 22 h 42").And.EndsWith("toutes les 3 min."));

            _maintenant += TimeSpan.FromMinutes(1);
            _pilote.Arriver(avertissementLu: true);
            Assert.That(Encart, Does.Contain("le 14 août à 18 h 43"), "24 h, de nouveau");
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

        // Aucun bandeau, le bouton de nouveau actif, et ce que le joueur a choisi gardé.
        [TestCase(500, Injoignable, Injoignable, false)]
        [TestCase(429, Injoignable, Injoignable, false)]
        [TestCase(FausseTentative.Perdue, Injoignable, Injoignable, false)]
        [TestCase(0, "Pas de réseau. La partie n'est pas créée.", "Pas de réseau. Le code n'est pas vérifié.", true)]
        public void Une_panne_se_dit_sous_l_action_qui_l_a_eue(int statut, string aLaCreation, string auRejoint, bool sousLeChamp)
        {
            _serveur.Routes[LirePartie] = _serveur.Routes[LireCode] = (statut, "{}");
            Glisser(NavigationMoveEvent.Direction.Right);
            Saisir(LeCode);
            Toucher(Creer);
            Verifier(sousCreer: aLaCreation);

            Toucher(Rejoindre);
            if (sousLeChamp)
                Verifier(sousLeChamp: auRejoint);
            else
                Verifier(sousRejoindre: auRejoint);
            Assert.That(Encart, Does.Contain("le 15 août"), "48 h");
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
        public void L_avertissement_ne_se_ferme_que_par_J_ai_compris_puis_la_couleur_le_remplace_dans_la_meme_feuille()
        {
            _pilote.Arriver(avertissementLu: false);
            Saisir(LeCode);
            Toucher(Rejoindre);
            var feuille = Feuille;
            Assert.That((feuille.Annulable, feuille.Q(className: "feuille__poignee").visible), Is.EqualTo((false, false)));
            Retour(feuille);
            Assert.That(Affiche("Joue prudemment"), Is.True);

            Toucher(Compris);
            Assert.That((Feuille, feuille.Annulable, feuille.Q(className: "feuille__poignee").visible), Is.EqualTo((feuille, true, true)));
            Assert.That((Affiche("Joue prudemment"), Affiche("Choisis ta couleur")), Is.EqualTo((false, true)));
        }

        [Test]
        public void Fermer_la_feuille_au_choix_de_la_couleur_n_envoie_rien()
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(4);
            Retour(Feuille);
            Assert.That(_serveur.Envoyes, Is.Empty);
            Assert.That(_reprises, Is.Zero);
            Toucher(Rejoindre);
            Assert.That(Le(Entrer).Actif, Is.False, "la couleur est à choisir de nouveau");
        }

        [Test]
        public void Une_couleur_prise_entre_temps_se_barre_et_la_feuille_reste()
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(3);
            Assert.That(Le(Entrer).Actif, Is.False, "prise");
            Couleur(4);
            Assert.That((Le(Entrer).Actif, _calques.Q<ApercuDeLaCouleur>().ColorId), Is.EqualTo((true, (int?)4)));

            _serveur.Routes[RejoindrePartie] = (409, @"{""detail"":{""code"":""couleur_prise""}}");
            _serveur.Routes[LireCode] = (200, @"{""couleurs_prises"":[3,4]}");
            Toucher(Entrer);
            Assert.That((Feuille.Annulable, Le(Entrer).Actif, Pastille(4).enabledSelf), Is.EqualTo((true, false, false)));
            Assert.That(_annonces, Is.EqualTo(new[] { "Cette couleur vient d'être prise. Choisis-en une autre." }));
            Assert.That(_calques.Q<ApercuDeLaCouleur>().ColorId, Is.Null);
        }

        [TestCase("partie_complete", "Cette partie a déjà 10 joueurs.")]
        [TestCase("partie_terminee", "Cette partie est terminée.")]
        public void Une_partie_pleine_ou_finie_entre_temps_ferme_la_feuille_sur_sa_phrase(string code, string phrase)
        {
            Saisir(LeCode);
            Toucher(Rejoindre);
            Couleur(4);
            _serveur.Routes[RejoindrePartie] = (409, @"{""detail"":{""code"":""" + code + @"""}}");
            var feuille = Feuille;
            Toucher(Entrer);
            Verifier(sousLeChamp: phrase);
            Retour(feuille);
            Assert.That(_serveur.Envoyes.Count, Is.EqualTo(1), "fermée, elle ne répond plus");
        }

        [Test]
        public void Une_panne_a_l_entree_se_dit_sous_son_bouton_feuille_ouverte_et_couleur_gardee()
        {
            Toucher(Creer);
            Couleur(4);
            _serveur.Routes[CreerPartie] = (500, "{}");
            Toucher(Entrer);
            Assert.That((Message(Entrer), Le(Entrer).Actif, _calques.Q<ApercuDeLaCouleur>().ColorId), Is.EqualTo((Injoignable, true, (int?)4)));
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
        string Encart => _pilote.Ecran.Encart.Replace('\u00A0', ' ');

        FeuilleModale Feuille => _calques.Q<FeuilleModale>();

        // Un seul message, à sa place et annoncé, les boutons actifs, le code gardé, la feuille fermée.
        void Verifier(string sousLeChamp = "", string sousRejoindre = "", string sousCreer = "")
        {
            Assert.That((_pilote.Ecran.Champ.Message, Message(Rejoindre), Message(Creer)),
                Is.EqualTo((sousLeChamp.Length > 0 || _pilote.Ecran.Champ.Code.Length > 0 ? sousLeChamp : "Saisis le code à 6 caractères.", sousRejoindre, sousCreer)));
            Assert.That(_annonces.Last(), Is.EqualTo(sousLeChamp + sousRejoindre + sousCreer));
            Assert.That((Le(Creer).Actif, Le(Creer).EnCours, Le(Rejoindre).EnCours), Is.EqualTo((true, false, false)));
            Assert.That(Le(Rejoindre).Actif, Is.EqualTo(_pilote.Ecran.Champ.Code == LeCode));
            Assert.That(_calques.Q(className: "bandeau"), Is.Null);
            Assert.That(_reprises, Is.Zero);
        }

        void Saisir(string code) => _pilote.Ecran.Champ.Saisie.value = code;

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        // Sous son bouton.
        string Message(string libelle) => Le(libelle).parent.Q<Texte>(className: "action__message").text;

        void Toucher(string libelle) => Le(libelle).Appuyer();

        bool Affiche(string texte) => _calques.Query<Texte>().Where(element => element.text == texte).First() != null;

        VisualElement Pastille(int colorId) => _calques.Query(className: "pastille").AtIndex(colorId - 1);

        void Couleur(int colorId) => Envoyer(NavigationSubmitEvent.GetPooled(), Pastille(colorId));

        void Glisser(NavigationMoveEvent.Direction sens) => Envoyer(NavigationMoveEvent.GetPooled(sens), _calques.Q(className: "curseur__ligne"));

        static void Retour(VisualElement feuille) => Envoyer(NavigationCancelEvent.GetPooled(), feuille);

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
