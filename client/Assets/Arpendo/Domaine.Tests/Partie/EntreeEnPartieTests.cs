using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// La logique du parcours d'entrée en partie (spec UX §5 à §6 ; issues #190 et #251), sur une fausse partie
    /// qui retient ses réponses : ce qu'un geste envoie, la page où il mène, ce que l'écran dit, et la relecture
    /// de la partie active après une entrée sans réponse. Ce fichier tourne par <c>dotnet test</c> et en
    /// EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EntreeEnPartieTests
    {
        const string LeCode = "K7MP2Q";
        const string Injoignable = "Le serveur ne répond pas.";
        const string VientDEtrePrise = "Cette couleur vient d'être prise. Choisis-en une autre.";
        const string ErreurDeLaGrille = "Les couleurs disponibles ne sont pas arrivées.";

        static readonly InvalidOperationException Panne = new InvalidOperationException("panne");

        static readonly PartieActive EnCours =
            new PartieActive("partie-1", LeCode, new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), 300, 3, "plein");

        static readonly DureeDePartie DeuxHeures = DureeDePartie.Toutes[2];

        // Les bancs du test en cours.
        static readonly List<Banc> Bancs = new List<Banc>();

        [SetUp]
        public void Preparer() => Bancs.Clear();

        // La vue ne relit les sorties qu'à Change : tout ce qui a changé s'y est signalé.
        [TearDown]
        public void Verifier_que_chaque_changement_s_est_signale()
        {
            foreach (var banc in Bancs)
                Assert.That(banc.Photo, Is.EqualTo(banc.PhotoSignalee));
        }

        // Le parcours ; chaque signal est compté.
        sealed class Banc
        {
            public Banc(bool avertissementAccepte = true)
            {
                Entree = new EntreeEnPartie(Partie, Textes.Fr, avertissementAccepte);
                PhotoSignalee = Photo;
                Entree.Change += () =>
                {
                    Changements++;
                    PhotoSignalee = Photo;
                };
                Entree.SequenceAReprendre += () => Reprises++;
                Bancs.Add(this);
            }

            public FaussePartieDuJoueur Partie { get; } = new FaussePartieDuJoueur();

            public EntreeEnPartie Entree { get; }

            public int Changements { get; private set; }

            public int Reprises { get; private set; }

            public string DernierAppel => Partie.Appels.LastOrDefault();

            /// <summary><see cref="Photo"/> au dernier <see cref="EntreeEnPartie.Change"/>.</summary>
            public string PhotoSignalee { get; private set; }

            /// <summary>Tout ce que la vue lit, en une ligne.</summary>
            public string Photo => string.Join(" | ", Entree.Duree.Secondes, Entree.Code, Entree.ActionEnCours, Entree.Page, Entree.AvertissementAccepte,
                string.Join(",", Entree.CouleursPrises), Entree.CouleurChoisie, Entree.Grille,
                Entree.MessageDeRejoindre, Entree.IconeDeRejoindre, Entree.CodeRefuse, Entree.MessageDeCreer, Entree.IconeDeCreer, Entree.MessageDeLaGrille, Entree.MessageDeJouer,
                Entree.PeutCreer, Entree.PeutRejoindre, Entree.PeutContinuer, Entree.PeutJouer, Entree.PeutReessayer, Entree.PeutRevenir);

            // ─── Les réponses, au dernier appel de leur route ───────────────────────────────────

            public void LireLaPartie(PartieActive partie, bool avertissementLu = false) =>
                Partie.Parties.Last().SetResult(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), partie, avertissementLu));

            public void EchouerLaPartie(IssueAuthentifiee issue) => Partie.Parties.Last().SetResult(new ReponseDeMaPartie(issue));

            public void LireLesCouleurs(params int[] prises) =>
                Partie.Codes.Last().SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.Succes), prises));

            public void EchouerLeCode(IssueAuthentifiee issue) => Partie.Codes.Last().SetResult(new ReponseDInvitation(issue));

            public void EchouerLEntree(IssueAuthentifiee issue) => Partie.Entrees.Last().SetResult(new ReponseDeParticipation(issue));

            // ─── Les étapes du parcours ─────────────────────────────────────────────────────────

            /// <summary>La page des couleurs, d'une partie à créer.</summary>
            public void OuvrirPourCreer()
            {
                Entree.Creer();
                LireLaPartie(null);
            }

            /// <summary>La page des couleurs, d'une partie à rejoindre où 1 et 2 sont prises.</summary>
            public void OuvrirPourRejoindre()
            {
                Entree.Saisir(LeCode);
                Entree.Rejoindre();
                LireLesCouleurs(1, 2);
            }

            public void Ouvrir(bool parLeCode)
            {
                if (parLeCode)
                    OuvrirPourRejoindre();
                else
                    OuvrirPourCreer();
            }

            /// <summary>« Lève la tête », la couleur 3 choisie, sur un compte qui n'a pas accepté l'avertissement.</summary>
            public void LeverLaTete(bool parLeCode)
            {
                Ouvrir(parLeCode);
                Entree.ChoisirLaCouleur(3);
                Entree.Suivant();
            }

            /// <summary>« Jouer », la couleur 3 choisie, sur la page qui le porte pour ce compte.</summary>
            public Task Jouer(bool parLeCode)
            {
                Ouvrir(parLeCode);
                Entree.ChoisirLaCouleur(3);
                Entree.Suivant();
                return Entree.Jouer();
            }

            /// <summary>« Jouer » de « Lève la tête » échoue ; le retour ramène aux couleurs.</summary>
            public void EchouerPuisRevenirAuxCouleurs(bool parLeCode)
            {
                FinsDeLEntree["panne"](this);
                RevenirAuxCouleurs(parLeCode);
            }

            /// <summary>Le retour de « Lève la tête » aux couleurs, relues si la partie se rejoint.</summary>
            public void RevenirAuxCouleurs(bool parLeCode)
            {
                Entree.Revenir();
                if (parLeCode)
                    LireLesCouleurs(1, 2);
            }

            /// <summary>Un envoi resté sans réponse, la partie active relue sans en trouver, de retour à l'Accueil.</summary>
            public void PerdreUneEntree(bool parLeCode = true)
            {
                Jouer(parLeCode);
                EchouerLEntree(Issues.De(IssueDEchange.DelaiDepasse));
                LireLaPartie(null);
                Entree.Revenir();
                Entree.Saisir(LeCode);
            }
        }

        static void VerifierLaReprise(Banc banc)
        {
            Assert.That(banc.Reprises, Is.EqualTo(1));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));
            Assert.That(Messages(banc), Is.Empty);

            // Plus rien n'a d'effet.
            VerifierSansEffet(banc, Gestes.Keys.ToArray());
            Assert.That(banc.Reprises, Is.EqualTo(1));
        }

        // Les messages affichés, chacun avec sa place.
        static string[] Messages(Banc banc) => new[]
        {
            ("rejoindre", banc.Entree.MessageDeRejoindre),
            ("creer", banc.Entree.MessageDeCreer),
            ("grille", banc.Entree.MessageDeLaGrille),
            ("jouer", banc.Entree.MessageDeJouer),
        }.Where(message => message.Item2 != "").Select(message => message.Item1 + " : " + message.Item2).ToArray();

        // Chaque geste, tel qu'il aurait un effet si rien ne l'en empêchait.
        static readonly Dictionary<string, Action<EntreeEnPartie>> Gestes = new Dictionary<string, Action<EntreeEnPartie>>
        {
            { "duree", entree => entree.ChoisirLaDuree(DeuxHeures) },
            { "frappe", entree => entree.Saisir("ACDEFH") },
            { "coller", entree => entree.Coller("HFEDCA") },
            { "creer", entree => entree.Creer() },
            { "rejoindre", entree => entree.Rejoindre() },
            { "couleur", entree => entree.ChoisirLaCouleur(4) },
            { "suivant", entree => entree.Suivant() },
            { "jouer", entree => entree.Jouer() },
            { "revenir", entree => entree.Revenir() },
            { "reessayer", entree => entree.Reessayer() },
            { "premier-plan", entree => entree.RevenirAuPremierPlan() },
        };

        static void VerifierSansEffet(Banc banc, params string[] gestes)
        {
            var (photo, appels, changements) = (banc.Photo, banc.Partie.Appels.Count, banc.Changements);
            foreach (var geste in gestes)
            {
                Gestes[geste](banc.Entree);
                Assert.That(banc.Photo, Is.EqualTo(photo), geste);
                Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels), geste);
                Assert.That(banc.Changements, Is.EqualTo(changements), geste);
            }
        }

        // ─── L'Accueil ──────────────────────────────────────────────────────────────────────────

        // Le champ vide n'a pas de message (spec UX §5.2).
        [Test]
        public void Au_depart_24_h_un_champ_vide_et_aucun_message()
        {
            var banc = new Banc();
            var entree = banc.Entree;

            Assert.That(entree.Duree, Is.SameAs(DureeDePartie.Preselection));
            Assert.That(entree.Code, Is.EqualTo(""));
            Assert.That(Messages(banc), Is.Empty);
            Assert.That(entree.Page, Is.EqualTo(PageDEntree.Accueil));
            Assert.That(entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(entree.CouleurChoisie, Is.Null);
            Assert.That(entree.PeutCreer, Is.True);
            Assert.That(entree.PeutRejoindre, Is.False);
            Assert.That(entree.PeutRevenir, Is.False);
        }

        [Test]
        public void Une_duree_choisie_se_signale_une_fois()
        {
            var banc = new Banc();

            banc.Entree.ChoisirLaDuree(DeuxHeures);
            banc.Entree.ChoisirLaDuree(DeuxHeures);

            Assert.That(banc.Entree.Duree, Is.SameAs(DeuxHeures));
            Assert.That(banc.Changements, Is.EqualTo(1));
        }

        // La table « États du champ » de la spec UX §5.2, avant toute vérification.
        [TestCase("K7M", "K7M", false)]
        [TestCase("k7m-p2q", LeCode, true)]
        [TestCase(LeCode, LeCode, true)]
        [TestCase("O0", "", false)]
        public void Le_code_se_normalise_sans_message_et_seul_un_code_complet_se_rejoint(string saisie, string code, bool complet)
        {
            var banc = new Banc();

            banc.Entree.Saisir(saisie);

            Assert.That(banc.Entree.Code, Is.EqualTo(code));
            Assert.That(Messages(banc), Is.Empty);
            Assert.That(banc.Entree.PeutRejoindre, Is.EqualTo(complet));
        }

        [Test]
        public void Une_frappe_qui_ne_change_pas_le_code_est_sans_effet()
        {
            var banc = new Banc();
            banc.Entree.Saisir(LeCode);
            var changements = banc.Changements;

            banc.Entree.Saisir(LeCode + "X");

            Assert.That(banc.Entree.Code, Is.EqualTo(LeCode));
            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        [Test]
        public void Rejoindre_est_sans_effet_sur_un_code_incomplet()
        {
            var banc = new Banc();
            banc.Entree.Saisir("K7MP2");

            VerifierSansEffet(banc, "rejoindre");
        }

        // « Coller » (spec UX §1.7) : le code trouvé remplace la saisie, et rien ne part tout seul.
        [TestCase("")]
        [TestCase("ACD")]
        [TestCase("ACDEFH")]
        [TestCase(LeCode)]
        public void Un_code_colle_remplace_la_saisie_sans_rien_envoyer(string saisie)
        {
            var banc = new Banc();
            banc.Entree.Saisir(saisie);

            banc.Entree.Coller("Rejoins ma partie sur Arpendo, le code est K7MP2Q.");

            Assert.That(banc.Entree.Code, Is.EqualTo(LeCode));
            Assert.That(banc.Entree.PeutRejoindre, Is.True);
            Assert.That(banc.Partie.Appels, Is.Empty);
        }

        // Le message part avec un code trouvé, fût-il le même ; sans code, il reste.
        [TestCase("k7m-p2q", true)]
        [TestCase("ACDEFH", true)]
        [TestCase("Rejoins ma partie sur Arpendo", false)]
        [TestCase("", false)]
        public void Un_texte_colle_n_efface_le_message_que_s_il_porte_un_code(string texte, bool trouve)
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Verification);
            repondre(Issues.Refus(409, "code_inconnu"));
            var photo = banc.Photo;

            banc.Entree.Coller(texte);

            Assert.That(Messages(banc), Is.EqualTo(trouve ? new string[0] : new[] { "rejoindre : Ce code n'existe pas." }));
            if (!trouve)
                Assert.That(banc.Photo, Is.EqualTo(photo));
        }

        [Test]
        public void Sur_l_Accueil_les_gestes_des_autres_pages_sont_sans_effet([Values] bool avertissementAccepte)
        {
            var banc = new Banc(avertissementAccepte);
            banc.Entree.Saisir(LeCode);

            VerifierSansEffet(banc, "couleur", "suivant", "jouer", "revenir", "reessayer", "premier-plan");
        }

        // ─── « Créer la partie » et « Rejoindre » ouvrent la page des couleurs ──────────────────

        [Test]
        public void Creer_lit_la_partie_active_sans_reprise_et_n_ouvre_les_couleurs_qu_a_sa_reponse()
        {
            var banc = new Banc();

            banc.Entree.Creer();
            Assert.That(banc.Partie.Appels, Is.EqualTo(new[] { "partie" }));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Creation));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));

            banc.LireLaPartie(null);
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That(banc.Entree.CouleursPrises, Is.Empty);
        }

        [Test]
        public void Rejoindre_verifie_le_code_et_garde_les_couleurs_prises()
        {
            var banc = new Banc();
            banc.Entree.Saisir(LeCode);

            banc.Entree.Rejoindre();
            Assert.That(banc.Partie.Appels, Is.EqualTo(new[] { "code:K7MP2Q" }));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Verification));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));

            banc.LireLesCouleurs(1, 2);
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
        }

        // Décision du mainteneur du 27 décembre 2026 : une partie trouvée est la sienne, il y entre.
        [Test]
        public void Creer_avec_une_partie_active_y_mene_le_joueur()
        {
            var banc = new Banc();
            banc.Entree.Creer();

            banc.LireLaPartie(EnCours);

            VerifierLaReprise(banc);
        }

        // Une seule des deux sources suffit à l'accepter : l'arrivée sur l'Accueil, ou la lecture de « Créer ».
        // Dans tous les cas, la page des couleurs vient d'abord.
        [TestCase(false, false, false)]
        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, true)]
        public void La_couleur_vient_d_abord_et_son_bouton_dit_Jouer_si_l_avertissement_est_accepte(bool aLArrivee, bool duServeur, bool accepte)
        {
            var banc = new Banc(aLArrivee);
            banc.Entree.Creer();

            banc.LireLaPartie(null, duServeur);
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That(banc.Entree.AvertissementAccepte, Is.EqualTo(accepte));
            Assert.That(banc.Entree.PeutContinuer || banc.Entree.PeutJouer, Is.False, "sans couleur");
            VerifierSansEffet(banc, "suivant", "jouer");

            banc.Entree.ChoisirLaCouleur(3);
            Assert.That(banc.Entree.PeutContinuer, Is.EqualTo(!accepte));
            Assert.That(banc.Entree.PeutJouer, Is.EqualTo(accepte));
            VerifierSansEffet(banc, accepte ? "suivant" : "jouer");
        }

        // Une lecture de « Créer » vaut pour « Rejoindre », qui n'en a pas.
        [Test]
        public void Un_avertissement_accepte_du_serveur_le_reste_pour_rejoindre()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Entree.Creer();
            banc.LireLaPartie(null, avertissementLu: true);
            banc.Entree.Revenir();

            banc.OuvrirPourRejoindre();

            Assert.That(banc.Entree.AvertissementAccepte, Is.True);
        }

        // Seul un refus du code met le champ en danger (spec UX §1.9) ; une panne n'en refuse aucun.
        [TestCase("code_inconnu", true)]
        [TestCase("partie_terminee", true)]
        [TestCase("partie_complete", true)]
        [TestCase("deja_dans_une_partie", true)]
        [TestCase("hors ligne", false)]
        [TestCase("autre", false)]
        public void Un_refus_du_code_met_le_champ_en_danger_une_panne_non_jusqu_a_la_frappe_suivante(string reponse, bool refuse)
        {
            var banc = new Banc();
            Assert.That((banc.Entree.IconeDeRejoindre, banc.Entree.CodeRefuse), Is.EqualTo((IconeDeMessage.Aucune, false)));
            banc.Entree.Saisir(LeCode);
            banc.Entree.Rejoindre();

            banc.EchouerLeCode(reponse == "hors ligne" ? Issues.De(IssueDEchange.PasDeReseau) : Issues.Refus(409, reponse));
            Assert.That((banc.Entree.IconeDeRejoindre, banc.Entree.CodeRefuse), Is.EqualTo((refuse ? IconeDeMessage.Erreur : IconeDeMessage.Avertissement, refuse)));
            Assert.That(banc.Entree.IconeDeCreer, Is.EqualTo(IconeDeMessage.Aucune));

            banc.Entree.Saisir("K7MP2");
            Assert.That((banc.Entree.IconeDeRejoindre, banc.Entree.CodeRefuse), Is.EqualTo((IconeDeMessage.Aucune, false)));
        }

        [TestCase(IssueDEchange.PasDeReseau)]
        [TestCase(IssueDEchange.ErreurServeur)]
        public void Un_echec_de_creer_porte_un_avertissement(IssueDEchange issue)
        {
            var banc = new Banc();
            Assert.That(banc.Entree.IconeDeCreer, Is.EqualTo(IconeDeMessage.Aucune));
            banc.Entree.Creer();

            banc.EchouerLaPartie(Issues.De(issue));

            Assert.That((banc.Entree.IconeDeCreer, banc.Entree.IconeDeRejoindre, banc.Entree.CodeRefuse), Is.EqualTo((IconeDeMessage.Avertissement, IconeDeMessage.Aucune, false)));
        }

        // ─── La couleur ─────────────────────────────────────────────────────────────────────────

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(10, true)]
        [TestCase(11, false)]
        public void Seule_une_couleur_libre_de_la_palette_se_choisit_et_rend_l_entree_active(int colorId, bool libre)
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            Assert.That(banc.Entree.PeutJouer, Is.False);
            Assert.That(banc.Entree.PeutChoisir(colorId), Is.EqualTo(libre));

            banc.Entree.ChoisirLaCouleur(colorId);

            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(libre ? colorId : (int?)null));
            Assert.That(banc.Entree.PeutJouer, Is.EqualTo(libre));
        }

        [Test]
        public void La_meme_couleur_choisie_deux_fois_ne_se_signale_qu_une_fois()
        {
            var banc = new Banc();
            banc.OuvrirPourCreer();
            var changements = banc.Changements;

            banc.Entree.ChoisirLaCouleur(3);
            banc.Entree.ChoisirLaCouleur(3);

            Assert.That(banc.Changements, Is.EqualTo(changements + 1));
        }

        [Test]
        public void Sur_la_page_des_couleurs_les_gestes_de_l_Accueil_sont_sans_effet([Values] bool parLeCode)
        {
            var banc = new Banc();
            banc.Ouvrir(parLeCode);

            VerifierSansEffet(banc, "duree", "frappe", "coller", "creer", "rejoindre", "suivant", "jouer", "reessayer");
        }

        // Critère de #251 : le retour ne crée ni ne rejoint rien.
        [Test]
        public void Des_couleurs_le_retour_mene_a_l_Accueil_n_envoie_rien_et_n_oublie_que_la_couleur([Values] bool parLeCode)
        {
            var banc = new Banc();
            banc.Entree.ChoisirLaDuree(DeuxHeures);
            banc.Ouvrir(parLeCode);
            banc.Entree.ChoisirLaCouleur(3);
            var (code, appels) = (banc.Entree.Code, banc.Partie.Appels.Count);
            Assert.That(banc.Entree.PeutRevenir, Is.True);

            banc.Entree.Revenir();

            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.Duree, Is.SameAs(DeuxHeures));
            Assert.That(banc.Entree.Code, Is.EqualTo(code));
            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Entree.PeutCreer, Is.True);

            banc.Ouvrir(parLeCode);
            Assert.That(banc.Entree.PeutJouer, Is.False);
        }

        // ─── « Lève la tête » ───────────────────────────────────────────────────────────────────

        [Test]
        public void Suivant_mene_a_Leve_la_tete_sans_rien_envoyer_ni_accepter([Values] bool parLeCode)
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Ouvrir(parLeCode);
            banc.Entree.ChoisirLaCouleur(3);
            var appels = banc.Partie.Appels.Count;

            banc.Entree.Suivant();

            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.LeveLaTete));
            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Entree.AvertissementAccepte, Is.False);
            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(3));
            Assert.That((banc.Entree.PeutContinuer, banc.Entree.PeutJouer, banc.Entree.PeutRevenir), Is.EqualTo((false, true, true)));
            Assert.That(Messages(banc), Is.Empty);
            VerifierSansEffet(banc, "duree", "frappe", "coller", "creer", "rejoindre", "couleur", "suivant", "reessayer", "premier-plan");
        }

        // Décision 1 de #251 : la date et l'entrée partent ensemble.
        [TestCase(false, "creer:86400:3")]
        [TestCase(true, "rejoindre:K7MP2Q:3")]
        public void Jouer_sur_Leve_la_tete_accepte_date_et_entre_a_la_fois(bool parLeCode, string envoi)
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.LeverLaTete(parLeCode);
            var appels = banc.Partie.Appels.Count;

            var jeu = banc.Entree.Jouer();

            Assert.That(banc.Partie.Appels.Skip(appels), Is.EqualTo(new[] { "avertissement", envoi }));
            Assert.That(jeu.IsCompleted, Is.False);
            Assert.That(banc.Entree.AvertissementAccepte, Is.True);
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.LeveLaTete));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Entree));
            VerifierSansEffet(banc, "jouer", "revenir");

            banc.Partie.Entrees[0].SetResult(new ReponseDeParticipation(Issues.De(IssueDEchange.Succes), EnCours));
            VerifierLaReprise(banc);
        }

        [TestCaseSource(nameof(Echecs))]
        public void Un_envoi_rate_de_la_date_ne_se_voit_pas(string nom, IssueAuthentifiee issue, bool reprise, bool horsLigne)
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Jouer(parLeCode: false);
            var (photo, changements) = (banc.Photo, banc.Changements);

            banc.Partie.Avertissements[0].SetResult(issue);

            if (reprise)
            {
                VerifierLaReprise(banc);
                return;
            }
            Assert.That(banc.Photo, Is.EqualTo(photo));
            Assert.That(banc.Changements, Is.EqualTo(changements));
        }

        static readonly Dictionary<string, Action<TaskCompletionSource<IssueAuthentifiee>>> FinsDeLaDate =
            new Dictionary<string, Action<TaskCompletionSource<IssueAuthentifiee>>>
            {
                { "succes", date => date.SetResult(Issues.De(IssueDEchange.Succes)) },
                { "echec", date => date.SetResult(Issues.De(IssueDEchange.ErreurServeur)) },
                { "exception", date => date.SetException(new InvalidOperationException("date")) },
                { "session", date => date.SetResult(Issues.De(new AucuneSession())) },
            };

        // Chaque fin de l'entrée, relecture comprise : une séquence reprise n'en lance pas.
        static readonly Dictionary<string, Action<Banc>> FinsDeLEntree = new Dictionary<string, Action<Banc>>
        {
            { "succes", banc => banc.Partie.Entrees.Last().SetResult(new ReponseDeParticipation(Issues.De(IssueDEchange.Succes), EnCours)) },
            { "panne", banc => FinirLEntree(banc, IssueDEchange.ErreurServeur, () => banc.LireLaPartie(null)) },
            { "couleur_prise", banc => FinirLEntree(banc, "couleur_prise", () => banc.LireLesCouleurs(1, 2, 3)) },
            { "partie_complete", banc => FinirLEntree(banc, "partie_complete", () => { }) },
        };

        static void FinirLEntree(Banc banc, IssueDEchange issue, Action relire) => FinirLEntree(banc, Issues.De(issue), relire);

        static void FinirLEntree(Banc banc, string refus, Action relire) => FinirLEntree(banc, Issues.Refus(409, refus), relire);

        static void FinirLEntree(Banc banc, IssueAuthentifiee issue, Action relire)
        {
            var finie = banc.Reprises > 0;
            var appels = banc.Partie.Appels.Count;
            banc.EchouerLEntree(issue);
            if (finie)
                Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels), "une réponse périmée ne relit rien");
            else
                relire();
        }

        static IEnumerable<object[]> FinsDeJouer() =>
            from date in FinsDeLaDate.Keys
            from entree in FinsDeLEntree.Keys
            from dateDAbord in new[] { false, true }
            select new object[] { date, entree, dateDAbord };

        // Quel que soit l'ordre, l'écran est celui de l'entrée seule, ou la séquence reprend, une fois.
        [TestCaseSource(nameof(FinsDeJouer))]
        public void La_date_et_l_entree_finissent_dans_chaque_ordre(string date, string entree, bool dateDAbord)
        {
            var temoin = new Banc(avertissementAccepte: false);
            temoin.Jouer(parLeCode: true);
            FinsDeLEntree[entree](temoin);

            var banc = new Banc(avertissementAccepte: false);
            var jeu = banc.Jouer(parLeCode: true);
            if (dateDAbord)
                FinsDeLaDate[date](banc.Partie.Avertissements[0]);
            FinsDeLEntree[entree](banc);
            if (!dateDAbord)
                FinsDeLaDate[date](banc.Partie.Avertissements[0]);

            Assert.That(jeu.IsCompleted, Is.True);
            Assert.That(jeu.Exception?.InnerException.Message, Is.EqualTo(date == "exception" ? "date" : null));
            if (date == "session" || entree == "succes")
                VerifierLaReprise(banc);
            else
                Assert.That(banc.Photo, Is.EqualTo(temoin.Photo));
        }

        // Perdue aussitôt, sans requête : l'entrée ne part pas.
        [Test]
        public void Une_session_perdue_des_la_date_reprend_la_sequence_sans_entrer()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.LeverLaTete(parLeCode: false);
            banc.Partie.AvertissementImmediat = Issues.De(new AucuneSession());

            Assert.That(banc.Entree.Jouer().IsCompleted, Is.True);

            Assert.That(banc.DernierAppel, Is.EqualTo("avertissement"));
            VerifierLaReprise(banc);
        }

        [Test]
        public void Chaque_nouvel_appui_sur_Leve_la_tete_renvoie_la_date()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Jouer(parLeCode: false);
            FinsDeLaDate["echec"](banc.Partie.Avertissements[0]);
            FinsDeLEntree["panne"](banc);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "jouer : " + Injoignable }));

            banc.Entree.Jouer();

            Assert.That(Messages(banc), Is.Empty);
            Assert.That(banc.Partie.Avertissements.Count, Is.EqualTo(2));
            Assert.That(banc.Partie.Entrees.Count, Is.EqualTo(2));
        }

        // Décision 2 de #251 : accepté, il le reste ici, que la date soit arrivée ou non.
        [Test]
        public void Apres_un_echec_la_page_des_couleurs_dit_Jouer([Values] bool parLeCode)
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Jouer(parLeCode);
            FinsDeLaDate["echec"](banc.Partie.Avertissements[0]);

            banc.EchouerPuisRevenirAuxCouleurs(parLeCode);

            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That((banc.Entree.AvertissementAccepte, banc.Entree.PeutContinuer, banc.Entree.PeutJouer), Is.EqualTo((true, false, true)));
            Assert.That(Messages(banc), Is.Empty);
        }

        // Chaque appui sur « Lève la tête » a envoyé la date, qui a fini ainsi, dans l'ordre ; vide, elle est encore en
        // route. Un seul envoi abouti suffit, quoi que fassent les autres.
        [TestCase("echec", true)]
        [TestCase("exception", true)]
        [TestCase("", true)]
        [TestCase("echec,echec", true)]
        [TestCase("succes", false)]
        [TestCase("echec,succes", false)]
        [TestCase("succes,echec", false)]
        [TestCase("succes,", false)]
        [TestCase(",succes", false)]
        public void Jouer_sur_les_couleurs_renvoie_la_date_tant_qu_aucun_envoi_n_a_abouti(string fins, bool renvoyee)
        {
            foreach (var parLeCode in new[] { false, true })
            {
                var banc = new Banc(avertissementAccepte: false);
                banc.LeverLaTete(parLeCode);
                foreach (var fin in fins.Split(','))
                {
                    banc.Entree.Jouer();
                    if (fin != "")
                        FinsDeLaDate[fin](banc.Partie.Avertissements.Last());
                    FinsDeLEntree["panne"](banc);
                }
                banc.RevenirAuxCouleurs(parLeCode);
                var appels = banc.Partie.Appels.Count;

                banc.Entree.Jouer();

                var envoi = parLeCode ? "rejoindre:K7MP2Q:3" : "creer:86400:3";
                Assert.That(banc.Partie.Appels.Skip(appels), Is.EqualTo(renvoyee ? new[] { "avertissement", envoi } : new[] { envoi }));
            }
        }

        // Le renvoi suit la même règle que l'envoi, et reste aussi muet.
        [TestCase("succes", false)]
        [TestCase("echec", true)]
        public void Un_renvoi_depuis_les_couleurs_est_muet_et_le_dernier_s_il_aboutit(string fin, bool renvoyee)
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Jouer(parLeCode: false);
            FinsDeLaDate["echec"](banc.Partie.Avertissements[0]);
            banc.EchouerPuisRevenirAuxCouleurs(parLeCode: false);
            banc.Entree.Jouer();
            var (photo, changements) = (banc.Photo, banc.Changements);

            FinsDeLaDate[fin](banc.Partie.Avertissements[1]);
            Assert.That(banc.Photo, Is.EqualTo(photo));
            Assert.That(banc.Changements, Is.EqualTo(changements));

            FinsDeLEntree["panne"](banc);
            banc.Entree.Jouer();
            Assert.That(banc.Partie.Avertissements.Count, Is.EqualTo(renvoyee ? 3 : 2));
        }

        // La réponse s'est perdue, mais la date est arrivée : la partie relue le dit.
        [Test]
        public void Une_date_que_le_serveur_dit_avoir_ne_se_renvoie_pas_depuis_les_couleurs()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.Jouer(parLeCode: false);
            FinsDeLaDate["echec"](banc.Partie.Avertissements[0]);
            banc.EchouerLEntree(Issues.De(IssueDEchange.ErreurServeur));
            banc.LireLaPartie(null, avertissementLu: true);
            banc.Entree.Revenir();

            banc.Entree.Jouer();

            Assert.That(banc.Partie.Entrees.Count, Is.EqualTo(2));
            Assert.That(banc.Partie.Avertissements.Count, Is.EqualTo(1));
        }

        // L'avoir seulement vu ne suffit pas (spec UX §6). La couleur reste choisie tant qu'elle est libre.
        [Test]
        public void Le_retour_de_Leve_la_tete_n_accepte_rien_et_relit_les_couleurs_d_une_partie_a_rejoindre()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.LeverLaTete(parLeCode: true);
            var appels = banc.Partie.Appels.Count;

            banc.Entree.Revenir();
            Assert.That(banc.Partie.Appels.Skip(appels), Is.EqualTo(new[] { "code:K7MP2Q" }));
            Assert.That((banc.Entree.Page, banc.Entree.Grille), Is.EqualTo((PageDEntree.Couleur, EtatDeLaGrille.Lecture)));

            banc.LireLesCouleurs(1, 4);
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 4 }));
            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(3));
            Assert.That((banc.Entree.AvertissementAccepte, banc.Entree.PeutContinuer), Is.EqualTo((false, true)));
        }

        [Test]
        public void Le_retour_de_Leve_la_tete_ne_lit_rien_d_une_partie_a_creer()
        {
            var banc = new Banc(avertissementAccepte: false);
            banc.LeverLaTete(parLeCode: false);
            var appels = banc.Partie.Appels.Count;

            Assert.That(banc.Entree.Revenir().IsCompleted, Is.True);

            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That((banc.Entree.Page, banc.Entree.Grille), Is.EqualTo((PageDEntree.Couleur, EtatDeLaGrille.Prete)));
            Assert.That((banc.Entree.CouleurChoisie, banc.Entree.PeutContinuer), Is.EqualTo(((int?)3, true)));
        }

        // ─── L'entrée ───────────────────────────────────────────────────────────────────────────

        [TestCase(false, "creer:7200:3")]
        [TestCase(true, "rejoindre:K7MP2Q:3")]
        public void Jouer_sur_les_couleurs_cree_ou_rejoint_une_seule_fois_puis_reprend_la_sequence(bool parLeCode, string envoi)
        {
            var banc = new Banc();
            banc.Entree.ChoisirLaDuree(DeuxHeures);

            banc.Jouer(parLeCode);
            Assert.That(banc.DernierAppel, Is.EqualTo(envoi));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Entree));
            Assert.That(banc.Entree.PeutRevenir, Is.False);
            Assert.That(banc.Reprises, Is.EqualTo(0));

            banc.Partie.Entrees[0].SetResult(new ReponseDeParticipation(Issues.De(IssueDEchange.Succes), EnCours));
            VerifierLaReprise(banc);
            Assert.That(banc.Partie.Avertissements, Is.Empty);
        }

        // Décision 4 de #251 : depuis l'une ou l'autre page.
        [Test]
        public void Une_couleur_prise_entre_temps_se_raye_ne_se_remplace_pas_et_la_grille_se_relit([Values] bool surLeveLaTete)
        {
            var banc = new Banc(avertissementAccepte: !surLeveLaTete);
            banc.Jouer(parLeCode: true);

            banc.EchouerLEntree(Issues.Refus(409, "couleur_prise"));

            Assert.That(banc.DernierAppel, Is.EqualTo("code:K7MP2Q"));
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.PeutJouer, Is.False);
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Lecture));
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));

            banc.LireLesCouleurs(1, 2, 3, 4);
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
            Assert.That(banc.Entree.PeutJouer, Is.False);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));

            banc.Entree.ChoisirLaCouleur(5);
            Assert.That(banc.Entree.PeutJouer, Is.True);
            Assert.That(Messages(banc), Is.Empty);
        }

        [Test]
        public void Une_relecture_ratee_apres_une_couleur_prise_met_la_grille_en_erreur([Values] bool surLeveLaTete)
        {
            var banc = new Banc(avertissementAccepte: !surLeveLaTete);
            banc.Jouer(parLeCode: true);
            banc.EchouerLEntree(Issues.Refus(409, "couleur_prise"));

            banc.EchouerLeCode(Issues.De(IssueDEchange.ErreurServeur));

            Assert.That((banc.Entree.Page, banc.Entree.Grille, banc.Entree.PeutReessayer), Is.EqualTo((PageDEntree.Couleur, EtatDeLaGrille.Erreur, true)));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + ErreurDeLaGrille }));
        }

        // Les quatre phrases de la spec UX §5.2, d'où que vienne le refus.
        static readonly (string Code, string Phrase)[] RefusDuCode =
        {
            ("code_inconnu", "Ce code n'existe pas."),
            ("partie_terminee", "Cette partie est terminée."),
            ("partie_complete", "Cette partie a déjà 10 joueurs."),
            ("deja_dans_une_partie", "Tu es déjà dans une partie."),
        };

        // Chaque moment où le code se refuse : ce qui l'attend, puis la réponse qui le porte. Sur « Lève la
        // tête », le banc n'a pas accepté l'avertissement.
        static readonly Dictionary<string, (bool SurLeveLaTete, Action<Banc, IssueAuthentifiee> Refuser)> Moments =
            new Dictionary<string, (bool, Action<Banc, IssueAuthentifiee>)>
            {
                { "rejoindre", (false, (banc, refus) =>
                    {
                        banc.Entree.Saisir(LeCode);
                        banc.Entree.Rejoindre();
                        banc.EchouerLeCode(refus);
                    }) },
                { "premier-plan", (false, (banc, refus) =>
                    {
                        banc.OuvrirPourRejoindre();
                        banc.Entree.ChoisirLaCouleur(3);
                        banc.Entree.RevenirAuPremierPlan();
                        banc.EchouerLeCode(refus);
                    }) },
                { "retour", (true, (banc, refus) =>
                    {
                        banc.LeverLaTete(parLeCode: true);
                        banc.Entree.Revenir();
                        banc.EchouerLeCode(refus);
                    }) },
                { "couleur-prise", (false, RefuserApresUneCouleurPrise) },
                { "couleur-prise, sur Lève la tête", (true, RefuserApresUneCouleurPrise) },
                { "jouer", (false, RefuserLEntree) },
                { "jouer, sur Lève la tête", (true, RefuserLEntree) },
            };

        static void RefuserLEntree(Banc banc, IssueAuthentifiee refus)
        {
            banc.Jouer(parLeCode: true);
            banc.EchouerLEntree(refus);
        }

        static void RefuserApresUneCouleurPrise(Banc banc, IssueAuthentifiee refus)
        {
            RefuserLEntree(banc, Issues.Refus(409, "couleur_prise"));
            banc.EchouerLeCode(refus);
        }

        static IEnumerable<object[]> Refus() =>
            from refus in RefusDuCode
            from moment in Moments.Keys
                // À l'entrée, « déjà dans une partie » se vérifie d'abord.
            where !moment.StartsWith("jouer", StringComparison.Ordinal) || refus.Code != "deja_dans_une_partie"
            select new object[] { moment, refus.Code, refus.Phrase };

        [TestCaseSource(nameof(Refus))]
        public void Un_refus_du_code_ramene_a_l_Accueil_et_se_dit_sous_le_champ_le_code_garde(string moment, string code, string phrase)
        {
            var banc = new Banc(avertissementAccepte: !Moments[moment].SurLeveLaTete);

            Moments[moment].Refuser(banc, Issues.Refus(409, code));

            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "rejoindre : " + phrase }));
            Assert.That(banc.Entree.CodeRefuse, Is.True);
            Assert.That(banc.Entree.Code, Is.EqualTo(LeCode));
            Assert.That(banc.Entree.PeutRejoindre, Is.True);
            Assert.That(banc.Reprises, Is.EqualTo(0));
            Assert.That(banc.Partie.Appels, Has.No.Member("partie"));
        }

        // ─── Les issues sans réponse exploitable, de chaque appel ───────────────────────────────

        // Chaque appel qui peut échouer, hors la date de l'avertissement.
        public enum Appel
        {
            Creation,
            Verification,
            RelectureApresLeCode,
            Grille,
            GrilleAuRetour,
            RelectureApresLaGrille,
            Creer,
            Rejoindre,
            RelectureApresCreer,
            RelectureApresRejoindre,
            CreerSurLeveLaTete,
            RejoindreSurLeveLaTete,
            RelectureApresCreerSurLeveLaTete,
            RelectureApresRejoindreSurLeveLaTete,
        }

        // L'écran arrêté sur l'attente de cet appel, sa tâche, et de quoi y répondre. La date de
        // l'avertissement est arrivée : la tâche ne tient qu'à l'appel.
        static (Banc Banc, Task Tache, Action<IssueAuthentifiee> Repondre, Action<Exception> Lever) EnAttente(Appel appel)
        {
            var banc = new Banc(avertissementAccepte: appel != Appel.GrilleAuRetour && !SurLeveLaTete(appel));
            var deja = Issues.Refus(409, "deja_dans_une_partie");
            Task tache;
            switch (appel)
            {
                case Appel.Creation:
                    tache = banc.Entree.Creer();
                    break;
                case Appel.Verification:
                    banc.Entree.Saisir(LeCode);
                    tache = banc.Entree.Rejoindre();
                    return (banc, tache, banc.EchouerLeCode, banc.Partie.Codes.Last().SetException);
                case Appel.RelectureApresLeCode:
                    banc.PerdreUneEntree();
                    tache = banc.Entree.Rejoindre();
                    banc.EchouerLeCode(deja);
                    break;
                case Appel.Grille:
                    banc.OuvrirPourRejoindre();
                    tache = banc.Entree.RevenirAuPremierPlan();
                    return (banc, tache, banc.EchouerLeCode, banc.Partie.Codes.Last().SetException);
                case Appel.GrilleAuRetour:
                    banc.LeverLaTete(parLeCode: true);
                    tache = banc.Entree.Revenir();
                    return (banc, tache, banc.EchouerLeCode, banc.Partie.Codes.Last().SetException);
                case Appel.RelectureApresLaGrille:
                    banc.PerdreUneEntree();
                    banc.OuvrirPourRejoindre();
                    tache = banc.Entree.RevenirAuPremierPlan();
                    banc.EchouerLeCode(deja);
                    break;
                default:
                    tache = banc.Jouer(ParLeCode(appel));
                    if (SurLeveLaTete(appel))
                        FinsDeLaDate["succes"](banc.Partie.Avertissements[0]);
                    if (EstUnEnvoi(appel))
                        return (banc, tache, banc.EchouerLEntree, banc.Partie.Entrees.Last().SetException);
                    banc.EchouerLEntree(Issues.De(IssueDEchange.ErreurServeur));
                    break;
            }
            return (banc, tache, banc.EchouerLaPartie, banc.Partie.Parties.Last().SetException);
        }

        static bool EstUneEntree(Appel appel) => appel >= Appel.Creer;

        static bool SurLeveLaTete(Appel appel) => appel >= Appel.CreerSurLeveLaTete;

        static bool EstUneGrille(Appel appel) => appel == Appel.Grille || appel == Appel.GrilleAuRetour || appel == Appel.RelectureApresLaGrille;

        static bool EstUnEnvoi(Appel appel) =>
            appel == Appel.Creer || appel == Appel.Rejoindre || appel == Appel.CreerSurLeveLaTete || appel == Appel.RejoindreSurLeveLaTete;

        static bool ParLeCode(Appel appel) => appel == Appel.Rejoindre || appel == Appel.RelectureApresRejoindre
            || appel == Appel.RejoindreSurLeveLaTete || appel == Appel.RelectureApresRejoindreSurLeveLaTete;

        // Ce que l'écran dit de l'échec d'un appel, à sa place (spec UX §5.1 à §5.3).
        static string MessageAttendu(Appel appel, bool horsLigne) => appel switch
        {
            Appel.Creation => "creer : " + (horsLigne ? "Pas de réseau. La partie n'est pas créée." : Injoignable),
            Appel.Verification or Appel.RelectureApresLeCode => "rejoindre : " + (horsLigne ? "Pas de réseau. Le code n'est pas vérifié." : Injoignable),
            _ => EstUneGrille(appel) ? "grille : " + ErreurDeLaGrille : "jouer : " + Injoignable,
        };

        // Le message, la page qui reste, tout ce que le joueur avait choisi, et le même geste de nouveau offert.
        static void VerifierLEchec(Banc banc, Appel appel, bool horsLigne)
        {
            Assert.That(Messages(banc), Is.EqualTo(new[] { MessageAttendu(appel, horsLigne) }));
            Assert.That(banc.Entree.CodeRefuse, Is.False);
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Reprises, Is.EqualTo(0));
            Assert.That(banc.Entree.Page, Is.EqualTo(SurLeveLaTete(appel) ? PageDEntree.LeveLaTete
                : EstUneGrille(appel) || EstUneEntree(appel) ? PageDEntree.Couleur
                : PageDEntree.Accueil));
            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(EstUneEntree(appel) || appel == Appel.GrilleAuRetour ? 3 : (int?)null));
            Assert.That(banc.Entree.PeutJouer, Is.EqualTo(EstUneEntree(appel)));
            Assert.That(banc.Entree.PeutReessayer, Is.EqualTo(EstUneGrille(appel)));
            if (appel == Appel.Creation)
                Assert.That(banc.Entree.PeutCreer, Is.True);
            else if (appel == Appel.Verification || appel == Appel.RelectureApresLeCode)
                Assert.That(banc.Entree.PeutRejoindre, Is.True);
        }

        // Toutes les issues sans réponse exploitable : chaque IssueDEchange — un succès illisible en est une —,
        // et chaque réponse du relais sans jeton.
        static IEnumerable<object[]> Echecs() =>
            Enum.GetValues(typeof(IssueDEchange)).Cast<IssueDEchange>()
                .Select(issue => new object[] { issue.ToString(), Issues.De(issue), Issues.AReprendre.Contains(issue), issue == IssueDEchange.PasDeReseau })
                .Concat(Issues.SansJeton.Select((cas, rang) => new object[]
                    { rang + "-" + cas.Reponse.GetType().Name, Issues.De(cas.Reponse), cas.Reprise, cas.Reponse is JetonIndisponible { Issue: IssueDEchange.PasDeReseau } }));

        static IEnumerable<object[]> EchecsDeChaqueAppel() =>
            from Appel appel in Enum.GetValues(typeof(Appel))
            from echec in Echecs()
            select new object[] { appel }.Concat(echec).ToArray();

        [TestCaseSource(nameof(EchecsDeChaqueAppel))]
        public void Une_issue_sans_reponse_exploitable_se_dit_a_sa_place_ou_reprend_la_sequence(Appel appel, string nom, IssueAuthentifiee issue, bool reprise, bool horsLigne)
        {
            var (banc, tache, repondre, _) = EnAttente(appel);
            Assert.That(tache.IsCompleted, Is.False);

            repondre(issue);

            if (reprise)
            {
                Assert.That(tache.IsCompleted, Is.True);
                VerifierLaReprise(banc);
                return;
            }
            if (EstUnEnvoi(appel))
            {
                // Une entrée dont l'issue ne dit pas qu'elle est refusée : rien ne s'affiche avant la relecture.
                Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
                Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Entree));
                Assert.That(Messages(banc), Is.Empty);
                banc.LireLaPartie(null);
            }
            Assert.That(tache.IsCompleted, Is.True);
            VerifierLEchec(banc, appel, horsLigne);
        }

        [Test]
        public void Une_exception_est_un_serveur_injoignable_et_remonte_par_la_tache([Values] Appel appel)
        {
            var (banc, tache, _, lever) = EnAttente(appel);

            lever(Panne);
            if (EstUnEnvoi(appel))
            {
                Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
                Assert.That(Messages(banc), Is.Empty);
                banc.LireLaPartie(null);
            }

            Assert.That(tache.Exception?.InnerException, Is.SameAs(Panne));
            VerifierLEchec(banc, appel, horsLigne: false);
        }

        // ─── Une seule action à la fois ─────────────────────────────────────────────────────────

        [Test]
        public void Pendant_une_action_les_autres_gestes_sont_sans_effet([Values] Appel appel)
        {
            var (banc, _, _, _) = EnAttente(appel);
            var enLecture = banc.Entree.ActionEnCours == ActionDeLAccueil.LectureDesCouleurs;
            Assert.That(banc.Entree.PeutRevenir, Is.EqualTo(enLecture));
            Assert.That(banc.Entree.PeutCreer || banc.Entree.PeutRejoindre || banc.Entree.PeutContinuer || banc.Entree.PeutJouer || banc.Entree.PeutReessayer || banc.Entree.PeutChoisir(4), Is.False);

            // Une lecture des couleurs n'empêche pas de revenir à l'Accueil.
            VerifierSansEffet(banc, Gestes.Keys.Where(geste => !enLecture || geste != "revenir").ToArray());
        }

        // Le geste suivant efface le message du précédent, où qu'il soit.
        [TestCase(Appel.Creation, "frappe")]
        [TestCase(Appel.Creation, "coller")]
        [TestCase(Appel.Creation, "duree")]
        [TestCase(Appel.Creation, "creer")]
        [TestCase(Appel.Verification, "frappe")]
        [TestCase(Appel.Verification, "duree")]
        [TestCase(Appel.Verification, "creer")]
        [TestCase(Appel.Verification, "rejoindre")]
        [TestCase(Appel.Grille, "reessayer")]
        [TestCase(Appel.Grille, "revenir")]
        [TestCase(Appel.RelectureApresRejoindre, "couleur")]
        [TestCase(Appel.RelectureApresRejoindre, "jouer")]
        [TestCase(Appel.RelectureApresRejoindre, "revenir")]
        [TestCase(Appel.RelectureApresRejoindreSurLeveLaTete, "jouer")]
        [TestCase(Appel.RelectureApresRejoindreSurLeveLaTete, "revenir")]
        [TestCase(Appel.RelectureApresCreerSurLeveLaTete, "revenir")]
        public void Le_geste_suivant_efface_le_message(Appel appel, string geste)
        {
            var (banc, _, repondre, _) = EnAttente(appel);
            repondre(Issues.De(IssueDEchange.ErreurServeur));
            Assert.That(Messages(banc).Length, Is.EqualTo(1));

            Gestes[geste](banc.Entree);

            Assert.That(Messages(banc), Is.Empty);
        }

        // ─── Après une entrée sans réponse ──────────────────────────────────────────────────────

        // Critère de #190 : une réponse perdue, alors que le serveur a inscrit le joueur, mène en partie sans
        // message. Un « déjà dans une partie » reçu à l'entrée se relit de même.
        [Test]
        public void Une_entree_dont_la_partie_se_relit_mene_en_partie_sans_message(
            [Values] bool parLeCode, [Values] bool surLeveLaTete, [Values(null, "deja_dans_une_partie")] string refus)
        {
            var banc = new Banc(avertissementAccepte: !surLeveLaTete);
            banc.Jouer(parLeCode);

            banc.EchouerLEntree(refus == null ? Issues.De(IssueDEchange.DelaiDepasse) : Issues.Refus(409, refus));
            Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
            Assert.That(Messages(banc), Is.Empty);
            banc.LireLaPartie(EnCours);

            VerifierLaReprise(banc);
        }

        [Test]
        public void Une_entree_en_exception_dont_la_partie_se_relit_mene_en_partie()
        {
            var (banc, tache, _, lever) = EnAttente(Appel.Rejoindre);

            lever(Panne);
            banc.LireLaPartie(EnCours);

            Assert.That(tache.Exception?.InnerException, Is.SameAs(Panne));
            VerifierLaReprise(banc);
        }

        [Test]
        public void Deja_dans_une_partie_sans_partie_relue_est_un_serveur_injoignable()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Rejoindre);

            repondre(Issues.Refus(409, "deja_dans_une_partie"));
            banc.LireLaPartie(null);

            VerifierLEchec(banc, Appel.Rejoindre, horsLigne: false);
        }

        // La création n'a qu'un refus, « déjà dans une partie » (api/README.md, « Partie »).
        [TestCase("couleur_prise")]
        [TestCase("partie_complete")]
        [TestCase("partie_terminee")]
        [TestCase("code_inconnu")]
        public void Un_refus_du_code_a_la_creation_est_une_reponse_illisible(string code)
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Creer);

            repondre(Issues.Refus(409, code));
            Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
            banc.LireLaPartie(null);

            VerifierLEchec(banc, Appel.Creer, horsLigne: false);
        }

        // Un envoi sans réponse, puis « déjà dans une partie » : c'est peut-être la sienne.
        [TestCase(Appel.RelectureApresLeCode)]
        [TestCase(Appel.RelectureApresLaGrille)]
        public void Apres_une_entree_sans_reponse_deja_dans_une_partie_mene_a_la_partie_relue(Appel appel)
        {
            var (banc, _, _, _) = EnAttente(appel);
            Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
            Assert.That(Messages(banc), Is.Empty);

            banc.LireLaPartie(EnCours);

            VerifierLaReprise(banc);
        }

        [TestCase(Appel.RelectureApresLeCode)]
        [TestCase(Appel.RelectureApresLaGrille)]
        public void Apres_une_entree_sans_reponse_une_partie_introuvable_est_un_serveur_injoignable(Appel appel)
        {
            var (banc, _, _, _) = EnAttente(appel);

            banc.LireLaPartie(null);

            VerifierLEchec(banc, appel, horsLigne: false);
        }

        // Une exception vaut une réponse perdue ; un refus, lui, est une réponse, que ce soit celui de la
        // couleur ou « déjà dans une partie ».
        [TestCase("exception", true)]
        [TestCase("couleur_prise", false)]
        [TestCase("deja_dans_une_partie", false)]
        public void Seule_une_entree_sans_reponse_fait_relire_la_partie_au_code(string issue, bool relue)
        {
            var (banc, _, repondre, lever) = EnAttente(Appel.Rejoindre);
            if (issue == "exception")
                lever(Panne);
            else
                repondre(Issues.Refus(409, issue));
            if (issue == "couleur_prise")
                banc.LireLesCouleurs(3);
            else
                banc.LireLaPartie(null);
            banc.Entree.Revenir();
            var appels = banc.Partie.Appels.Count;

            banc.Entree.Rejoindre();
            banc.EchouerLeCode(Issues.Refus(409, "deja_dans_une_partie"));

            Assert.That(banc.Partie.Appels.Skip(appels), Is.EqualTo(relue ? new[] { "code:K7MP2Q", "partie" } : new[] { "code:K7MP2Q" }));
            Assert.That(Messages(banc), Is.EqualTo(relue ? new string[0] : new[] { "rejoindre : Tu es déjà dans une partie." }));
        }

        // Un refus reçu entre-temps ne dit rien du premier envoi, qui peut encore aboutir.
        [TestCase("partie_complete")]
        [TestCase("deja_dans_une_partie")]
        public void Une_entree_sans_reponse_le_reste_apres_un_refus(string refus)
        {
            var banc = new Banc();
            banc.PerdreUneEntree();
            banc.Jouer(parLeCode: true);
            banc.EchouerLEntree(Issues.Refus(409, refus));
            if (refus == "deja_dans_une_partie")
                banc.LireLaPartie(null);
            banc.Entree.Revenir();

            banc.Entree.Rejoindre();
            banc.EchouerLeCode(Issues.Refus(409, "deja_dans_une_partie"));

            Assert.That(banc.DernierAppel, Is.EqualTo("partie"));
        }

        // ─── La grille : le premier plan et « Réessayer » ───────────────────────────────────────

        [Test]
        public void Au_premier_plan_la_grille_d_une_partie_a_rejoindre_se_relit_et_garde_la_couleur_libre()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entree.ChoisirLaCouleur(3);

            banc.Entree.RevenirAuPremierPlan();
            Assert.That(banc.DernierAppel, Is.EqualTo("code:K7MP2Q"));
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Lecture));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2 }));

            banc.LireLesCouleurs(1, 4);
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 4 }));
            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(3));
            Assert.That(banc.Entree.PeutJouer, Is.True);
            Assert.That(Messages(banc), Is.Empty);
        }

        // Au premier plan, ou au retour de « Lève la tête ».
        [TestCase(Appel.Grille)]
        [TestCase(Appel.GrilleAuRetour)]
        public void Une_couleur_choisie_devenue_prise_a_la_relecture_ne_l_est_plus(Appel appel)
        {
            var (banc, _, _, _) = EnAttente(appel);
            if (appel == Appel.Grille)
            {
                banc.LireLesCouleurs(1, 2);
                banc.Entree.ChoisirLaCouleur(3);
                banc.Entree.RevenirAuPremierPlan();
            }

            banc.LireLesCouleurs(1, 2, 3);

            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.PeutJouer || banc.Entree.PeutContinuer, Is.False);
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Couleur));
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));
        }

        // Toutes les couleurs d'une partie à créer sont libres : rien ne se lit.
        [Test]
        public void Au_premier_plan_une_partie_a_creer_ne_lit_rien()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entree.Revenir();
            banc.OuvrirPourCreer();
            Assert.That(banc.Entree.CouleursPrises, Is.Empty);

            VerifierSansEffet(banc, "premier-plan");
        }

        // Ce n'est pas un geste du joueur : le message qu'il n'a pas encore lu reste.
        [Test]
        public void Au_premier_plan_le_message_de_jouer_reste()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.RelectureApresRejoindre);
            repondre(Issues.De(IssueDEchange.ErreurServeur));

            banc.Entree.RevenirAuPremierPlan();
            banc.LireLesCouleurs(1, 2);

            Assert.That(Messages(banc), Is.EqualTo(new[] { "jouer : " + Injoignable }));
        }

        [TestCase("reessayer")]
        [TestCase("premier-plan")]
        public void Une_grille_en_erreur_ne_se_choisit_pas_et_se_relit(string geste)
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Grille);
            repondre(Issues.De(IssueDEchange.PasDeReseau));
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Erreur));
            Assert.That(banc.Entree.PeutReessayer, Is.True);
            Assert.That(banc.Entree.PeutChoisir(3), Is.False);
            VerifierSansEffet(banc, "couleur");

            Gestes[geste](banc.Entree);
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Lecture));
            Assert.That(banc.Entree.PeutReessayer, Is.False);
            Assert.That(banc.DernierAppel, Is.EqualTo("code:K7MP2Q"));
            banc.LireLesCouleurs(1, 2);

            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
            Assert.That(banc.Entree.PeutReessayer, Is.False);
            Assert.That(Messages(banc), Is.Empty);
        }

        // Le serveur arbitre : une grille en erreur ne retire pas la couleur déjà choisie.
        [Test]
        public void Une_grille_en_erreur_garde_la_couleur_choisie_et_l_entree()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entree.ChoisirLaCouleur(3);
            banc.Entree.RevenirAuPremierPlan();

            banc.EchouerLeCode(Issues.De(IssueDEchange.ErreurServeur));

            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(3));
            Assert.That(banc.Entree.PeutJouer, Is.True);
        }

        [Test]
        public void Une_grille_en_erreur_ne_l_est_plus_a_la_partie_suivante()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Grille);
            repondre(Issues.De(IssueDEchange.ErreurServeur));
            banc.Entree.Revenir();

            banc.OuvrirPourCreer();

            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
        }

        // ─── Une lecture des couleurs que le retour périme ──────────────────────────────────────

        static readonly Dictionary<string, Action<TaskCompletionSource<ReponseDInvitation>>> ReponsesPerimees =
            new Dictionary<string, Action<TaskCompletionSource<ReponseDInvitation>>>
            {
                { "couleurs", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.Succes), new[] { 5 })) },
                { "refus", lecture => lecture.SetResult(new ReponseDInvitation(Issues.Refus(409, "partie_terminee"))) },
                { "echec", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.ErreurServeur))) },
                { "session", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(new AucuneSession()))) },
                { "exception", lecture => lecture.SetException(Panne) },
            };

        // Au premier plan, au retour de « Lève la tête », ou après une couleur prise.
        [Test]
        public void Une_lecture_perimee_par_le_retour_a_l_Accueil_ne_change_rien(
            [Values(Appel.Grille, Appel.GrilleAuRetour, Appel.Rejoindre)] Appel appel,
            [Values("couleurs", "refus", "echec", "session", "exception")] string reponse, [Values(false, true)] bool pendantUneAction)
        {
            var (banc, tache, repondre, _) = EnAttente(appel);
            if (appel == Appel.Rejoindre)
                repondre(Issues.Refus(409, "couleur_prise"));
            var lecture = banc.Partie.Codes.Last();
            banc.Entree.Revenir();
            Assert.That(banc.Entree.Page, Is.EqualTo(PageDEntree.Accueil));
            if (pendantUneAction)
                banc.Entree.Rejoindre();
            var (photo, changements) = (banc.Photo, banc.Changements);

            ReponsesPerimees[reponse](lecture);

            Assert.That(tache.IsCompleted, Is.True);
            Assert.That(tache.IsFaulted, Is.EqualTo(reponse == "exception"));
            Assert.That(banc.Photo, Is.EqualTo(photo));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Reprises, Is.EqualTo(0));
        }

        // La date peut rendre une session perdue pendant l'entrée : la séquence reprend, et l'exception de
        // l'entrée n'y change plus rien, sans se perdre.
        [Test]
        public void Une_entree_en_exception_que_la_fin_devance_est_perimee()
        {
            var banc = new Banc(avertissementAccepte: false);
            var jeu = banc.Jouer(parLeCode: false);
            FinsDeLaDate["session"](banc.Partie.Avertissements[0]);
            var (appels, changements) = (banc.Partie.Appels.Count, banc.Changements);

            banc.Partie.Entrees[0].SetException(Panne);

            Assert.That(jeu.Exception?.InnerException, Is.SameAs(Panne));
            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            VerifierLaReprise(banc);
        }
    }
}
