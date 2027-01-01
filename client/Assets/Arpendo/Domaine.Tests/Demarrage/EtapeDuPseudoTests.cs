using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// L'étape du pseudo de la séquence de démarrage (spec UX §4.1 ; issue #189), sur un faux compte et
    /// une fausse horloge : du compte lu, la suite, le choix du pseudo, ou l'écran de l'échec. Ce fichier
    /// tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5
    /// (ADR client-03, décision 2).
    /// </summary>
    public class EtapeDuPseudoTests
    {
        readonly List<double> attentes = new List<double>();

        // NUnit garde une instance par classe de tests.
        [SetUp]
        public void Preparer() => attentes.Clear();

        // Mène l'étape ; le compte rend ces réponses, dans l'ordre, et chacune est lue.
        ArretDuDemarrage Executer(params ReponseDuCompte[] reponses)
        {
            var compte = new FauxCompte();
            var reprises = new Reprises(delai =>
            {
                attentes.Add(delai.TotalSeconds);
                return Task.CompletedTask;
            });
            var executee = new EtapeDuPseudo(compte, reprises).Executer();
            foreach (var reponse in reponses)
                compte.Comptes.Last().SetResult(reponse);
            Assert.That(executee.IsCompleted, Is.True);
            Assert.That(compte.Comptes.Count, Is.EqualTo(reponses.Length));
            return executee.Result;
        }

        static ReponseDuCompte Lu(string id, string pseudo) => new ReponseDuCompte(Issues.De(IssueDEchange.Succes), id, pseudo);

        // Critère de #189 : un compte qui a un pseudo ne voit jamais l'écran, un compte sans y arrive.
        [Test]
        public void Un_compte_qui_a_un_pseudo_passe_a_l_etape_suivante()
        {
            Assert.That(Executer(Lu("compte-1", "Alex")), Is.Null);
        }

        [Test]
        public void Un_compte_sans_pseudo_arrete_sur_le_choix_du_pseudo()
        {
            var arret = Executer(Lu("compte-1", null));

            Assert.That(arret, Is.SameAs(ArretDuDemarrage.ChoixDuPseudo));
            Assert.That(arret.Ecran, Is.EqualTo(EcranDeDemarrage.ChoixDuPseudo));
        }

        [Test]
        public void Le_pseudo_est_celui_de_la_derniere_lecture_meme_ratee()
        {
            var compte = new FauxCompte();
            var etape = new EtapeDuPseudo(compte, new Reprises(_ => Task.CompletedTask));
            foreach (var (lu, pseudo) in new[] { (Lu("compte-1", "Alex"), "Alex"), (Lu(null, null), null) })
            {
                etape.Executer();
                compte.Comptes.Last().SetResult(lu);
                Assert.That(etape.Pseudo, Is.EqualTo(pseudo));
            }
        }

        // Sans compte lu, rien ne dit que le pseudo manque : l'écran du choix ne s'ouvre pas.
        [Test]
        public void Un_compte_illisible_arrete_sur_le_serveur_injoignable()
        {
            Assert.That(Executer(Lu(null, null)), Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
        }

        // Une réponse du relais sans jeton arrête comme à l'étape de session : même table.
        [TestCaseSource(typeof(EtapeDeSessionTests), nameof(EtapeDeSessionTests.Arrets))]
        public void Une_reponse_sans_jeton_arrete_comme_a_l_etape_de_session(ReponseDuRelais reponse, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            Verifier(Executer(new ReponseDuCompte(Issues.De(reponse))), ecran, bandeau, modale);
        }

        // Toutes les valeurs d'IssueDEchange, hors du succès : une valeur ajoutée rougit dans Issues.De.
        // Le 401, rejoué une fois, est une session perdue. ClientHttp a déjà repris ce qui se reprend.
        // La même table sert à l'étape de partie active.
        public static IEnumerable<object[]> Echecs() =>
            Enum.GetValues(typeof(IssueDEchange)).Cast<IssueDEchange>().Where(issue => issue != IssueDEchange.Succes).Select(issue => issue switch
            {
                IssueDEchange.NonAuthentifie => new object[] { issue, EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
                IssueDEchange.CompteBanni => new object[] { issue, EcranDeDemarrage.Connexion, null, true },
                IssueDEchange.MiseAJourRequise => new object[] { issue, EcranDeDemarrage.MiseAJour, null, false },
                _ => new object[] { issue, EcranDeDemarrage.ServeurInjoignable, null, false },
            });

        [TestCaseSource(nameof(Echecs))]
        public void Un_echange_en_echec_arrete_sur_son_ecran_sans_reprise(IssueDEchange issue, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            Verifier(Executer(new ReponseDuCompte(Issues.De(issue))), ecran, bandeau, modale);
            Assert.That(attentes, Is.Empty);
        }

        [Test]
        public void Un_jeton_indisponible_faute_de_reseau_est_repris_jusqu_a_ce_que_le_compte_se_lise()
        {
            var sansReseau = new ReponseDuCompte(Issues.De(new JetonIndisponible(IssueDEchange.PasDeReseau)));

            Assert.That(Executer(sansReseau, sansReseau, Lu("compte-1", "Alex")), Is.Null);
            Assert.That(attentes, Is.EqualTo(new double[] { 1, 2 }));
        }

        internal static void Verifier(ArretDuDemarrage arret, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            Assert.That(arret.Ecran, Is.EqualTo(ecran));
            Assert.That(arret.BandeauDeSessionPerdue, Is.EqualTo(bandeau));
            Assert.That(arret.ModaleDuCompteBanni, Is.EqualTo(modale));
        }
    }
}
