using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Arpendo.Client.Flux;
using Arpendo.Domaine.Flux;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Flux
{
    /// <summary>
    /// La logique du flux, indépendante du transport (ADR client-05, prototype 1) : livraison,
    /// connexion morte, reconnexion, 401 (ADR backend-11, « Décision », point 3) et fermeture.
    /// </summary>
    public class FluxSseTests
    {
        const string Url = "https://exemple.test/flux";

        // Un événement complet, d'id 7 et de données « x ».
        const string Evenement7 = "id: 7\ndata: x\n\n";

        sealed class FausseConnexion : IConnexionSse
        {
            Action<byte[], int> recu;
            Action<long> fermee;

            public int Ouvertures { get; private set; }
            public int Fermetures { get; private set; }
            public string Jeton { get; private set; }
            public string DernierId { get; private set; }

            public void Ouvrir(string url, string jeton, string dernierId, Action<byte[], int> recu, Action<long> fermee)
            {
                Ouvertures++;
                Jeton = jeton;
                DernierId = dernierId;
                this.recu = recu;
                this.fermee = fermee;
            }

            public void Fermer() => Fermetures++;

            public void Recevoir(string texte)
            {
                var octets = Encoding.UTF8.GetBytes(texte);
                recu(octets, octets.Length);
            }

            public void Terminer(long code) => fermee(code);
        }

        // Rend un jeton tout de suite, ou garde la demande en attente si Retenir est vrai.
        sealed class FausseSource : ISourceDeJeton
        {
            public List<bool> Demandes { get; } = new List<bool>();
            public bool Retenir { get; set; }
            public TaskCompletionSource<string> EnAttente { get; private set; }

            public Task<string> JetonAcces(bool forcer)
            {
                Demandes.Add(forcer);
                if (!Retenir)
                    return Task.FromResult("jeton" + Demandes.Count);
                EnAttente = new TaskCompletionSource<string>();
                return EnAttente.Task;
            }
        }

        FausseConnexion connexion;
        FausseSource jetons;
        FluxSse flux;
        SynchronizationContext contexte;

        // Sans contexte de synchronisation, la suite d'un jeton rendu plus tard s'exécute dans
        // SetResult, et non à une prochaine image de l'éditeur.
        [SetUp]
        public void Preparer()
        {
            contexte = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            connexion = new FausseConnexion();
            jetons = new FausseSource();
            flux = new FluxSse(Url, connexion, jetons);
        }

        [TearDown]
        public void Restaurer() => SynchronizationContext.SetSynchronizationContext(contexte);

        [Test]
        public void Les_octets_d_un_evenement_levent_EvenementRecu_une_fois()
        {
            var recus = new List<EvenementSse>();
            flux.EvenementRecu += recus.Add;
            flux.Ouvrir();

            connexion.Recevoir(Evenement7);

            Assert.That(recus, Has.Count.EqualTo(1));
            Assert.That(recus[0].Donnees, Is.EqualTo("x"));
            Assert.That(flux.DernierId, Is.EqualTo("7"));
        }

        [Test]
        public void Un_401_rouvre_une_fois_avec_un_jeton_force_puis_un_second_401_refuse_le_flux()
        {
            var refus = 0;
            flux.Refuse += () => refus++;
            flux.Ouvrir();

            connexion.Terminer(401);
            Assert.That(jetons.Demandes, Is.EqualTo(new[] { false, true }));
            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
            Assert.That(connexion.Jeton, Is.EqualTo("jeton2"));

            connexion.Terminer(401);
            flux.Tic(0);
            flux.Tic(60);
            Assert.That(refus, Is.EqualTo(1));
            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
        }

        [Test]
        public void Une_fin_du_flux_rouvre_une_seconde_plus_tard_au_dernier_id()
        {
            var fins = new List<long>();
            flux.Ferme += fins.Add;
            flux.Ouvrir();
            connexion.Recevoir(Evenement7);

            connexion.Terminer(200);
            flux.Tic(10);
            flux.Tic(10.9);
            Assert.That(connexion.Ouvertures, Is.EqualTo(1));
            flux.Tic(11);

            Assert.That(fins, Is.EqualTo(new[] { 200L }));
            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
            Assert.That(connexion.DernierId, Is.EqualTo("7"));
        }

        [Test]
        public void Une_connexion_muette_35_s_est_fermee_puis_rouverte_au_dernier_id()
        {
            var mortes = 0;
            flux.Morte += () => mortes++;
            flux.Ouvrir();
            connexion.Recevoir(Evenement7);

            flux.Tic(100);
            flux.Tic(134.9);
            Assert.That(connexion.Fermetures, Is.EqualTo(0));
            flux.Tic(135);
            Assert.That(connexion.Fermetures, Is.EqualTo(1));
            Assert.That(mortes, Is.EqualTo(1));
            flux.Tic(136);

            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
            Assert.That(connexion.DernierId, Is.EqualTo("7"));
        }

        [Test]
        public void Fermer_ferme_la_connexion_sans_reconnexion()
        {
            flux.Ouvrir();

            flux.Fermer();
            flux.Tic(0);
            flux.Tic(60);

            Assert.That(connexion.Fermetures, Is.EqualTo(1));
            Assert.That(connexion.Ouvertures, Is.EqualTo(1));
        }

        [Test]
        public void Fermer_pendant_l_attente_du_jeton_n_ouvre_rien()
        {
            jetons.Retenir = true;
            flux.Ouvrir();

            flux.Fermer();
            jetons.EnAttente.SetResult("jeton");

            Assert.That(connexion.Ouvertures, Is.EqualTo(0));
        }

        // Les sorties d'une connexion suivies d'une nouvelle : Fermer() — ou un second 401, qui ferme
        // de même — puis Ouvrir(), la fin du flux, la connexion morte, le 401 rejoué. Chaque nouvelle
        // connexion repart d'un lecteur réinitialisé.
        static IEnumerable<TestCaseData> CheminsVersUneNouvelleConnexion()
        {
            yield return Chemin("Fermer_puis_Ouvrir", t =>
            {
                t.flux.Fermer();
                t.flux.Ouvrir();
            });
            yield return Chemin("Une_fin_du_flux", t =>
            {
                t.connexion.Terminer(200);
                t.flux.Tic(0);
                t.flux.Tic(FluxSse.DelaiDeReconnexionS);
            });
            yield return Chemin("Une_connexion_morte", t =>
            {
                t.flux.Tic(0);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS + FluxSse.DelaiDeReconnexionS);
            });
            yield return Chemin("Un_401_rejoue", t => t.connexion.Terminer(401));
        }

        static TestCaseData Chemin(string nom, Action<FluxSseTests> versUneNouvelleConnexion) =>
            new TestCaseData(versUneNouvelleConnexion)
                .SetName("La_connexion_qui_suit_ignore_l_evenement_coupe_apres_" + nom);

        [TestCaseSource(nameof(CheminsVersUneNouvelleConnexion))]
        public void La_connexion_qui_suit_ignore_l_evenement_coupe_de_la_precedente(
            Action<FluxSseTests> versUneNouvelleConnexion)
        {
            var recus = new List<EvenementSse>();
            flux.EvenementRecu += recus.Add;
            flux.Ouvrir();
            connexion.Recevoir("data: a");

            versUneNouvelleConnexion(this);
            connexion.Recevoir("data: b\n\n");

            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
            Assert.That(recus.Select(evenement => evenement.Donnees), Is.EqualTo(new[] { "b" }));
        }
    }
}
