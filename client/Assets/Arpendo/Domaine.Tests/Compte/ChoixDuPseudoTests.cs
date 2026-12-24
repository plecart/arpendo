using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// La logique de l'écran du choix du pseudo (spec UX §4.1 ; issue #189, « Décisions »), sur une
    /// fausse horloge et un faux compte qui retient ses réponses : quand une requête part, ce que dit le
    /// champ, la boîte de confirmation, et la relecture du compte après un envoi sans réponse. Ce
    /// fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ChoixDuPseudoTests
    {
        const string Aide = "3 à 16 caractères, lettres, chiffres, tiret et souligné.";
        const string Injoignable = "Le serveur ne répond pas.";
        const string AVerifier = "Ton pseudo sera vérifié au retour du réseau.";

        static readonly InvalidOperationException Panne = new InvalidOperationException("panne");

        // L'écran, son horloge et son réseau ; chaque signal est compté.
        sealed class Banc
        {
            double millisecondes;

            public Banc()
            {
                Choix = new ChoixDuPseudo(Compte, Textes.Fr);
                Choix.Change += () => Changements++;
                Choix.SequenceAReprendre += () => Reprises++;
            }

            public FauxCompte Compte { get; } = new FauxCompte();

            public ChoixDuPseudo Choix { get; }

            public bool Reseau { get; set; } = true;

            public int Changements { get; private set; }

            public int Reprises { get; private set; }

            public void Frapper(string texte) => Choix.Saisir(texte, TimeSpan.FromMilliseconds(millisecondes));

            /// <summary>Une image, après ce temps.</summary>
            public Task Passer(double duree = 0)
            {
                millisecondes += duree;
                return Choix.Tic(TimeSpan.FromMilliseconds(millisecondes), Reseau);
            }

            /// <summary>Une frappe, puis l'inactivité qui en fait rendre le verdict.</summary>
            public Task Taper(string texte)
            {
                Frapper(texte);
                return Passer(400);
            }

            public void Couper()
            {
                Reseau = false;
                Passer();
            }

            public Task Retablir()
            {
                Reseau = true;
                return Passer();
            }

            public void RepondreDisponible() => Repondre(true, null);

            public void Repondre(bool disponible, string motif) =>
                Compte.Disponibilites.Last().SetResult(new ReponseDeDisponibilite(Issues.De(IssueDEchange.Succes), disponible, motif));

            public void LireLeCompte(string pseudo, int appel = 0) =>
                Compte.Comptes[appel].SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.Succes), "compte-1", pseudo));

            /// <summary>« Alex », disponible, et la boîte ouverte.</summary>
            public void OuvrirLaBoite()
            {
                Taper("Alex");
                RepondreDisponible();
                Choix.Continuer();
            }

            /// <summary>L'envoi d'« Alex » resté sans réponse : la relecture du compte est due.</summary>
            public void PerdreLaReponse()
            {
                OuvrirLaBoite();
                Choix.Garder();
                Compte.Envois.Last().SetResult(Issues.De(IssueDEchange.DelaiDepasse));
            }

            /// <summary>Mène l'écran à un état, que nomme un mot.</summary>
            public void Mener(string etat)
            {
                switch (etat)
                {
                    case "depart": break;
                    case "saisie": Frapper("Alex"); break;
                    case "vide": Frapper("A"); Taper(""); break;
                    case "verification": Taper("Alex"); break;
                    case "hors-du-jeu": Taper("Al\u00E9x"); break;
                    case "espace": Taper("Al ex"); break;
                    case "trop-court": Taper("Al"); break;
                    case "trop-long": Taper("abcdefghijklmnopq"); break;
                    case "refuse": Taper("Alex"); Repondre(false, "pseudo_refuse"); break;
                    case "pris": Taper("Alex"); Repondre(false, "pseudo_indisponible"); break;
                    case "format-du-serveur": Taper("Alex"); Repondre(false, "pseudo_format"); break;
                    case "disponible": Taper("Alex"); RepondreDisponible(); break;
                    case "injoignable":
                        Taper("Alex");
                        Compte.Disponibilites.Last().SetResult(new ReponseDeDisponibilite(Issues.De(IssueDEchange.ErreurServeur)));
                        break;
                    case "hors-ligne": Taper("Alex"); Couper(); break;
                    case "hors-ligne-vide": Couper(); break;
                    case "hors-ligne-trop-court": Taper("Al"); Couper(); break;
                    default: throw new ArgumentOutOfRangeException(nameof(etat), etat, "Cet état n'a pas de scénario.");
                }
            }
        }

        static Banc A(string etat)
        {
            var banc = new Banc();
            banc.Mener(etat);
            return banc;
        }

        // ─── Les états du champ ─────────────────────────────────────────────────────────────────

        // Les lignes de la table « États du champ » de la spec UX §4.1, mot pour mot. Un pseudo trop
        // long, et un format que le serveur refuse seul, n'y ont pas de message : l'aide dit la règle. Hors
        // ligne non plus : l'aide y reste tant qu'aucune vérification n'attend le réseau, sans icône si le
        // champ est vide.
        [TestCase("depart", EtatDuChoix.Aide, IconeDuChoix.Aucune, Aide)]
        [TestCase("saisie", EtatDuChoix.Aide, IconeDuChoix.Aucune, Aide)]
        [TestCase("vide", EtatDuChoix.Aide, IconeDuChoix.Aucune, Aide)]
        [TestCase("verification", EtatDuChoix.Verification, IconeDuChoix.Aucune, "Vérification…")]
        [TestCase("hors-du-jeu", EtatDuChoix.Refus, IconeDuChoix.Erreur, "Pas de \u00E9 dans un pseudo.")]
        [TestCase("espace", EtatDuChoix.Refus, IconeDuChoix.Erreur, "Pas d'espace dans un pseudo.")]
        [TestCase("trop-court", EtatDuChoix.Refus, IconeDuChoix.Erreur, "Il faut au moins 3 caractères.")]
        [TestCase("trop-long", EtatDuChoix.Refus, IconeDuChoix.Erreur, Aide)]
        [TestCase("format-du-serveur", EtatDuChoix.Refus, IconeDuChoix.Erreur, Aide)]
        [TestCase("refuse", EtatDuChoix.Refus, IconeDuChoix.Erreur, "Ce pseudo n'est pas autorisé.")]
        [TestCase("pris", EtatDuChoix.Refus, IconeDuChoix.Erreur, "Alex est déjà pris.")]
        [TestCase("disponible", EtatDuChoix.Disponible, IconeDuChoix.Valide, "Alex est disponible.")]
        [TestCase("injoignable", EtatDuChoix.ServeurInjoignable, IconeDuChoix.Avertissement, Injoignable)]
        [TestCase("hors-ligne", EtatDuChoix.HorsLigne, IconeDuChoix.Avertissement, AVerifier)]
        [TestCase("hors-ligne-vide", EtatDuChoix.HorsLigne, IconeDuChoix.Aucune, Aide)]
        [TestCase("hors-ligne-trop-court", EtatDuChoix.HorsLigne, IconeDuChoix.Avertissement, Aide)]
        public void Chaque_etat_a_son_icone_son_message_et_ses_boutons(string scenario, EtatDuChoix etat, IconeDuChoix icone, string message)
        {
            var choix = A(scenario).Choix;

            Assert.That(choix.Etat, Is.EqualTo(etat));
            Assert.That(choix.Icone, Is.EqualTo(icone));
            Assert.That(choix.Message, Is.EqualTo(message));
            Assert.That(choix.PeutContinuer, Is.EqualTo(scenario == "disponible"));
            Assert.That(choix.PeutReessayer, Is.EqualTo(scenario == "injoignable"));
            Assert.That(choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
        }

        // ─── La frappe ──────────────────────────────────────────────────────────────────────────

        // Critère de #189 : une seule requête pour une rafale, 400 ms après la dernière frappe.
        [Test]
        public void Une_rafale_de_frappes_ne_produit_qu_une_requete_400_ms_apres_la_derniere()
        {
            var banc = new Banc();
            foreach (var texte in new[] { "Ale", "Alex", "Alexi" })
            {
                banc.Passer(399);
                banc.Frapper(texte);
            }

            banc.Passer(399);
            Assert.That(banc.Compte.Appels, Is.Empty);

            banc.Passer(1);
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alexi" }));

            banc.Passer(1000);
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alexi" }));
        }

        [TestCase("")]
        [TestCase("Al")]
        [TestCase("Al ex")]
        [TestCase("abcdefghijklmnopq")]
        public void Un_champ_vide_ou_un_format_invalide_ne_produit_aucune_requete(string texte)
        {
            var banc = new Banc();
            banc.Frapper("Alex");

            banc.Taper(texte);
            banc.Passer(1000);

            Assert.That(banc.Compte.Appels, Is.Empty);
        }

        [TestCase("verification")]
        [TestCase("trop-court")]
        [TestCase("pris")]
        [TestCase("disponible")]
        [TestCase("injoignable")]
        public void Une_frappe_remet_aussitot_l_aide(string etat)
        {
            var banc = A(etat);

            banc.Frapper("Alexi");

            Assert.That(banc.Choix.Texte, Is.EqualTo("Alexi"));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
            Assert.That(banc.Choix.Message, Is.EqualTo(Aide));
            Assert.That(banc.Choix.PeutContinuer, Is.False);
        }

        [Test]
        public void Un_texte_identique_est_sans_effet()
        {
            var banc = A("disponible");
            var changements = banc.Changements;

            banc.Taper("Alex");

            Assert.That(banc.Choix.PeutContinuer, Is.True);
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(1));
        }

        // Le compteur de caractères se lit sur Texte : il change même quand le message reste l'aide.
        [Test]
        public void Chaque_frappe_se_signale_une_fois()
        {
            var banc = new Banc();

            banc.Frapper("A");
            banc.Frapper("Al");

            Assert.That(banc.Changements, Is.EqualTo(2));
        }

        // ─── La validation : touche d'action, perte du focus ────────────────────────────────────

        [TestCase("Al", "Il faut au moins 3 caractères.")]
        [TestCase("Al ex", "Pas d'espace dans un pseudo.")]
        public void Valider_rend_aussitot_le_verdict_d_un_format_invalide(string texte, string message)
        {
            var banc = new Banc();
            banc.Frapper(texte);

            banc.Choix.Valider();

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Refus));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
        }

        // La touche d'action puis la perte du focus, puis l'inactivité : un verdict ne se signale qu'une
        // fois, et ne se redit donc pas au lecteur d'écran.
        [Test]
        public void Un_verdict_deja_rendu_ne_se_signale_pas_de_nouveau()
        {
            var banc = new Banc();
            banc.Frapper("Al");
            banc.Choix.Valider();
            var changements = banc.Changements;

            banc.Choix.Valider();
            banc.Passer(1000);

            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        // La perte du focus à l'ouverture de la boîte passe par là : rien ne s'écrase.
        [TestCase("depart")]
        [TestCase("vide")]
        [TestCase("saisie")]
        [TestCase("verification")]
        [TestCase("pris")]
        [TestCase("disponible")]
        [TestCase("injoignable")]
        [TestCase("hors-ligne")]
        public void Valider_est_sans_effet_hors_d_un_format_invalide(string etat)
        {
            var banc = A(etat);
            var (avant, message, changements, appels) = (banc.Choix.Etat, banc.Choix.Message, banc.Changements, banc.Compte.Appels.Count);

            banc.Choix.Valider();

            Assert.That(banc.Choix.Etat, Is.EqualTo(avant));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(appels));
        }

        [Test]
        public void Valider_un_format_valide_n_avance_ni_n_annule_la_requete()
        {
            var banc = A("saisie");

            banc.Choix.Valider();
            banc.Passer(399);
            Assert.That(banc.Compte.Appels, Is.Empty);

            banc.Passer(1);
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex" }));
        }

        [Test]
        public void Valider_hors_ligne_garde_l_etat_hors_ligne()
        {
            var banc = new Banc();
            banc.Couper();
            banc.Frapper("Al");

            banc.Choix.Valider();

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.HorsLigne));
        }

        // ─── La disponibilité ───────────────────────────────────────────────────────────────────

        // Critère de #189 : une réponse arrivée pour « Ale » quand le champ contient « Alex ».
        [Test]
        public void Une_reponse_pour_un_autre_texte_que_celui_du_champ_ne_change_rien()
        {
            var banc = new Banc();
            banc.Taper("Ale");
            banc.Frapper("Alex");
            var changements = banc.Changements;

            banc.RepondreDisponible();

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        // Le même texte, retapé : la réponse d'avant ne vaut plus, seule compte la dernière demande.
        [Test]
        public void Une_reponse_que_remplace_une_verification_plus_recente_ne_change_rien()
        {
            var banc = new Banc();
            banc.Taper("Alex");
            banc.Frapper("Ale");
            banc.Taper("Alex");

            banc.Compte.Disponibilites[0].SetResult(new ReponseDeDisponibilite(Issues.De(IssueDEchange.Succes), false, "pseudo_indisponible"));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));

            banc.RepondreDisponible();
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Disponible));
        }

        // Ce que le serveur ne rend pas : « disponible » avec un motif, un refus sans motif ou d'un
        // code qui n'est pas de cette route.
        [TestCase(true, "pseudo_refuse")]
        [TestCase(false, null)]
        [TestCase(false, "pseudo_deja_choisi")]
        [TestCase(false, "code_inconnu")]
        public void Une_disponibilite_incoherente_est_un_serveur_injoignable(bool disponible, string motif)
        {
            var banc = A("verification");

            banc.Repondre(disponible, motif);

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.ServeurInjoignable));
        }

        [Test]
        public void Reessayer_verifie_de_nouveau_le_meme_pseudo_sans_attendre()
        {
            var banc = A("injoignable");

            banc.Choix.Reessayer();

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex", "disponibilite:Alex" }));
        }

        [TestCase("depart")]
        [TestCase("saisie")]
        [TestCase("verification")]
        [TestCase("pris")]
        [TestCase("disponible")]
        [TestCase("hors-ligne")]
        public void Reessayer_est_sans_effet_hors_du_serveur_injoignable(string etat)
        {
            var banc = A(etat);
            var (avant, appels) = (banc.Choix.Etat, banc.Compte.Appels.Count);

            banc.Choix.Reessayer();

            Assert.That(banc.Choix.Etat, Is.EqualTo(avant));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(appels));
        }

        // ─── Le réseau absent ───────────────────────────────────────────────────────────────────

        [TestCase("depart", Aide)]
        [TestCase("saisie", AVerifier)]
        [TestCase("verification", AVerifier)]
        [TestCase("trop-court", Aide)]
        [TestCase("pris", AVerifier)]
        [TestCase("disponible", AVerifier)]
        [TestCase("injoignable", AVerifier)]
        public void Hors_ligne_l_emporte_sur_tout_autre_etat_et_n_envoie_rien(string etat, string message)
        {
            var banc = A(etat);
            var (changements, appels) = (banc.Changements, banc.Compte.Appels.Count);

            banc.Couper();
            banc.Passer(1000);

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.HorsLigne));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            Assert.That(banc.Choix.PeutContinuer, Is.False);
            Assert.That(banc.Changements, Is.EqualTo(changements + 1));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(appels));
        }

        [TestCase("verification")]
        [TestCase("pris")]
        [TestCase("disponible")]
        [TestCase("injoignable")]
        public void Au_retour_du_reseau_la_verification_repart_sans_frappe_ni_delai(string etat)
        {
            var banc = A(etat);
            banc.Couper();
            var changements = banc.Changements;

            banc.Retablir();
            banc.Passer(1000);

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));
            Assert.That(banc.Changements, Is.EqualTo(changements + 1));
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex", "disponibilite:Alex" }));
        }

        [TestCase("vide", EtatDuChoix.Aide, Aide)]
        [TestCase("trop-court", EtatDuChoix.Refus, "Il faut au moins 3 caractères.")]
        public void Au_retour_du_reseau_un_texte_sans_requete_reprend_son_verdict(string scenario, EtatDuChoix etat, string message)
        {
            var banc = A(scenario);
            banc.Couper();

            banc.Retablir();

            Assert.That(banc.Choix.Etat, Is.EqualTo(etat));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            Assert.That(banc.Compte.Appels, Is.Empty);
        }

        [Test]
        public void Une_requete_partie_avant_la_coupure_est_perimee()
        {
            var banc = A("verification");
            banc.Couper();

            banc.RepondreDisponible();
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.HorsLigne));

            banc.Retablir();
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));
        }

        // Le message suit chaque frappe, sans attendre l'inactivité : aucune requête n'en dépend.
        [TestCase("hors-ligne", "Alexi", AVerifier, IconeDuChoix.Avertissement)]
        [TestCase("hors-ligne", "Al", Aide, IconeDuChoix.Avertissement)]
        [TestCase("hors-ligne", "", Aide, IconeDuChoix.Aucune)]
        [TestCase("hors-ligne-vide", "Alex", AVerifier, IconeDuChoix.Avertissement)]
        public void Une_frappe_hors_ligne_garde_l_etat_hors_ligne_et_change_le_texte_et_son_message(string etat, string texte, string message, IconeDuChoix icone)
        {
            var banc = A(etat);
            var (changements, appels) = (banc.Changements, banc.Compte.Appels.Count);

            banc.Frapper(texte);
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            banc.Passer(400);

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.HorsLigne));
            Assert.That(banc.Choix.Texte, Is.EqualTo(texte));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            Assert.That(banc.Choix.Icone, Is.EqualTo(icone));
            Assert.That(banc.Changements, Is.EqualTo(changements + 1));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(appels));
        }

        // Le réseau revenu pendant la frappe : l'aide, et la requête attend l'inactivité.
        [Test]
        public void Au_retour_du_reseau_une_frappe_recente_attend_ses_400_ms()
        {
            var banc = new Banc();
            banc.Passer(1000);
            banc.Couper();
            banc.Frapper("Alex");

            banc.Reseau = true;
            banc.Passer(399);
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
            Assert.That(banc.Compte.Appels, Is.Empty);

            banc.Passer(1);
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex" }));
        }

        // ─── La boîte de confirmation ───────────────────────────────────────────────────────────

        [Test]
        public void Continuer_ouvre_la_boite_d_un_pseudo_disponible()
        {
            var banc = A("disponible");

            banc.Choix.Continuer();

            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Ouverte));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(1));
        }

        [TestCase("depart")]
        [TestCase("saisie")]
        [TestCase("verification")]
        [TestCase("trop-court")]
        [TestCase("pris")]
        [TestCase("injoignable")]
        [TestCase("hors-ligne")]
        public void Continuer_est_sans_effet_sans_pseudo_disponible(string etat)
        {
            var banc = A(etat);
            var changements = banc.Changements;

            banc.Choix.Continuer();

            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        [Test]
        public void Modifier_ferme_la_boite_garde_le_texte_et_le_verdict_et_n_envoie_rien()
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();

            banc.Choix.Modifier();
            banc.Passer(1000);

            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Choix.Texte, Is.EqualTo("Alex"));
            Assert.That(banc.Choix.PeutContinuer, Is.True);
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex" }));
        }

        [Test]
        public void Boite_fermee_modifier_et_garder_sont_sans_effet()
        {
            var banc = A("disponible");
            var changements = banc.Changements;

            banc.Choix.Modifier();
            banc.Choix.Garder();

            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(1));
        }

        // Le réseau perdu ne ferme pas la boîte : l'état hors ligne attend qu'elle le soit.
        [Test]
        public void Boite_ouverte_le_reseau_perdu_ne_change_rien_avant_sa_fermeture()
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();

            banc.Couper();
            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Ouverte));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Disponible));

            banc.Choix.Modifier();
            banc.Passer();
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.HorsLigne));
        }

        [Test]
        public void Boite_ouverte_une_frappe_la_ferme()
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();

            banc.Frapper("Alexi");

            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
        }

        // ─── L'enregistrement ───────────────────────────────────────────────────────────────────

        // Une écriture irréversible (décision 4 de #189) : un seul envoi, que rien ne double ni n'annule.
        [Test]
        public void Garder_n_envoie_qu_une_fois_et_rien_ne_change_pendant_l_envoi()
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();

            var envoi = banc.Choix.Garder();
            var changements = banc.Changements;
            banc.Choix.Garder();
            banc.Choix.Modifier();
            banc.Choix.Continuer();
            banc.Choix.Valider();
            banc.Taper("Alexi");
            banc.Couper();

            Assert.That(envoi.IsCompleted, Is.False);
            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Envoi));
            Assert.That(banc.Choix.Texte, Is.EqualTo("Alex"));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex", "pseudo:Alex" }));
        }

        // Le succès, et le compte qui a déjà un pseudo : la séquence le relit (décision 5 de #189).
        static readonly object[][] Enregistres =
        {
            new object[] { "succes", Issues.De(IssueDEchange.Succes) },
            new object[] { "deja-choisi", Issues.Refus(409, "pseudo_deja_choisi") },
        };

        [TestCaseSource(nameof(Enregistres))]
        public void Un_pseudo_enregistre_ferme_la_boite_et_reprend_la_sequence(string cas, IssueAuthentifiee issue)
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();
            banc.Choix.Garder();

            banc.Compte.Envois[0].SetResult(issue);

            Assert.That(banc.Reprises, Is.EqualTo(1));
            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Choix.Message, Is.EqualTo("Alex est disponible."));
        }

        // Un refus est une réponse : le compte n'est à relire ni avant la vérification suivante, ni sur un
        // pseudo déjà pris.
        [TestCase(409, "pseudo_indisponible", "Alex est déjà pris.")]
        [TestCase(422, "pseudo_refuse", "Ce pseudo n'est pas autorisé.")]
        [TestCase(422, "pseudo_format", Aide)]
        public void Un_refus_ferme_la_boite_et_se_dit_au_champ(int statut, string code, string message)
        {
            var banc = new Banc();
            banc.OuvrirLaBoite();
            banc.Choix.Garder();

            banc.Compte.Envois[0].SetResult(Issues.Refus(statut, code));

            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Refus));
            Assert.That(banc.Choix.Message, Is.EqualTo(message));
            Assert.That(banc.Reprises, Is.EqualTo(0));

            banc.Taper("Alexi");
            Assert.That(banc.Compte.Appels.Last(), Is.EqualTo("disponibilite:Alexi"));
            banc.Repondre(false, "pseudo_indisponible");
            Assert.That(banc.Choix.Message, Is.EqualTo("Alexi est déjà pris."));
        }

        // ─── Les issues sans réponse exploitable, de chaque appel ───────────────────────────────

        // Les trois appels qui peuvent échouer.
        public enum Appel
        {
            Disponibilite,
            Relecture,
            Enregistrement,
        }

        static readonly Appel[] Appels = { Appel.Disponibilite, Appel.Relecture, Appel.Enregistrement };

        // L'écran arrêté sur l'attente de cet appel, sa tâche, et de quoi y répondre.
        static (Banc Banc, Task Tache, Action<IssueAuthentifiee> Repondre, Action<Exception> Lever) EnAttente(Appel appel)
        {
            var banc = new Banc();
            switch (appel)
            {
                case Appel.Disponibilite:
                    var verification = banc.Taper("Alex");
                    return (banc, verification, issue => banc.Compte.Disponibilites[0].SetResult(new ReponseDeDisponibilite(issue)), banc.Compte.Disponibilites[0].SetException);
                case Appel.Relecture:
                    banc.PerdreLaReponse();
                    var relecture = banc.Choix.Reessayer();
                    return (banc, relecture, issue => banc.Compte.Comptes[0].SetResult(new ReponseDuCompte(issue)), banc.Compte.Comptes[0].SetException);
                default:
                    banc.OuvrirLaBoite();
                    var envoi = banc.Choix.Garder();
                    return (banc, envoi, banc.Compte.Envois[0].SetResult, banc.Compte.Envois[0].SetException);
            }
        }

        // La boîte est fermée, « Le serveur ne répond pas. », et l'essai suivant : il relit d'abord le
        // compte, sauf si aucun envoi n'est resté sans réponse.
        static void VerifierLeServeurInjoignable(Banc banc, Appel appel)
        {
            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.ServeurInjoignable));
            Assert.That(banc.Choix.Message, Is.EqualTo(Injoignable));
            Assert.That(banc.Choix.PeutReessayer, Is.True);
            Assert.That(banc.Reprises, Is.EqualTo(0));

            var appels = banc.Compte.Appels.Count;
            banc.Choix.Reessayer();
            Assert.That(banc.Compte.Appels.Skip(appels), Is.EqualTo(new[] { appel == Appel.Disponibilite ? "disponibilite:Alex" : "compte" }));
        }

        // Le 401 n'arrive jamais ici : rejoué une fois, il est une session perdue.
        static readonly IssueDEchange[] AReprendre = { IssueDEchange.NonAuthentifie, IssueDEchange.CompteBanni, IssueDEchange.MiseAJourRequise };

        // Toutes les valeurs d'IssueDEchange, hors du succès : une valeur ajoutée rougit dans Issues.De.
        static IEnumerable<object[]> IssuesDEchange() =>
            from appel in Appels
            from IssueDEchange issue in Enum.GetValues(typeof(IssueDEchange))
            where issue != IssueDEchange.Succes
            select new object[] { appel, issue };

        [TestCaseSource(nameof(IssuesDEchange))]
        public void Une_issue_autre_qu_un_succes_est_un_serveur_injoignable_ou_reprend_la_sequence(Appel appel, IssueDEchange issue)
        {
            var (banc, tache, repondre, _) = EnAttente(appel);
            Assert.That(tache.IsCompleted, Is.False);

            repondre(Issues.De(issue));

            Assert.That(tache.IsCompleted, Is.True);
            if (Array.IndexOf(AReprendre, issue) >= 0)
                VerifierLaReprise(banc);
            else
                VerifierLeServeurInjoignable(banc, appel);
        }

        // Chaque réponse du relais sans jeton d'accès, et si la séquence, qui la traite, est à reprendre.
        static readonly (ReponseDuRelais Reponse, bool Reprise)[] SansJeton =
        {
            (new AucuneSession(), true),
            (new SessionPerdue("session_remplacee"), true),
            (new SessionPerdue("compte_banni"), true),
            (new MiseAJourRequise(), true),
            (new JetonIndisponible(IssueDEchange.PasDeReseau), false),
            (new JetonIndisponible(IssueDEchange.ErreurServeur), false),
            (new Echec("interne"), false),
            (new Annule(), false),
            (new Fait(), false),
            (new SessionOuverte("jeton", 1, "compte", null, null), false),
        };

        static IEnumerable<object[]> ReponsesSansJeton() =>
            from appel in Appels
            from cas in SansJeton
            select new object[] { appel, cas.Reponse, cas.Reprise };

        [TestCaseSource(nameof(ReponsesSansJeton))]
        public void Une_reponse_sans_jeton_reprend_la_sequence_ou_est_un_serveur_injoignable(Appel appel, ReponseDuRelais reponse, bool reprise)
        {
            var (banc, _, repondre, _) = EnAttente(appel);

            repondre(Issues.De(reponse));

            if (reprise)
                VerifierLaReprise(banc);
            else
                VerifierLeServeurInjoignable(banc, appel);
        }

        // Une réponse du relais ajoutée sans son cas rougit ici.
        [Test]
        public void La_table_couvre_chaque_reponse_du_relais_sans_jeton()
        {
            var reponses = typeof(ReponseDuRelais).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && type != typeof(Jeton));

            Assert.That(SansJeton.Select(cas => cas.Reponse.GetType()).Distinct(), Is.EquivalentTo(reponses));
        }

        [TestCaseSource(nameof(Appels))]
        public void Une_exception_est_un_serveur_injoignable_et_remonte_par_la_tache(Appel appel)
        {
            var (banc, tache, _, lever) = EnAttente(appel);

            lever(Panne);

            Assert.That(tache.Exception?.InnerException, Is.SameAs(Panne));
            VerifierLeServeurInjoignable(banc, appel);
        }

        [Test]
        public void Une_exception_perimee_remonte_sans_changer_l_ecran()
        {
            var (banc, tache, _, lever) = EnAttente(Appel.Disponibilite);
            banc.Frapper("Alexi");

            lever(Panne);

            Assert.That(tache.Exception?.InnerException, Is.SameAs(Panne));
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
        }

        // ─── La relecture du compte, après un envoi sans réponse ────────────────────────────────

        // Ce qui lance la vérification suivante, et le pseudo du champ à ce moment-là.
        static Task Relancer(Banc banc, string voie)
        {
            switch (voie)
            {
                case "reessayer": return banc.Choix.Reessayer();
                case "frappe": return banc.Taper("Alexi");
                default:
                    banc.Couper();
                    return banc.Retablir();
            }
        }

        // Critère de #189 : le pseudo était enregistré, la séquence continue, et « est déjà pris » ne
        // s'affiche pas.
        [TestCase("reessayer")]
        [TestCase("frappe")]
        [TestCase("retour-du-reseau")]
        public void Un_compte_relu_avec_un_pseudo_reprend_la_sequence_sans_verifier(string voie)
        {
            var banc = new Banc();
            banc.PerdreLaReponse();

            Relancer(banc, voie);
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));
            banc.LireLeCompte("Alex");

            Assert.That(banc.Compte.Appels, Is.EqualTo(new[] { "disponibilite:Alex", "pseudo:Alex", "compte" }));
            VerifierLaReprise(banc);
        }

        [TestCase("reessayer", "Alex")]
        [TestCase("frappe", "Alexi")]
        [TestCase("retour-du-reseau", "Alex")]
        public void Un_compte_relu_sans_pseudo_laisse_partir_la_disponibilite_et_n_est_plus_a_relire(string voie, string pseudo)
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            Relancer(banc, voie);

            banc.LireLeCompte(null);
            Assert.That(banc.Compte.Appels.Skip(2), Is.EqualTo(new[] { "compte", "disponibilite:" + pseudo }));
            banc.RepondreDisponible();
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Disponible));

            banc.Taper("Alexia");
            Assert.That(banc.Compte.Appels.Skip(4), Is.EqualTo(new[] { "disponibilite:Alexia" }));
        }

        // Les trois appels qui suivent un envoi sans réponse — la relecture du compte, la disponibilité, un
        // second envoi —, et ce que l'écran en conclut : l'envoi peut encore aboutir entre deux. Chaque mot
        // est la réponse au dernier appel parti ; sans message, la séquence reprend.
        [TestCase("compte:Alex", "compte", null)]
        [TestCase("compte: disponible envoi:pseudo_deja_choisi", "compte disponibilite:Alex pseudo:Alex", null)]
        [TestCase("compte: pseudo_indisponible compte:Alex", "compte disponibilite:Alex compte", null)]
        [TestCase("compte: pseudo_indisponible compte:", "compte disponibilite:Alex compte", "Alex est déjà pris.")]
        [TestCase("compte: pseudo_indisponible panne", "compte disponibilite:Alex compte", Injoignable)]
        [TestCase("compte: pseudo_refuse", "compte disponibilite:Alex", "Ce pseudo n'est pas autorisé.")]
        [TestCase("compte: disponible envoi:pseudo_indisponible", "compte disponibilite:Alex pseudo:Alex", "Alex est déjà pris.")]
        public void Apres_un_envoi_sans_reponse_un_pseudo_n_est_dit_deja_pris_que_par_un_autre(string reponses, string appels, string message)
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            var avant = banc.Compte.Appels.Count;
            banc.Choix.Reessayer();

            foreach (var reponse in reponses.Split(' '))
                RepondreAuDernierAppel(banc, reponse);

            Assert.That(banc.Compte.Appels.Skip(avant), Is.EqualTo(appels.Split(' ')));
            if (message == null)
                VerifierLaReprise(banc);
            else
                Assert.That(banc.Choix.Message, Is.EqualTo(message));
        }

        static void RepondreAuDernierAppel(Banc banc, string reponse)
        {
            switch (reponse)
            {
                case "compte:": banc.LireLeCompte(null, banc.Compte.Comptes.Count - 1); break;
                case "compte:Alex": banc.LireLeCompte("Alex", banc.Compte.Comptes.Count - 1); break;
                case "panne": banc.Compte.Comptes.Last().SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.ErreurServeur))); break;
                case "disponible": banc.RepondreDisponible(); break;
                case "envoi:pseudo_deja_choisi":
                case "envoi:pseudo_indisponible":
                    banc.Choix.Continuer();
                    banc.Choix.Garder();
                    banc.Compte.Envois.Last().SetResult(Issues.Refus(409, reponse.Substring("envoi:".Length)));
                    break;
                default: banc.Repondre(false, reponse); break;
            }
        }

        // Le premier envoi peut encore aboutir après le refus du second, et après une exception.
        [TestCase(false)]
        [TestCase(true)]
        public void Un_envoi_sans_reponse_se_retient_jusqu_a_la_fin(bool exception)
        {
            var banc = new Banc();
            if (exception)
            {
                banc.OuvrirLaBoite();
                banc.Choix.Garder();
                banc.Compte.Envois.Last().SetException(Panne);
            }
            else
            {
                banc.PerdreLaReponse();
            }
            banc.Taper("Alexi");
            banc.LireLeCompte(null);
            banc.RepondreDisponible();
            banc.Choix.Continuer();
            banc.Choix.Garder();
            banc.Compte.Envois.Last().SetResult(Issues.Refus(409, "pseudo_indisponible"));

            banc.Taper("Alex");
            banc.Repondre(false, "pseudo_indisponible");
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Verification));
            banc.LireLeCompte("Alex", appel: 1);

            VerifierLaReprise(banc);
        }

        // Une frappe pendant la relecture qui suit « déjà pris » : sans pseudo, elle est périmée.
        [Test]
        public void Un_compte_sans_pseudo_relu_apres_deja_pris_ne_dit_rien_d_un_autre_texte()
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.LireLeCompte(null);
            banc.Repondre(false, "pseudo_indisponible");
            banc.Frapper("Alexi");
            var changements = banc.Changements;

            banc.LireLeCompte(null, appel: 1);

            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));
            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        // Une frappe pendant la relecture, même d'un format invalide : le pseudo lu, lui, ne se périme pas.
        [TestCase("Alexi")]
        [TestCase("Al")]
        public void Un_pseudo_relu_reprend_la_sequence_meme_si_le_texte_a_change(string texte)
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.Frapper(texte);

            banc.LireLeCompte("Alex");

            VerifierLaReprise(banc);
        }

        // Lu avant la frappe, le compte sans pseudo ne prouve rien pour la suite : il est relu.
        [Test]
        public void Un_compte_sans_pseudo_lu_pour_un_autre_texte_reste_a_relire()
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.Frapper("Alexi");

            banc.LireLeCompte(null);
            Assert.That(banc.Choix.Etat, Is.EqualTo(EtatDuChoix.Aide));

            banc.Passer(400);
            Assert.That(banc.Compte.Appels.Skip(2), Is.EqualTo(new[] { "compte", "compte" }));
        }

        // Un succès dont le corps ne porte pas de compte ne dit rien du pseudo.
        [Test]
        public void Un_compte_illisible_est_un_serveur_injoignable_et_reste_a_relire()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Relecture);

            repondre(Issues.De(IssueDEchange.Succes));

            VerifierLeServeurInjoignable(banc, Appel.Relecture);
        }

        // Un format invalide se dit sans requête : la relecture attend la vérification suivante.
        [Test]
        public void Un_format_invalide_ne_relit_pas_le_compte_et_le_laisse_a_relire()
        {
            var banc = new Banc();
            banc.PerdreLaReponse();

            banc.Taper("Al");
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(2));

            banc.Taper("Alexi");
            Assert.That(banc.Compte.Appels.Skip(2), Is.EqualTo(new[] { "compte" }));
        }

        // ─── La reprise de la séquence ──────────────────────────────────────────────────────────

        // Signalée une fois, la boîte fermée ; ensuite plus aucune entrée n'a d'effet.
        static void VerifierLaReprise(Banc banc)
        {
            Assert.That(banc.Reprises, Is.EqualTo(1));
            Assert.That(banc.Choix.Boite, Is.EqualTo(BoiteDeConfirmation.Fermee));
            var (texte, changements, appels) = (banc.Choix.Texte, banc.Changements, banc.Compte.Appels.Count);

            banc.Choix.Valider();
            banc.Choix.Reessayer();
            banc.Choix.Continuer();
            banc.Choix.Garder();
            banc.Choix.Modifier();
            banc.Taper("Autre");
            banc.Couper();
            banc.Retablir();

            Assert.That(banc.Choix.Texte, Is.EqualTo(texte));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Compte.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Reprises, Is.EqualTo(1));
        }

        [Test]
        public void Deux_relectures_en_vol_ne_reprennent_la_sequence_qu_une_fois()
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.Taper("Alexi");

            banc.LireLeCompte("Alex", appel: 0);
            banc.LireLeCompte("Alex", appel: 1);

            VerifierLaReprise(banc);
        }

        // La seconde relecture a échoué, la première, lente, rend le pseudo : « Réessayer » est encore
        // affiché, et ne fait plus rien.
        [Test]
        public void Un_pseudo_relu_apres_un_echec_reprend_la_sequence()
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.Taper("Alexi");
            banc.Compte.Comptes[1].SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.ErreurServeur)));

            banc.LireLeCompte("Alex", appel: 0);

            VerifierLaReprise(banc);
        }

        // Une relecture lente, revenue pendant un second envoi : le pseudo est déjà choisi, et la
        // réponse de l'envoi, ou son exception, ne change plus rien.
        [TestCase(false)]
        [TestCase(true)]
        public void Un_pseudo_relu_pendant_un_envoi_ferme_la_boite_et_reprend_la_sequence(bool exception)
        {
            var banc = new Banc();
            banc.PerdreLaReponse();
            banc.Choix.Reessayer();
            banc.Taper("Alexi");
            banc.LireLeCompte(null, appel: 1);
            banc.RepondreDisponible();
            banc.Choix.Continuer();
            banc.Choix.Garder();

            banc.LireLeCompte("Alex", appel: 0);
            var changements = banc.Changements;
            if (exception)
                banc.Compte.Envois.Last().SetException(Panne);
            else
                banc.Compte.Envois.Last().SetResult(Issues.Refus(409, "pseudo_indisponible"));

            Assert.That(banc.Changements, Is.EqualTo(changements));
            VerifierLaReprise(banc);
        }
    }
}
