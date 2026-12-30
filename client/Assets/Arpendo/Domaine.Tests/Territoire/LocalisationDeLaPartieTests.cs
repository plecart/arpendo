using System;
using System.Collections.Generic;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Territoire;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Territoire
{
    /// <summary>
    /// Quand le joueur est suivi (issue #228, décision 13), sur une fausse localisation. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03,
    /// décision 2).
    /// </summary>
    public class LocalisationDeLaPartieTests
    {
        const string PremiereSuivie = "demarrer:partie-1:1798365600", SecondeSuivie = "demarrer:partie-2:1798365600";

        // Note chaque demande, dans l'ordre.
        sealed class FausseLocalisation : ILocationProvider
        {
            public event Action<EvenementDeLocalisation> Recu;

            public List<string> Demandes { get; } = new List<string>();

            public void Dire(EvenementDeLocalisation evenement) => Recu?.Invoke(evenement);

            public void Demarrer(string partieId, DateTimeOffset fin) => Demandes.Add($"demarrer:{partieId}:{fin.ToUnixTimeSeconds()}");

            public void Arreter() => Demandes.Add("arreter");

            public void Reessayer() => throw new NotSupportedException();

            public void AccuserLaPerte() => throw new NotSupportedException();
        }

        FausseLocalisation localisation;
        LocalisationDeLaPartie deLaPartie;

        [SetUp]
        public void Preparer()
        {
            localisation = new FausseLocalisation();
            deLaPartie = new LocalisationDeLaPartie(localisation);
        }

        static PartieActive Partie(string id) =>
            new PartieActive(id, "K7MP2Q", new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), 300, 3, "plein");

        // Les demandes que fait un geste.
        string[] Demandes(Action geste)
        {
            localisation.Demandes.Clear();
            geste();
            return localisation.Demandes.ToArray();
        }

        [Test]
        public void Une_partie_trouvee_est_suivie_jusqu_a_sa_fin()
        {
            Assert.That(Demandes(() => deLaPartie.EntrerEnPartie(Partie("partie-1"))), Is.EqualTo(new[] { PremiereSuivie }));
        }

        [Test]
        public void Chaque_retour_au_premier_plan_suit_de_nouveau_la_derniere_partie_trouvee()
        {
            deLaPartie.EntrerEnPartie(Partie("partie-1"));
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(new[] { PremiereSuivie }));
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(new[] { PremiereSuivie }));

            deLaPartie.EntrerEnPartie(Partie("partie-2"));
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(new[] { SecondeSuivie }));
        }

        [Test]
        public void Sans_partie_trouvee_le_retour_au_premier_plan_ne_demande_rien()
        {
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.Empty);
        }

        // Chaque écran où s'arrête la séquence, ce qu'il demande, et si la partie est encore suivie au retour
        // au premier plan.
        static readonly object[] Ecrans =
        {
            new object[] { EcranDeDemarrage.MiseAJour, new string[0], true },
            new object[] { EcranDeDemarrage.ServeurInjoignable, new string[0], true },
            new object[] { EcranDeDemarrage.Connexion, new string[0], false },
            new object[] { EcranDeDemarrage.ChoixDuPseudo, new string[0], true },
            new object[] { EcranDeDemarrage.Accueil, new[] { "arreter" }, false },
        };

        [TestCaseSource(nameof(Ecrans))]
        public void Un_ecran_arrete_la_localisation_et_fait_oublier_la_partie_ou_non(EcranDeDemarrage ecran, string[] demandes, bool encoreSuivie)
        {
            deLaPartie.EntrerEnPartie(Partie("partie-1"));

            Assert.That(Demandes(() => deLaPartie.Arriver(ecran)), Is.EqualTo(demandes));
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(encoreSuivie ? new[] { PremiereSuivie } : new string[0]));
        }

        [Test]
        public void La_table_des_ecrans_les_a_tous()
        {
            Assert.That(Ecrans.Length, Is.EqualTo(Enum.GetValues(typeof(EcranDeDemarrage)).Length));
        }

        // Une capture gardée par le téléphone d'une partie quittée s'arrête aussi.
        [Test]
        public void L_Accueil_arrete_la_localisation_meme_sans_partie_trouvee()
        {
            Assert.That(Demandes(() => deLaPartie.Arriver(EcranDeDemarrage.Accueil)), Is.EqualTo(new[] { "arreter" }));
        }

        [TestCase(RaisonDArret.Fin, false)]
        [TestCase(RaisonDArret.Session, false)]
        [TestCase(RaisonDArret.MiseAJour, true)]
        [TestCase(RaisonDArret.Autorisation, true)]
        public void Un_arret_fait_oublier_la_partie_selon_sa_raison(RaisonDArret raison, bool encoreSuivie)
        {
            deLaPartie.EntrerEnPartie(Partie("partie-1"));

            Assert.That(Demandes(() => localisation.Dire(new LocalisationArretee(raison))), Is.Empty);
            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(encoreSuivie ? new[] { PremiereSuivie } : new string[0]));
        }

        [Test]
        public void Un_autre_evenement_ne_fait_pas_oublier_la_partie()
        {
            deLaPartie.EntrerEnPartie(Partie("partie-1"));
            localisation.Dire(new PositionsPerdues());

            Assert.That(Demandes(deLaPartie.RevenirAuPremierPlan), Is.EqualTo(new[] { PremiereSuivie }));
        }

        [Test]
        public void Une_partie_trouvee_apres_un_oubli_est_suivie()
        {
            deLaPartie.EntrerEnPartie(Partie("partie-1"));
            deLaPartie.Arriver(EcranDeDemarrage.Accueil);

            Assert.That(Demandes(() => deLaPartie.EntrerEnPartie(Partie("partie-2"))), Is.EqualTo(new[] { SecondeSuivie }));
        }
    }
}
