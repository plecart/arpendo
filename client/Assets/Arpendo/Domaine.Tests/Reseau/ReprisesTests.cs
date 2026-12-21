using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>
    /// Les reprises sur réseau absent (cadrage §10.2 ; ADR backend-11, « Décision », point 4), sur
    /// une fausse horloge : l'attente ne fait que noter son délai, et rend une tâche déjà terminée.
    /// Chaque échange se lit d'un mot : <c>sans-reseau</c>, <c>injoignable</c>, <c>delai</c>,
    /// <c>429</c> sans <c>Retry-After</c>, <c>429:5</c> avec, ou un statut, <c>200</c>, <c>500</c>.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ReprisesTests
    {
        static EchangeClasse Echange(string mot)
        {
            switch (mot)
            {
                case "sans-reseau": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false);
                case "injoignable": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: true);
                case "delai": return ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: true, reseauPresent: true);
            }
            var statut = mot.Split(':');
            var retryAfter = statut.Length > 1 ? statut[1] : null;
            return ClassificationDesEchanges.ClasserLaReponse(int.Parse(statut[0]), retryAfter, Encoding.UTF8.GetBytes("{}"));
        }

        // L'horloge et le serveur : les délais attendus, l'état du réseau à chaque attente, et les
        // échanges qui restent à rendre.
        sealed class Banc
        {
            readonly Queue<EchangeClasse> echanges;

            public Banc(params string[] mots)
            {
                echanges = new Queue<EchangeClasse>(mots.Select(Echange));
                Reprises = new Reprises(Attendre);
                Reprises.ReseauAbsentChange += () => Changements.Add(Reprises.ReseauAbsent);
            }

            public Reprises Reprises { get; }

            public List<double> Attentes { get; } = new List<double>();

            public List<bool> ReseauPendantLesAttentes { get; } = new List<bool>();

            public List<bool> Changements { get; } = new List<bool>();

            public int Tentatives { get; private set; }

            Task Attendre(TimeSpan delai)
            {
                Attentes.Add(delai.TotalSeconds);
                ReseauPendantLesAttentes.Add(Reprises.ReseauAbsent);
                return Task.CompletedTask;
            }

            public Task<EchangeClasse> Tenter()
            {
                Tentatives++;
                return Task.FromResult(echanges.Dequeue());
            }

            public EchangeClasse Mener()
            {
                var mene = Reprises.Mener(Tenter, echange => echange);
                Assert.That(mene.IsCompleted, Is.True);
                return mene.Result;
            }
        }

        // Un espacement de 1 s, doublé à chaque coupure consécutive, plafonné à 30 s.
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 4)]
        [TestCase(4, 8)]
        [TestCase(5, 16)]
        [TestCase(6, 30)]
        [TestCase(7, 30)]
        [TestCase(int.MaxValue, 30)]
        public void L_espacement_double_a_chaque_coupure_jusqu_au_plafond(int coupures, int secondes)
        {
            Assert.That(Reprises.Espacement(coupures), Is.EqualTo(TimeSpan.FromSeconds(secondes)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Un_espacement_suit_au_moins_une_coupure(int coupures)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Reprises.Espacement(coupures));
        }

        [Test]
        public void L_horloge_est_exigee()
        {
            Assert.Throws<ArgumentNullException>(() => new Reprises(null));
        }

        // Toute issue autre que l'absence de réseau et le 429 est rendue sans reprise : le serveur
        // injoignable ne boucle pas (décision 4 de #188).
        [TestCase("200")]
        [TestCase("injoignable")]
        [TestCase("delai")]
        [TestCase("500")]
        [TestCase("401")]
        [TestCase("426")]
        public void Une_tentative_qui_passe_est_rendue_sans_attente(string mot)
        {
            var banc = new Banc(mot);

            var echange = banc.Mener();

            Assert.That(echange.Issue, Is.EqualTo(Echange(mot).Issue));
            Assert.That(banc.Tentatives, Is.EqualTo(1));
            Assert.That(banc.Attentes, Is.Empty);
        }

        // Les délais attendus, dans l'ordre, avant que la dernière tentative passe. Le 429 attend
        // son Retry-After sans compter de coupure : l'espacement suivant est celui qu'il aurait été
        // sans lui. Sans Retry-After, il est une coupure.
        [TestCase(new[] { "sans-reseau", "200" }, new double[] { 1 })]
        [TestCase(new[] { "sans-reseau", "sans-reseau", "sans-reseau", "sans-reseau", "sans-reseau", "sans-reseau", "sans-reseau", "200" }, new double[] { 1, 2, 4, 8, 16, 30, 30 })]
        [TestCase(new[] { "429:5", "200" }, new double[] { 5 })]
        [TestCase(new[] { "429:0", "200" }, new double[] { 0 })]
        [TestCase(new[] { "sans-reseau", "429:5", "sans-reseau", "200" }, new double[] { 1, 5, 2 })]
        [TestCase(new[] { "sans-reseau", "429:5", "429:7", "sans-reseau", "sans-reseau", "200" }, new double[] { 1, 5, 7, 2, 4 })]
        [TestCase(new[] { "429", "429", "200" }, new double[] { 1, 2 })]
        [TestCase(new[] { "sans-reseau", "429", "sans-reseau", "injoignable" }, new double[] { 1, 2, 4 })]
        public void Les_reprises_attendent_leur_espacement_puis_rendent_la_tentative_qui_passe(string[] mots, double[] attentes)
        {
            var banc = new Banc(mots);

            var echange = banc.Mener();

            Assert.That(echange.Issue, Is.EqualTo(Echange(mots.Last()).Issue));
            Assert.That(banc.Attentes, Is.EqualTo(attentes));
            Assert.That(banc.Tentatives, Is.EqualTo(mots.Length));
        }

        // Le compte des coupures appartient à une seule reprise : la suivante repart de 1 s.
        [Test]
        public void Chaque_reprise_repart_du_premier_espacement()
        {
            var banc = new Banc("sans-reseau", "sans-reseau", "200", "sans-reseau", "200");

            banc.Mener();
            banc.Mener();

            Assert.That(banc.Attentes, Is.EqualTo(new double[] { 1, 2, 1 }));
        }

        // Le réseau absent se voit pendant les attentes qui le suivent, jamais pendant celle d'un
        // 429, et plus dès qu'une tentative passe ; le changement est signalé une fois par bascule.
        [Test]
        public void Le_reseau_absent_est_observable_pendant_les_reprises_et_jusqu_a_ce_qu_une_tentative_passe()
        {
            var banc = new Banc("sans-reseau", "sans-reseau", "429:3", "sans-reseau", "200");

            banc.Mener();

            Assert.That(banc.ReseauPendantLesAttentes, Is.EqualTo(new[] { true, true, false, true }));
            Assert.That(banc.Reprises.ReseauAbsent, Is.False);
            Assert.That(banc.Changements, Is.EqualTo(new[] { true, false, true, false }));
        }

        [Test]
        public void Sans_coupure_aucun_changement_n_est_signale()
        {
            var banc = new Banc("200", "injoignable");

            banc.Mener();
            banc.Mener();

            Assert.That(banc.Changements, Is.Empty);
        }

        // Une réponse que l'appelant ne lit pas comme un échange — un jeton du relais — passe : elle
        // est rendue sans attente, et le réseau n'est plus absent.
        [Test]
        public void Une_reponse_sans_echange_est_rendue_et_le_reseau_n_est_plus_absent()
        {
            var banc = new Banc();
            var reponses = new Queue<string>(new[] { "absent", "jeton" });

            var mene = banc.Reprises.Mener(
                () => Task.FromResult(reponses.Dequeue()),
                reponse => reponse == "absent" ? Echange("sans-reseau") : null);

            Assert.That(mene.Result, Is.EqualTo("jeton"));
            Assert.That(banc.Attentes, Is.EqualTo(new double[] { 1 }));
            Assert.That(banc.Changements, Is.EqualTo(new[] { true, false }));
        }
    }
}
