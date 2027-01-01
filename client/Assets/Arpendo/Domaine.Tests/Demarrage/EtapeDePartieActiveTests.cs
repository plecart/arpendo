using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// L'étape « ai-je une partie active ? » de la séquence de démarrage (spec UX §2.1, étape 3), sur une
    /// fausse partie et une fausse horloge : la suite, l'Accueil, ou l'écran de l'échec, le même qu'à
    /// l'étape du pseudo. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au
    /// sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EtapeDePartieActiveTests
    {
        static readonly PartieActive EnCours =
            new PartieActive("partie-1", "K7MP2Q", new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), 300, 1, "plein");

        readonly List<double> attentes = new List<double>();
        readonly List<PartieActive> trouvees = new List<PartieActive>();

        // NUnit garde une instance par classe de tests.
        [SetUp]
        public void Preparer()
        {
            attentes.Clear();
            trouvees.Clear();
        }

        // Une partie du joueur dont l'étape ne lit que la partie active : ses réponses, dans l'ordre.
        sealed class FaussePartie : IPartieDuJoueur
        {
            public FaussePartie(IEnumerable<ReponseDeMaPartie> reponses)
            {
                Restantes = new Queue<ReponseDeMaPartie>(reponses);
            }

            public Queue<ReponseDeMaPartie> Restantes { get; }

            // Sans reprise, le démarrage s'arrêterait à la première coupure.
            public Task<ReponseDeMaPartie> MaPartie(bool avecReprises) =>
                avecReprises ? Task.FromResult(Restantes.Dequeue()) : throw new NotSupportedException();

            public Task<ReponseDInvitation> VerifierLeCode(string code) => throw new NotSupportedException();

            public Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId) => throw new NotSupportedException();

            public Task<ReponseDeParticipation> Rejoindre(string code, int colorId) => throw new NotSupportedException();

            public Task<IssueAuthentifiee> DaterLAvertissement() => throw new NotSupportedException();
        }

        // Mène l'étape ; le serveur rend ces réponses, dans l'ordre, et chacune est lue.
        ArretDuDemarrage Executer(params ReponseDeMaPartie[] reponses)
        {
            var partie = new FaussePartie(reponses);
            var reprises = new Reprises(delai =>
            {
                attentes.Add(delai.TotalSeconds);
                return Task.CompletedTask;
            });
            var executee = new EtapeDePartieActive(partie, reprises, () => "Alex", trouvees.Add).Executer();
            Assert.That(executee.IsCompleted, Is.True);
            Assert.That(partie.Restantes, Is.Empty);
            return executee.Result;
        }

        static ReponseDeMaPartie Lue(PartieActive partie, bool avertissementLu = false) =>
            new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes), partie, avertissementLu);

        [TestCase(false)]
        [TestCase(true)]
        public void Une_partie_active_est_rendue_et_passe_a_l_etape_suivante(bool avertissementLu)
        {
            Assert.That(Executer(Lue(EnCours, avertissementLu)), Is.Null);
            Assert.That(trouvees, Is.EqualTo(new[] { EnCours }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Sans_partie_active_l_arret_est_l_accueil_et_dit_le_pseudo_et_si_l_avertissement_est_lu(bool avertissementLu)
        {
            var arret = Executer(Lue(null, avertissementLu));

            EtapeDuPseudoTests.Verifier(arret, EcranDeDemarrage.Accueil, null, false);
            Assert.That(arret.AvertissementLu, Is.EqualTo(avertissementLu));
            Assert.That(trouvees, Is.Empty);
            Assert.That(arret.Pseudo, Is.EqualTo("Alex"));
        }

        // Ne jamais router vers le Menu par défaut (spec UX §2.1) : sans lecture, rien ne dit que la partie
        // manque.
        [Test]
        public void Une_reponse_illisible_arrete_sur_le_serveur_injoignable()
        {
            Assert.That(Executer(new ReponseDeMaPartie(Issues.De(IssueDEchange.Succes))), Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(trouvees, Is.Empty);
        }

        [TestCaseSource(typeof(EtapeDeSessionTests), nameof(EtapeDeSessionTests.Arrets))]
        public void Une_reponse_sans_jeton_arrete_comme_a_l_etape_de_session(ReponseDuRelais reponse, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            EtapeDuPseudoTests.Verifier(Executer(new ReponseDeMaPartie(Issues.De(reponse))), ecran, bandeau, modale);
        }

        [TestCaseSource(typeof(EtapeDuPseudoTests), nameof(EtapeDuPseudoTests.Echecs))]
        public void Un_echange_en_echec_arrete_comme_a_l_etape_du_pseudo(IssueDEchange issue, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            EtapeDuPseudoTests.Verifier(Executer(new ReponseDeMaPartie(Issues.De(issue))), ecran, bandeau, modale);
            Assert.That(attentes, Is.Empty);
        }

        [Test]
        public void Un_jeton_indisponible_faute_de_reseau_est_repris_jusqu_a_ce_que_la_partie_se_lise()
        {
            var sansReseau = new ReponseDeMaPartie(Issues.De(new JetonIndisponible(IssueDEchange.PasDeReseau)));

            Assert.That(Executer(sansReseau, sansReseau, Lue(EnCours)), Is.Null);
            Assert.That(attentes, Is.EqualTo(new double[] { 1, 2 }));
        }
    }
}
