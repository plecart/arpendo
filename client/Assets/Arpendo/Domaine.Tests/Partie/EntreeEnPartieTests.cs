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
    /// La logique de l'Accueil et de sa feuille (spec UX §5 à §6 ; issue #190), sur une fausse partie qui
    /// retient ses réponses : ce qu'un geste envoie, ce que l'écran dit, et la relecture de la partie active
    /// après une entrée sans réponse. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient
    /// au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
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

        // L'Accueil et sa feuille ; chaque signal est compté.
        sealed class Banc
        {
            public Banc(bool avertissementLu = true)
            {
                Entree = new EntreeEnPartie(Partie, Textes.Fr, avertissementLu);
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
            public string Photo => string.Join(" | ", Entree.Duree.Secondes, Entree.Code, Entree.ActionEnCours, Entree.Feuille,
                string.Join(",", Entree.CouleursPrises), Entree.CouleurChoisie, Entree.Grille,
                Entree.MessageDuCode, Entree.IconeDuCode, Entree.MessageDeRejoindre, Entree.MessageDeCreer, Entree.MessageDeLaGrille, Entree.MessageDEntrer,
                Entree.PeutCreer, Entree.PeutRejoindre, Entree.PeutEntrer, Entree.PeutReessayer, Entree.PeutFermer);

            // ─── Les réponses, au dernier appel de leur route ───────────────────────────────────

            public void LireLaPartie(PartieActive partie, bool avertissementLu = false) =>
                Partie.Parties.Last().SetResult(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), partie, avertissementLu));

            public void EchouerLaPartie(IssueAuthentifiee issue) => Partie.Parties.Last().SetResult(new ReponseDeMaPartie(issue));

            public void LireLesCouleurs(params int[] prises) =>
                Partie.Codes.Last().SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.Succes), prises));

            public void EchouerLeCode(IssueAuthentifiee issue) => Partie.Codes.Last().SetResult(new ReponseDInvitation(issue));

            public void EchouerLEntree(IssueAuthentifiee issue) => Partie.Entrees.Last().SetResult(new ReponseDeParticipation(issue));

            // ─── Les étapes du parcours ─────────────────────────────────────────────────────────

            /// <summary>La feuille au choix de la couleur, d'une partie à créer.</summary>
            public void OuvrirPourCreer()
            {
                Entree.Creer();
                LireLaPartie(null, avertissementLu: true);
            }

            /// <summary>La feuille au choix de la couleur, d'une partie à rejoindre où 1 et 2 sont prises.</summary>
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

            /// <summary>« Entrer dans la partie », la couleur 3 choisie.</summary>
            public Task Entrer()
            {
                Entree.ChoisirLaCouleur(3);
                return Entree.Entrer();
            }

            /// <summary>Un envoi resté sans réponse, la partie active relue sans en trouver, la feuille fermée.</summary>
            public void PerdreUneEntree(bool parLeCode = true)
            {
                Ouvrir(parLeCode);
                Entrer();
                EchouerLEntree(Issues.De(IssueDEchange.DelaiDepasse));
                LireLaPartie(null);
                Entree.Fermer();
                Entree.Saisir(LeCode);
            }
        }

        static void VerifierLaReprise(Banc banc)
        {
            Assert.That(banc.Reprises, Is.EqualTo(1));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));
            Assert.That(Messages(banc), Is.Empty);

            // Plus rien n'a d'effet.
            var (photo, appels, changements) = (banc.Photo, banc.Partie.Appels.Count, banc.Changements);
            foreach (var geste in Gestes)
                geste.Value(banc.Entree);
            Assert.That(banc.Photo, Is.EqualTo(photo));
            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            Assert.That(banc.Reprises, Is.EqualTo(1));
        }

        // Les messages affichés, hors l'aide du champ vide, chacun avec sa place.
        static string[] Messages(Banc banc) => new[]
        {
            ("code", banc.Entree.MessageDuCode),
            ("rejoindre", banc.Entree.MessageDeRejoindre),
            ("creer", banc.Entree.MessageDeCreer),
            ("grille", banc.Entree.MessageDeLaGrille),
            ("entrer", banc.Entree.MessageDEntrer),
        }.Where(message => message.Item2 != "" && message.Item2 != "Saisis le code à 6 caractères.").Select(message => message.Item1 + " : " + message.Item2).ToArray();

        // Chaque geste, tel qu'il aurait un effet si rien ne l'en empêchait.
        static readonly Dictionary<string, Action<EntreeEnPartie>> Gestes = new Dictionary<string, Action<EntreeEnPartie>>
        {
            { "duree", entree => entree.ChoisirLaDuree(DeuxHeures) },
            { "frappe", entree => entree.Saisir("ACDEFH") },
            { "coller", entree => entree.Coller("HFEDCA") },
            { "creer", entree => entree.Creer() },
            { "rejoindre", entree => entree.Rejoindre() },
            { "comprendre", entree => entree.Comprendre() },
            { "couleur", entree => entree.ChoisirLaCouleur(4) },
            { "entrer", entree => entree.Entrer() },
            { "fermer", entree => entree.Fermer() },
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

        [Test]
        public void Au_depart_24_h_un_champ_vide_et_son_aide()
        {
            var entree = new Banc().Entree;

            Assert.That(entree.Duree, Is.SameAs(DureeDePartie.Preselection));
            Assert.That(entree.Code, Is.EqualTo(""));
            Assert.That(entree.MessageDuCode, Is.EqualTo("Saisis le code à 6 caractères."));
            Assert.That(entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));
            Assert.That(entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(entree.CouleurChoisie, Is.Null);
            Assert.That(entree.PeutCreer, Is.True);
            Assert.That(entree.PeutRejoindre, Is.False);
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
        [TestCase("K7M", "K7M", "", false)]
        [TestCase("k7m-p2q", LeCode, "", true)]
        [TestCase(LeCode, LeCode, "", true)]
        [TestCase("O0", "", "Saisis le code à 6 caractères.", false)]
        public void Le_code_se_normalise_et_seul_un_code_complet_se_rejoint(string saisie, string code, string message, bool complet)
        {
            var entree = new Banc().Entree;

            entree.Saisir(saisie);

            Assert.That(entree.Code, Is.EqualTo(code));
            Assert.That(entree.MessageDuCode, Is.EqualTo(message));
            Assert.That(entree.PeutRejoindre, Is.EqualTo(complet));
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

            Assert.That(Messages(banc), Is.EqualTo(trouve ? new string[0] : new[] { "code : Ce code n'existe pas." }));
            if (!trouve)
                Assert.That(banc.Photo, Is.EqualTo(photo));
        }

        // Fermée, la feuille n'a pas de geste.
        [Test]
        public void Sans_feuille_ses_gestes_sont_sans_effet()
        {
            var banc = new Banc();
            banc.Entree.Saisir(LeCode);

            VerifierSansEffet(banc, "comprendre", "couleur", "entrer", "fermer", "reessayer", "premier-plan");
        }

        // ─── « Créer une partie » et « Rejoindre » ouvrent la feuille ───────────────────────────

        [Test]
        public void Creer_lit_la_partie_active_sans_reprise_et_n_ouvre_la_feuille_qu_a_sa_reponse()
        {
            var banc = new Banc();

            banc.Entree.Creer();
            Assert.That(banc.Partie.Appels, Is.EqualTo(new[] { "partie" }));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Creation));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));

            banc.LireLaPartie(null);
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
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
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));

            banc.LireLesCouleurs(1, 2);
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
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

        // Une seule des deux sources suffit : l'arrivée sur l'Accueil, ou la lecture de « Créer ».
        [TestCase(false, false, FeuilleDEntree.Avertissement)]
        [TestCase(false, true, FeuilleDEntree.Couleur)]
        [TestCase(true, false, FeuilleDEntree.Couleur)]
        [TestCase(true, true, FeuilleDEntree.Couleur)]
        public void La_feuille_s_ouvre_sur_l_avertissement_s_il_n_a_jamais_ete_lu(bool luALArrivee, bool luDuServeur, FeuilleDEntree feuille)
        {
            var banc = new Banc(luALArrivee);
            banc.Entree.Creer();

            banc.LireLaPartie(null, luDuServeur);

            Assert.That(banc.Entree.Feuille, Is.EqualTo(feuille));
        }

        // Une lecture de « Créer » vaut pour « Rejoindre », qui n'en a pas.
        [Test]
        public void Un_avertissement_lu_du_serveur_reste_lu_pour_rejoindre()
        {
            var banc = new Banc(avertissementLu: false);
            banc.OuvrirPourCreer();
            banc.Entree.Fermer();

            banc.OuvrirPourRejoindre();

            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
        }

        // Un refus de la saisie, son contour en danger (spec UX §1.9) ; hors ligne, rien n'est refusé.
        [TestCase("code_inconnu", IconeDeMessage.Erreur)]
        [TestCase("partie_terminee", IconeDeMessage.Erreur)]
        [TestCase("partie_complete", IconeDeMessage.Erreur)]
        [TestCase("deja_dans_une_partie", IconeDeMessage.Erreur)]
        [TestCase("hors ligne", IconeDeMessage.Avertissement)]
        [TestCase("autre", IconeDeMessage.Aucune)]
        public void L_icone_du_champ_dit_la_sorte_de_son_message_jusqu_a_la_frappe_suivante(string reponse, IconeDeMessage icone)
        {
            var banc = new Banc();
            Assert.That(banc.Entree.IconeDuCode, Is.EqualTo(IconeDeMessage.Aucune));
            banc.Entree.Saisir(LeCode);
            banc.Entree.Rejoindre();

            banc.EchouerLeCode(reponse == "hors ligne" ? Issues.De(IssueDEchange.PasDeReseau) : Issues.Refus(409, reponse));
            Assert.That(banc.Entree.IconeDuCode, Is.EqualTo(icone));

            banc.Entree.Saisir("K7MP2");
            Assert.That(banc.Entree.IconeDuCode, Is.EqualTo(IconeDeMessage.Aucune));
        }

        // ─── L'avertissement ────────────────────────────────────────────────────────────────────

        [Test]
        public void Seul_J_ai_compris_quitte_l_avertissement_et_sans_attendre_l_envoi()
        {
            var banc = new Banc(avertissementLu: false);
            banc.OuvrirPourRejoindre();
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Avertissement));
            Assert.That(banc.Entree.PeutFermer, Is.False);
            VerifierSansEffet(banc, "duree", "frappe", "coller", "creer", "rejoindre", "couleur", "entrer", "fermer", "reessayer", "premier-plan");

            var envoi = banc.Entree.Comprendre();

            Assert.That(envoi.IsCompleted, Is.False);
            Assert.That(banc.DernierAppel, Is.EqualTo("avertissement"));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2 }));
            banc.Entree.ChoisirLaCouleur(3);
            Assert.That(banc.Entree.PeutEntrer, Is.True);
        }

        [TestCaseSource(nameof(Echecs))]
        public void Un_envoi_rate_de_la_lecture_ne_se_voit_pas_et_elle_reste_lue_ici(string nom, IssueAuthentifiee issue, bool reprise, bool horsLigne)
        {
            var banc = new Banc(avertissementLu: false);
            banc.Entree.Creer();
            banc.LireLaPartie(null);
            banc.Entree.Comprendre();
            var (photo, changements) = (banc.Photo, banc.Changements);

            banc.Partie.Avertissements[0].SetResult(issue);

            if (reprise)
            {
                VerifierLaReprise(banc);
                return;
            }
            Assert.That(banc.Photo, Is.EqualTo(photo));
            Assert.That(banc.Changements, Is.EqualTo(changements));

            banc.Entree.Fermer();
            banc.Entree.Creer();
            banc.LireLaPartie(null, avertissementLu: false);
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
        }

        [Test]
        public void Une_exception_de_la_lecture_remonte_sans_changer_l_ecran()
        {
            var banc = new Banc(avertissementLu: false);
            banc.Entree.Creer();
            banc.LireLaPartie(null);
            var envoi = banc.Entree.Comprendre();
            var photo = banc.Photo;

            banc.Partie.Avertissements[0].SetException(Panne);

            Assert.That(envoi.Exception?.InnerException, Is.SameAs(Panne));
            Assert.That(banc.Photo, Is.EqualTo(photo));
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
            Assert.That(banc.Entree.PeutEntrer, Is.False);
            Assert.That(banc.Entree.PeutChoisir(colorId), Is.EqualTo(libre));

            banc.Entree.ChoisirLaCouleur(colorId);

            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(libre ? colorId : (int?)null));
            Assert.That(banc.Entree.PeutEntrer, Is.EqualTo(libre));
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

        // Feuille ouverte, l'Accueil est derrière elle.
        [TestCase(false)]
        [TestCase(true)]
        public void Feuille_ouverte_les_gestes_de_l_Accueil_sont_sans_effet(bool parLeCode)
        {
            var banc = new Banc();
            banc.Ouvrir(parLeCode);

            VerifierSansEffet(banc, "duree", "frappe", "coller", "creer", "rejoindre", "comprendre", "entrer", "reessayer");
        }

        // Critère de #190 : fermer la feuille n'envoie ni création ni rejoint.
        [TestCase(false)]
        [TestCase(true)]
        public void Fermer_la_feuille_n_envoie_rien_et_n_oublie_que_la_couleur(bool parLeCode)
        {
            var banc = new Banc();
            banc.Entree.ChoisirLaDuree(DeuxHeures);
            banc.Ouvrir(parLeCode);
            banc.Entree.ChoisirLaCouleur(3);
            var (code, appels) = (banc.Entree.Code, banc.Partie.Appels.Count);
            Assert.That(banc.Entree.PeutFermer, Is.True);

            banc.Entree.Fermer();

            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.Duree, Is.SameAs(DeuxHeures));
            Assert.That(banc.Entree.Code, Is.EqualTo(code));
            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Entree.PeutCreer, Is.True);

            banc.Ouvrir(parLeCode);
            Assert.That(banc.Entree.PeutEntrer, Is.False);
        }

        // ─── L'entrée ───────────────────────────────────────────────────────────────────────────

        [TestCase(false, "creer:7200:3")]
        [TestCase(true, "rejoindre:K7MP2Q:3")]
        public void Entrer_cree_ou_rejoint_une_seule_fois_puis_reprend_la_sequence(bool parLeCode, string envoi)
        {
            var banc = new Banc();
            banc.Entree.ChoisirLaDuree(DeuxHeures);
            banc.Ouvrir(parLeCode);

            banc.Entrer();
            Assert.That(banc.DernierAppel, Is.EqualTo(envoi));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Entree));
            Assert.That(banc.Entree.PeutFermer, Is.False);
            Assert.That(banc.Reprises, Is.EqualTo(0));

            banc.Partie.Entrees[0].SetResult(new ReponseDeParticipation(Issues.De(IssueDEchange.Succes), EnCours));
            VerifierLaReprise(banc);
        }

        [Test]
        public void Une_couleur_prise_entre_temps_se_barre_ne_se_remplace_pas_et_la_grille_se_relit()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entrer();

            banc.EchouerLEntree(Issues.Refus(409, "couleur_prise"));

            Assert.That(banc.DernierAppel, Is.EqualTo("code:K7MP2Q"));
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.PeutEntrer, Is.False);
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Lecture));
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));

            banc.LireLesCouleurs(1, 2, 3, 4);
            Assert.That(banc.Entree.CouleursPrises, Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
            Assert.That(banc.Entree.PeutEntrer, Is.False);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));

            banc.Entree.ChoisirLaCouleur(5);
            Assert.That(banc.Entree.PeutEntrer, Is.True);
            Assert.That(Messages(banc), Is.Empty);
        }

        // Les quatre phrases de la spec UX §5.2, d'où que vienne le refus.
        static readonly (string Code, string Phrase)[] RefusDuCode =
        {
            ("code_inconnu", "Ce code n'existe pas."),
            ("partie_terminee", "Cette partie est terminée."),
            ("partie_complete", "Cette partie a déjà 10 joueurs."),
            ("deja_dans_une_partie", "Tu es déjà dans une partie."),
        };

        static IEnumerable<object[]> Refus() =>
            from refus in RefusDuCode
            from moment in new[] { "rejoindre", "premier-plan", "couleur-prise", "entrer" }
            // À l'entrée, « déjà dans une partie » se vérifie d'abord.
            where moment != "entrer" || refus.Code != "deja_dans_une_partie"
            select new object[] { moment, refus.Code, refus.Phrase };

        [TestCaseSource(nameof(Refus))]
        public void Un_refus_du_code_ferme_la_feuille_et_se_dit_sous_le_champ(string moment, string code, string phrase)
        {
            var banc = new Banc();
            var refus = Issues.Refus(409, code);
            if (moment == "rejoindre")
            {
                banc.Entree.Saisir(LeCode);
                banc.Entree.Rejoindre();
                banc.EchouerLeCode(refus);
            }
            else
            {
                banc.OuvrirPourRejoindre();
                banc.Entree.ChoisirLaCouleur(3);
                if (moment == "premier-plan")
                {
                    banc.Entree.RevenirAuPremierPlan();
                    banc.EchouerLeCode(refus);
                }
                else
                {
                    banc.Entree.Entrer();
                    banc.EchouerLEntree(moment == "entrer" ? refus : Issues.Refus(409, "couleur_prise"));
                    if (moment == "couleur-prise")
                        banc.EchouerLeCode(refus);
                }
            }

            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Fermee));
            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(Messages(banc), Is.EqualTo(new[] { "code : " + phrase }));
            Assert.That(banc.Entree.Code, Is.EqualTo(LeCode));
            Assert.That(banc.Entree.PeutRejoindre, Is.True);
            Assert.That(banc.Reprises, Is.EqualTo(0));
            Assert.That(banc.Partie.Appels, Has.No.Member("partie"));
        }

        // ─── Les issues sans réponse exploitable, de chaque appel ───────────────────────────────

        // Chaque appel qui peut échouer, hors la lecture de l'avertissement.
        public enum Appel
        {
            Creation,
            Verification,
            RelectureApresLeCode,
            Grille,
            RelectureApresLaGrille,
            Creer,
            Rejoindre,
            RelectureApresCreer,
            RelectureApresRejoindre,
        }

        // L'écran arrêté sur l'attente de cet appel, sa tâche, et de quoi y répondre.
        static (Banc Banc, Task Tache, Action<IssueAuthentifiee> Repondre, Action<Exception> Lever) EnAttente(Appel appel)
        {
            var banc = new Banc();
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
                case Appel.RelectureApresLaGrille:
                    banc.PerdreUneEntree();
                    banc.OuvrirPourRejoindre();
                    tache = banc.Entree.RevenirAuPremierPlan();
                    banc.EchouerLeCode(deja);
                    break;
                case Appel.Creer:
                case Appel.Rejoindre:
                    banc.Ouvrir(appel == Appel.Rejoindre);
                    tache = banc.Entrer();
                    return (banc, tache, banc.EchouerLEntree, banc.Partie.Entrees.Last().SetException);
                default:
                    banc.Ouvrir(appel == Appel.RelectureApresRejoindre);
                    tache = banc.Entrer();
                    banc.EchouerLEntree(Issues.De(IssueDEchange.ErreurServeur));
                    break;
            }
            return (banc, tache, banc.EchouerLaPartie, banc.Partie.Parties.Last().SetException);
        }

        static bool EstUneEntree(Appel appel) => appel >= Appel.Creer;

        // Ce que l'écran dit de l'échec d'un appel, à sa place (spec UX §5.1 à §5.3).
        static string MessageAttendu(Appel appel, bool horsLigne) => appel switch
        {
            Appel.Creation => "creer : " + (horsLigne ? "Pas de réseau. La partie n'est pas créée." : Injoignable),
            Appel.Verification or Appel.RelectureApresLeCode => horsLigne ? "code : Pas de réseau. Le code n'est pas vérifié." : "rejoindre : " + Injoignable,
            Appel.Grille or Appel.RelectureApresLaGrille => "grille : " + ErreurDeLaGrille,
            _ => "entrer : " + Injoignable,
        };

        // Le message, tout ce que le joueur avait choisi, et le même geste de nouveau offert.
        static void VerifierLEchec(Banc banc, Appel appel, bool horsLigne)
        {
            Assert.That(Messages(banc), Is.EqualTo(new[] { MessageAttendu(appel, horsLigne) }));
            Assert.That(banc.Entree.ActionEnCours, Is.EqualTo(ActionDeLAccueil.Aucune));
            Assert.That(banc.Reprises, Is.EqualTo(0));
            var surLaGrille = appel == Appel.Grille || appel == Appel.RelectureApresLaGrille;
            Assert.That(banc.Entree.Feuille, Is.EqualTo(surLaGrille || EstUneEntree(appel) ? FeuilleDEntree.Couleur : FeuilleDEntree.Fermee));
            Assert.That(banc.Entree.CouleurChoisie, Is.EqualTo(EstUneEntree(appel) ? 3 : (int?)null));
            Assert.That(banc.Entree.PeutEntrer, Is.EqualTo(EstUneEntree(appel)));
            Assert.That(banc.Entree.PeutReessayer, Is.EqualTo(surLaGrille));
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
            if (appel == Appel.Creer || appel == Appel.Rejoindre)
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
            if (appel == Appel.Creer || appel == Appel.Rejoindre)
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
            Assert.That(banc.Entree.PeutFermer, Is.EqualTo(enLecture));
            Assert.That(banc.Entree.PeutCreer || banc.Entree.PeutRejoindre || banc.Entree.PeutEntrer || banc.Entree.PeutReessayer || banc.Entree.PeutChoisir(4), Is.False);

            // Une lecture des couleurs n'empêche pas de fermer la feuille.
            VerifierSansEffet(banc, Gestes.Keys.Where(geste => !enLecture || geste != "fermer").ToArray());
        }

        // Le geste suivant efface le message du précédent, où qu'il soit.
        [TestCase(Appel.Creation, "frappe")]
        [TestCase(Appel.Creation, "duree")]
        [TestCase(Appel.Creation, "creer")]
        [TestCase(Appel.Verification, "frappe")]
        [TestCase(Appel.Verification, "duree")]
        [TestCase(Appel.Verification, "creer")]
        [TestCase(Appel.Verification, "rejoindre")]
        [TestCase(Appel.Grille, "reessayer")]
        [TestCase(Appel.Grille, "fermer")]
        [TestCase(Appel.RelectureApresRejoindre, "couleur")]
        [TestCase(Appel.RelectureApresRejoindre, "entrer")]
        [TestCase(Appel.RelectureApresRejoindre, "fermer")]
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
        [TestCase(false, null)]
        [TestCase(true, null)]
        [TestCase(false, "deja_dans_une_partie")]
        [TestCase(true, "deja_dans_une_partie")]
        public void Une_entree_dont_la_partie_se_relit_mene_en_partie_sans_message(bool parLeCode, string refus)
        {
            var banc = new Banc();
            banc.Ouvrir(parLeCode);
            banc.Entrer();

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
            banc.Entree.Fermer();
            var appels = banc.Partie.Appels.Count;

            banc.Entree.Rejoindre();
            banc.EchouerLeCode(Issues.Refus(409, "deja_dans_une_partie"));

            Assert.That(banc.Partie.Appels.Skip(appels), Is.EqualTo(relue ? new[] { "code:K7MP2Q", "partie" } : new[] { "code:K7MP2Q" }));
            Assert.That(Messages(banc), Is.EqualTo(relue ? new string[0] : new[] { "code : Tu es déjà dans une partie." }));
        }

        // Un refus reçu entre-temps ne dit rien du premier envoi, qui peut encore aboutir.
        [TestCase("partie_complete")]
        [TestCase("deja_dans_une_partie")]
        public void Une_entree_sans_reponse_le_reste_apres_un_refus(string refus)
        {
            var banc = new Banc();
            banc.PerdreUneEntree();
            banc.OuvrirPourRejoindre();
            banc.Entrer();
            banc.EchouerLEntree(Issues.Refus(409, refus));
            if (refus == "deja_dans_une_partie")
                banc.LireLaPartie(null);
            banc.Entree.Fermer();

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
            Assert.That(banc.Entree.PeutEntrer, Is.True);
            Assert.That(Messages(banc), Is.Empty);
        }

        [Test]
        public void Au_premier_plan_une_couleur_choisie_devenue_prise_ne_l_est_plus()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entree.ChoisirLaCouleur(3);
            banc.Entree.RevenirAuPremierPlan();

            banc.LireLesCouleurs(1, 2, 3);

            Assert.That(banc.Entree.CouleurChoisie, Is.Null);
            Assert.That(banc.Entree.PeutEntrer, Is.False);
            Assert.That(banc.Entree.Feuille, Is.EqualTo(FeuilleDEntree.Couleur));
            Assert.That(Messages(banc), Is.EqualTo(new[] { "grille : " + VientDEtrePrise }));
        }

        // Toutes les couleurs d'une partie à créer sont libres : rien ne se lit.
        [Test]
        public void Au_premier_plan_une_partie_a_creer_ne_lit_rien()
        {
            var banc = new Banc();
            banc.OuvrirPourRejoindre();
            banc.Entree.Fermer();
            banc.OuvrirPourCreer();
            Assert.That(banc.Entree.CouleursPrises, Is.Empty);

            VerifierSansEffet(banc, "premier-plan");
        }

        // Ce n'est pas un geste du joueur : le message qu'il n'a pas encore lu reste.
        [Test]
        public void Au_premier_plan_le_message_sous_entrer_reste()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.RelectureApresRejoindre);
            repondre(Issues.De(IssueDEchange.ErreurServeur));

            banc.Entree.RevenirAuPremierPlan();
            banc.LireLesCouleurs(1, 2);

            Assert.That(Messages(banc), Is.EqualTo(new[] { "entrer : " + Injoignable }));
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
            Assert.That(banc.Entree.PeutEntrer, Is.True);
        }

        [Test]
        public void Une_grille_en_erreur_ne_l_est_plus_a_la_feuille_suivante()
        {
            var (banc, _, repondre, _) = EnAttente(Appel.Grille);
            repondre(Issues.De(IssueDEchange.ErreurServeur));
            banc.Entree.Fermer();

            banc.OuvrirPourCreer();

            Assert.That(banc.Entree.Grille, Is.EqualTo(EtatDeLaGrille.Prete));
        }

        // ─── Une lecture des couleurs que la fermeture périme ───────────────────────────────────

        static readonly Dictionary<string, Action<TaskCompletionSource<ReponseDInvitation>>> ReponsesPerimees =
            new Dictionary<string, Action<TaskCompletionSource<ReponseDInvitation>>>
            {
                { "couleurs", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.Succes), new[] { 5 })) },
                { "refus", lecture => lecture.SetResult(new ReponseDInvitation(Issues.Refus(409, "partie_terminee"))) },
                { "echec", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(IssueDEchange.ErreurServeur))) },
                { "session", lecture => lecture.SetResult(new ReponseDInvitation(Issues.De(new AucuneSession()))) },
                { "exception", lecture => lecture.SetException(Panne) },
            };

        [Test]
        public void Une_lecture_perimee_par_la_fermeture_ne_change_rien(
            [Values("couleurs", "refus", "echec", "session", "exception")] string reponse, [Values(false, true)] bool pendantUneAction)
        {
            var (banc, tache, _, _) = EnAttente(Appel.Grille);
            var lecture = banc.Partie.Codes.Last();
            banc.Entree.Fermer();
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

        // La réponse la plus tardive ne reprend pas la séquence une seconde fois.
        [Test]
        public void La_sequence_ne_se_reprend_qu_une_fois()
        {
            var banc = new Banc(avertissementLu: false);
            banc.Entree.Creer();
            banc.LireLaPartie(null);
            banc.Entree.Comprendre();
            banc.Entrer();
            banc.Partie.Entrees[0].SetResult(new ReponseDeParticipation(Issues.De(IssueDEchange.Succes), EnCours));

            banc.Partie.Avertissements[0].SetResult(Issues.De(new AucuneSession()));

            VerifierLaReprise(banc);
        }

        // La lecture de l'avertissement peut rendre une session perdue pendant l'entrée : la séquence reprend,
        // et la réponse de l'entrée n'y change plus rien.
        [TestCase(false)]
        [TestCase(true)]
        public void Une_entree_que_la_fin_devance_est_perimee(bool exception)
        {
            var banc = new Banc(avertissementLu: false);
            banc.Entree.Creer();
            banc.LireLaPartie(null);
            banc.Entree.Comprendre();
            banc.Entrer();
            banc.Partie.Avertissements[0].SetResult(Issues.De(new AucuneSession()));
            var (appels, changements) = (banc.Partie.Appels.Count, banc.Changements);

            if (exception)
                banc.Partie.Entrees[0].SetException(Panne);
            else
                banc.EchouerLEntree(Issues.De(IssueDEchange.ErreurServeur));

            Assert.That(banc.Partie.Appels.Count, Is.EqualTo(appels));
            Assert.That(banc.Changements, Is.EqualTo(changements));
            VerifierLaReprise(banc);
        }
    }
}
