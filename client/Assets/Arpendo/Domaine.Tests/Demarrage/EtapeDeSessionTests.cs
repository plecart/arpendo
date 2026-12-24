using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// L'étape de session de la séquence de démarrage (spec UX §2.1, étape 2 ; §2.4, priorité 4 ;
    /// §4), sur un faux relais et une fausse horloge : de la réponse de <c>JetonAcces(false)</c>, la
    /// suite ou l'écran où elle s'arrête. Ce fichier tourne par <c>dotnet test</c> et en EditMode :
    /// il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EtapeDeSessionTests
    {
        // Le relais, et les délais attendus par la fausse horloge.
        sealed class Banc
        {
            public Banc(params ReponseDuRelais[] reponses)
            {
                Relais = new FauxRelais(reponses);
                Reprises = new Reprises(delai =>
                {
                    Attentes.Add(delai.TotalSeconds);
                    ReseauPendantLesAttentes.Add(Reprises.ReseauAbsent);
                    return Task.CompletedTask;
                });
            }

            public FauxRelais Relais { get; }

            public Reprises Reprises { get; }

            public List<double> Attentes { get; } = new List<double>();

            public List<bool> ReseauPendantLesAttentes { get; } = new List<bool>();

            public ArretDuDemarrage Executer()
            {
                var executee = new EtapeDeSession(Relais, Reprises).Executer();
                Assert.That(executee.IsCompleted, Is.True);
                return executee.Result;
            }
        }

        [Test]
        public void Un_jeton_passe_a_l_etape_suivante_sans_forcer_le_rafraichissement()
        {
            var banc = new Banc(new Jeton("jeton", 1));

            Assert.That(banc.Executer(), Is.Null);
            Assert.That(banc.Relais.Forces, Is.EqualTo(new[] { false }));
        }

        // Chaque réponse sans jeton, et l'écran où elle arrête : l'écran, la clé du texte du bandeau
        // de priorité 4, la modale du compte banni. Toutes les raisons de NomsDuPont.Raisons, et une
        // inconnue ; toutes les réponses du relais, y compris celles que JetonAcces ne rend pas.
        // L'étape du pseudo s'éprouve sur la même table.
        internal static readonly object[] Arrets =
        {
            // La déconnexion volontaire rend aucuneSession : aucun bandeau (ADR backend-11, point 7).
            new object[] { new AucuneSession(), EcranDeDemarrage.Connexion, null, false },
            new object[] { new SessionPerdue("session_remplacee"), EcranDeDemarrage.Connexion, "bandeauSessionRemplacee", false },
            new object[] { new SessionPerdue("session_inconnue"), EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
            new object[] { new SessionPerdue("session_expiree"), EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
            new object[] { new SessionPerdue("session_fermee"), EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
            new object[] { new SessionPerdue("stockage"), EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
            new object[] { new SessionPerdue("raison_inconnue"), EcranDeDemarrage.Connexion, "bandeauSessionPerdue", false },
            // Le compte banni : la modale de la spec UX §4, jamais le bandeau.
            new object[] { new SessionPerdue("compte_banni"), EcranDeDemarrage.Connexion, null, true },
            new object[] { new MiseAJourRequise(), EcranDeDemarrage.MiseAJour, null, false },
            // Toute autre réponse sans jeton suit la voie du serveur injoignable (décision 4 de #188).
            new object[] { new JetonIndisponible(IssueDEchange.ServeurInjoignable), EcranDeDemarrage.ServeurInjoignable, null, false },
            new object[] { new Echec("interne"), EcranDeDemarrage.ServeurInjoignable, null, false },
            new object[] { new Annule(), EcranDeDemarrage.ServeurInjoignable, null, false },
            new object[] { new Fait(), EcranDeDemarrage.ServeurInjoignable, null, false },
            new object[] { new SessionOuverte("jeton", 1, "compte", null, null), EcranDeDemarrage.ServeurInjoignable, null, false },
        };

        [TestCaseSource(nameof(Arrets))]
        public void Une_reponse_sans_jeton_arrete_sur_son_ecran(ReponseDuRelais reponse, EcranDeDemarrage ecran, string bandeau, bool modale)
        {
            var arret = new Banc(reponse).Executer();

            Assert.That(arret.Ecran, Is.EqualTo(ecran));
            Assert.That(arret.BandeauDeSessionPerdue, Is.EqualTo(bandeau));
            Assert.That(arret.ModaleDuCompteBanni, Is.EqualTo(modale));
        }

        // Une réponse du relais ajoutée sans son cas rougit ici.
        [Test]
        public void La_table_couvre_chaque_reponse_du_relais()
        {
            var couvertes = Arrets.Select(cas => ((object[])cas)[0].GetType()).Append(typeof(Jeton)).Distinct();
            var reponses = typeof(ReponseDuRelais).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && !type.IsAbstract);

            Assert.That(couvertes, Is.EquivalentTo(reponses));
        }

        // Une raison ajoutée à NomsDuPont.Raisons sans son cas rougit ici.
        [Test]
        public void La_table_couvre_chaque_raison_de_perte()
        {
            var raisons = typeof(NomsDuPont.Raisons).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(champ => champ.IsLiteral).Select(champ => (string)champ.GetRawConstantValue()).ToList();
            var couvertes = Arrets.Select(cas => ((object[])cas)[0]).OfType<SessionPerdue>().Select(perdue => perdue.Raison);

            Assert.That(raisons, Is.Not.Empty);
            Assert.That(raisons, Is.SubsetOf(couvertes));
        }

        // Le jeton indisponible, de toute issue autre que l'absence de réseau : le serveur
        // injoignable, sans reprise — un 429 compris, que :capture attend déjà (ADR backend-11,
        // point 4).
        static IEnumerable<IssueDEchange> IssuesSansReprise() =>
            Enum.GetValues(typeof(IssueDEchange)).Cast<IssueDEchange>().Where(issue => issue != IssueDEchange.PasDeReseau);

        [TestCaseSource(nameof(IssuesSansReprise))]
        public void Un_jeton_indisponible_hors_absence_de_reseau_arrete_sur_le_serveur_injoignable(IssueDEchange issue)
        {
            var banc = new Banc(new JetonIndisponible(issue));

            Assert.That(banc.Executer(), Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(banc.Attentes, Is.Empty);
        }

        // Le réseau absent est repris, aux mêmes espacements que le client HTTP, et se voit pendant
        // les reprises : le bandeau de priorité 6 (spec UX §2.1).
        [Test]
        public void Un_jeton_indisponible_faute_de_reseau_est_repris_jusqu_a_ce_que_le_relais_reponde()
        {
            var sansReseau = new JetonIndisponible(IssueDEchange.PasDeReseau);
            var banc = new Banc(sansReseau, sansReseau, new AucuneSession());

            var arret = banc.Executer();

            Assert.That(arret, Is.SameAs(ArretDuDemarrage.Connexion));
            Assert.That(banc.Attentes, Is.EqualTo(new double[] { 1, 2 }));
            Assert.That(banc.ReseauPendantLesAttentes, Is.EqualTo(new[] { true, true }));
            Assert.That(banc.Reprises.ReseauAbsent, Is.False);
            Assert.That(banc.Relais.Forces, Is.EqualTo(new[] { false, false, false }));
        }
    }
}
