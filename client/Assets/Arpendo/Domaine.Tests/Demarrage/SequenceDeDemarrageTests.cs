using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Demarrage;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// La séquence de démarrage, une table d'étapes (spec UX §2.1 ; cadrage §8.3), sur des étapes
    /// factices. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au
    /// sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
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

        // La mise à jour requise ne se quitte pas : la règle de ControleDeVersion.Reessayer.
        [Test]
        public void Apres_la_mise_a_jour_requise_derouler_ne_relance_rien()
        {
            var journal = new List<string>();
            var sequence = new SequenceDeDemarrage(new EtapeFactice("a", journal, ArretDuDemarrage.MiseAJour, null));

            Derouler(sequence);

            Assert.That(Derouler(sequence), Is.SameAs(ArretDuDemarrage.MiseAJour));
            Assert.That(journal, Is.EqualTo(new[] { "a" }));
        }

        // Un second « Réessayer » pendant le déroulé n'en lance pas un second : la règle de
        // ControleDeVersion.Reessayer pour l'attente.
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
    }
}
