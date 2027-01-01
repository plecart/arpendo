using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using Arpendo.Domaine.Tests.Partie;
using Arpendo.Domaine.Tests.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// La séquence de démarrage, une table d'étapes (spec UX §2.1 ; cadrage §8.3), sur des étapes
    /// factices, puis celle du jeu sur un faux serveur, un faux relais, un faux compte et une fausse partie. Ce
    /// fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR
    /// client-03, décision 2).
    /// </summary>
    public class SequenceDeDemarrageTests
    {
        // Une étape qui note son passage dans le journal partagé, puis rend son arrêt suivant —
        // null, l'étape passe —, ou une tâche que le test termine.
        sealed class EtapeFactice : IEtapeDeDemarrage
        {
            readonly string nom;
            readonly List<string> journal;
            readonly Queue<ArretDuDemarrage> arrets;

            public EtapeFactice(string nom, List<string> journal, params ArretDuDemarrage[] arrets)
            {
                this.nom = nom;
                this.journal = journal;
                this.arrets = new Queue<ArretDuDemarrage>(arrets);
            }

            public TaskCompletionSource<ArretDuDemarrage> Retenue { get; set; }

            public Task<ArretDuDemarrage> Executer()
            {
                journal.Add(nom);
                return Retenue?.Task ?? Task.FromResult(arrets.Count > 0 ? arrets.Dequeue() : null);
            }
        }

        static ArretDuDemarrage Derouler(SequenceDeDemarrage sequence)
        {
            var deroulee = sequence.Derouler();
            Assert.That(deroulee.IsCompleted, Is.True);
            return deroulee.Result;
        }

        [Test]
        public void Toutes_les_etapes_passees_dans_l_ordre_la_sequence_est_terminee()
        {
            var journal = new List<string>();
            var sequence = new SequenceDeDemarrage(
                new EtapeFactice("a", journal), new EtapeFactice("b", journal), new EtapeFactice("c", journal));

            Assert.That(Derouler(sequence), Is.Null);
            Assert.That(journal, Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void Une_etape_qui_s_arrete_rend_son_arret_et_les_suivantes_ne_sont_pas_executees()
        {
            var journal = new List<string>();
            var sequence = new SequenceDeDemarrage(
                new EtapeFactice("a", journal), new EtapeFactice("b", journal, ArretDuDemarrage.ServeurInjoignable), new EtapeFactice("c", journal));

            Assert.That(Derouler(sequence), Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(journal, Is.EqualTo(new[] { "a", "b" }));
        }

        // « Réessayer » relance la séquence depuis sa première étape : le contrôle de version se
        // rejoue.
        [Test]
        public void Derouler_apres_un_arret_reprend_depuis_la_premiere_etape()
        {
            var journal = new List<string>();
            var sequence = new SequenceDeDemarrage(
                new EtapeFactice("a", journal), new EtapeFactice("b", journal, ArretDuDemarrage.ServeurInjoignable, null));

            Derouler(sequence);
            var arret = Derouler(sequence);

            Assert.That(arret, Is.Null);
            Assert.That(journal, Is.EqualTo(new[] { "a", "b", "a", "b" }));
        }

        // La mise à jour requise ne se quitte pas.
        [Test]
        public void Apres_la_mise_a_jour_requise_derouler_ne_relance_rien()
        {
            var journal = new List<string>();
            var sequence = new SequenceDeDemarrage(new EtapeFactice("a", journal, ArretDuDemarrage.MiseAJour, null));

            Derouler(sequence);

            Assert.That(Derouler(sequence), Is.SameAs(ArretDuDemarrage.MiseAJour));
            Assert.That(journal, Is.EqualTo(new[] { "a" }));
        }

        // Un second « Réessayer » pendant le déroulé n'en lance pas un second.
        [Test]
        public void Derouler_pendant_un_deroule_rend_le_meme_sans_le_relancer()
        {
            var journal = new List<string>();
            var etape = new EtapeFactice("a", journal) { Retenue = new TaskCompletionSource<ArretDuDemarrage>() };
            var sequence = new SequenceDeDemarrage(etape);

            var premier = sequence.Derouler();
            var second = sequence.Derouler();
            etape.Retenue.SetResult(ArretDuDemarrage.ServeurInjoignable);

            Assert.That(second, Is.SameAs(premier));
            Assert.That(premier.Result, Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(journal, Is.EqualTo(new[] { "a" }));
        }

        static readonly PartieActive EnCours =
            new PartieActive("partie-1", "K7MP2Q", new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), 300, 3, "plein");

        // ─── La séquence du jeu ─────────────────────────────────────────────────────────────────

        // La version, puis la session, le pseudo et la partie active, sur un faux serveur, un faux relais, un
        // faux compte et une fausse partie ; TentativesAvantSession compte les tentatives du serveur au premier appel du relais, -1
        // s'il n'est pas appelé.
        sealed class Jeu
        {
            // Les réponses du serveur, séparées d'un blanc, et celles du relais : une par déroulé.
            public Jeu(string versions, params ReponseDuRelais[] sessions)
            {
                Serveur = new FauxServeur(versions.Split(' '));
                Relais = new FauxRelais(sessions) { AuJeton = () => TentativesAvantSession = Serveur.Tentatives.Count };
                Reprises = new Reprises(_ => Task.CompletedTask);
                Client = new ClientHttp(Serveur, Reprises, 42);
            }

            public FauxServeur Serveur { get; }

            public FauxRelais Relais { get; }

            public FauxCompte Compte { get; } = new FauxCompte();

            public FaussePartieDuJoueur Partie { get; } = new FaussePartieDuJoueur();

            public List<PartieActive> Trouvees { get; } = new List<PartieActive>();

            public Reprises Reprises { get; }

            public ClientHttp Client { get; }

            public int TentativesAvantSession { get; private set; } = -1;

            public IEtapeDeDemarrage Version => new EtapeDeVersion(Client, "https://api");

            public IEtapeDeDemarrage Session => new EtapeDeSession(Relais, Reprises);

            public SequenceDeDemarrage Sequence => SequenceDeDemarrage.DuJeu(Client, "https://api", Relais, Compte, Partie, Reprises, Trouvees.Add);
        }

        // Critères de #188 et de #189, et la spec UX §2.1 : l'ordre version → session → pseudo → partie active.
        [Test]
        public void La_sequence_du_jeu_controle_la_version_puis_la_session_puis_le_pseudo_puis_la_partie_active()
        {
            var jeu = new Jeu("200", new Jeton("jeton", 1));

            var deroulee = jeu.Sequence.Derouler();

            Assert.That(jeu.TentativesAvantSession, Is.EqualTo(1));
            Assert.That(jeu.Relais.Forces, Is.EqualTo(new[] { false }));
            Assert.That(jeu.Compte.Appels, Is.EqualTo(new[] { "compte" }));
            Assert.That(jeu.Partie.Appels, Is.Empty);
            jeu.Compte.Comptes[0].SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.Succes), "compte-1", "Alex"));
            Assert.That(jeu.Partie.Appels, Is.EqualTo(new[] { "partie+reprises" }));
            jeu.Partie.Parties[0].SetResult(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), EnCours, avertissementLu: true));
            Assert.That(deroulee.Result, Is.Null);
            Assert.That(jeu.Trouvees, Is.EqualTo(new[] { EnCours }));
        }

        [Test]
        public void Un_joueur_sans_partie_active_arrete_la_sequence_du_jeu_sur_l_Accueil([Values(false, true)] bool avertissementLu)
        {
            var jeu = new Jeu("200", new Jeton("jeton", 1));

            var deroulee = jeu.Sequence.Derouler();
            jeu.Compte.Comptes[0].SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.Succes), "compte-1", "Alex"));
            jeu.Partie.Parties[0].SetResult(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), null, avertissementLu));

            Assert.That(deroulee.Result.Ecran, Is.EqualTo(EcranDeDemarrage.Accueil));
            Assert.That(deroulee.Result.AvertissementLu, Is.EqualTo(avertissementLu));
        }

        // Les Paramètres montrent le pseudo que la séquence a lu, sans le relire (#191, décision 12).
        [Test]
        public void L_arret_sur_l_Accueil_porte_le_pseudo_du_compte_lu_par_ce_deroule()
        {
            var jeu = new Jeu("200 200", new Jeton("jeton", 1), new Jeton("jeton", 1));
            var sequence = jeu.Sequence;

            // Le second compte se connecte après la suppression du premier.
            foreach (var pseudo in new[] { "Alex", "Théo" })
            {
                var deroulee = sequence.Derouler();
                jeu.Compte.Comptes.Last().SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.Succes), "compte-de-" + pseudo, pseudo));
                jeu.Partie.Parties.Last().SetResult(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), null, avertissementLu: false));

                Assert.That(deroulee.Result.Pseudo, Is.EqualTo(pseudo));
            }
        }

        [Test]
        public void Le_compte_supprime_arrete_sur_Connexion_avec_son_seul_message()
        {
            var arret = ArretDuDemarrage.CompteSupprime;

            EtapeDuPseudoTests.Verifier(arret, EcranDeDemarrage.Connexion, null, false);
            Assert.That(arret.MessageDeConnexion, Is.EqualTo("compteSupprime"));
            Assert.That(Textes.Fr.ContainsKey(arret.MessageDeConnexion), Is.True);
        }

        [Test]
        public void Tout_autre_arret_laisse_l_accroche_et_seul_l_Accueil_porte_un_pseudo()
        {
            var sansPseudo = new[]
            {
                ArretDuDemarrage.MiseAJour,
                ArretDuDemarrage.ServeurInjoignable,
                ArretDuDemarrage.Connexion,
                ArretDuDemarrage.ChoixDuPseudo,
                ArretDuDemarrage.ApresUnePerte(CauseDePerte.Generique),
                ArretDuDemarrage.ApresUnePerte(CauseDePerte.Banni),
            };
            var accueil = ArretDuDemarrage.Accueil(avertissementLu: true, pseudo: "Alex");

            Assert.That(sansPseudo.Append(accueil).Select(arret => arret.MessageDeConnexion), Is.All.Null);
            Assert.That(sansPseudo.Append(ArretDuDemarrage.CompteSupprime).Select(arret => arret.Pseudo), Is.All.Null);
            Assert.That(accueil.Pseudo, Is.EqualTo("Alex"));
        }

        [Test]
        public void Un_compte_sans_pseudo_arrete_la_sequence_du_jeu_sur_son_choix()
        {
            var jeu = new Jeu("200", new Jeton("jeton", 1));

            var deroulee = jeu.Sequence.Derouler();
            jeu.Compte.Comptes[0].SetResult(new ReponseDuCompte(Issues.De(IssueDEchange.Succes), "compte-1"));

            Assert.That(deroulee.Result, Is.SameAs(ArretDuDemarrage.ChoixDuPseudo));
            Assert.That(jeu.Partie.Appels, Is.Empty);
        }

        // La version refusée ou injoignable, la session n'est jamais appelée : aucun appel
        // authentifié avant le contrôle de version (spec UX §2.1, étape 1).
        [TestCase("426", EcranDeDemarrage.MiseAJour)]
        [TestCase("injoignable", EcranDeDemarrage.ServeurInjoignable)]
        public void Sans_version_acceptee_la_session_n_est_jamais_appelee(string version, EcranDeDemarrage ecran)
        {
            var jeu = new Jeu(version, new Jeton("jeton", 1));

            var arret = Derouler(jeu.Sequence);

            Assert.That(arret.Ecran, Is.EqualTo(ecran));
            Assert.That(jeu.Relais.Forces, Is.Empty);
        }

        [TestCase("426", EcranDeDemarrage.MiseAJour)]
        [TestCase("200", EcranDeDemarrage.Connexion)]
        public void Sans_version_ni_session_le_compte_n_est_jamais_lu(string version, EcranDeDemarrage ecran)
        {
            var jeu = new Jeu(version, new AucuneSession());

            var arret = Derouler(jeu.Sequence);

            Assert.That(arret.Ecran, Is.EqualTo(ecran));
            Assert.That(jeu.Compte.Appels, Is.Empty);
        }

        // Critère de #188 : une étape factice s'ajoute d'une ligne, sans toucher aux deux autres — ce que fera
        // « permissions ».
        [Test]
        public void Une_etape_ajoutee_d_une_ligne_suit_la_version_et_la_session()
        {
            var jeu = new Jeu("200", new Jeton("jeton", 1));
            var journal = new List<string>();
            var factice = new EtapeFactice("partie", journal, ArretDuDemarrage.ServeurInjoignable);

            var arret = Derouler(new SequenceDeDemarrage(jeu.Version, jeu.Session, factice));

            Assert.That(arret, Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(jeu.Serveur.Tentatives.Count, Is.EqualTo(1));
            Assert.That(jeu.Relais.Forces, Is.EqualTo(new[] { false }));
            Assert.That(journal, Is.EqualTo(new[] { "partie" }));
        }

        // Une étape qui s'arrête avant elle, l'étape ajoutée n'est pas menée.
        [Test]
        public void Une_etape_ajoutee_n_est_pas_menee_si_la_session_s_arrete()
        {
            var jeu = new Jeu("200", new AucuneSession());
            var journal = new List<string>();

            var arret = Derouler(new SequenceDeDemarrage(jeu.Version, jeu.Session, new EtapeFactice("partie", journal)));

            Assert.That(arret, Is.SameAs(ArretDuDemarrage.Connexion));
            Assert.That(journal, Is.Empty);
        }
    }
}
