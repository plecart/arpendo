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

        // Rend un jeton tout de suite, échoue si Echouer est vrai, ou garde la demande en attente si
        // Retenir est vrai.
        sealed class FausseSource : ISourceDeJeton
        {
            public List<bool> Demandes { get; } = new List<bool>();
            public bool Echouer { get; set; }
            public bool Retenir { get; set; }
            public TaskCompletionSource<string> EnAttente { get; private set; }

            public Task<string> JetonAcces(bool forcer)
            {
                Demandes.Add(forcer);
                if (Echouer)
                    return Task.FromException<string>(new InvalidOperationException());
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

        // L'heure passée à flux.Tic par Avancer, en secondes.
        double horloge;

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
            horloge = 0;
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

        // Les chemins d'un premier 401, dont le jeton forcé reste en attente, jusqu'à la requête
        // suivante : le jeton forcé obtenu, en échec puis la reconnexion, Fermer() pendant son
        // attente puis Ouvrir(), la requête rejouée terminée sur une erreur réseau, ou morte. Les
        // demandes de jeton et les refus sont comptés après un 401 de cette requête.
        static IEnumerable<TestCaseData> CheminsApresUnPremier401()
        {
            yield return Apres401("Le_jeton_force_obtenu", t => t.jetons.EnAttente.SetResult("force"),
                2, new[] { false, true }, 1);
            yield return Apres401("Le_jeton_force_en_echec_puis_la_reconnexion", t =>
            {
                t.jetons.Retenir = false;
                t.jetons.EnAttente.SetException(new InvalidOperationException());
                t.flux.Tic(0);
                t.flux.Tic(60);
            }, 2, new[] { false, true, true }, 1);
            yield return Apres401("Fermer_pendant_l_attente_du_jeton_force_puis_Ouvrir", t =>
            {
                t.flux.Fermer();
                t.jetons.Retenir = false;
                t.flux.Ouvrir();
            }, 2, new[] { false, true, true }, 1);
            yield return Apres401("La_requete_rejouee_terminee_sur_une_erreur_reseau", t =>
            {
                t.jetons.Retenir = false;
                t.jetons.EnAttente.SetResult("force");
                t.connexion.Terminer(0);
                t.flux.Tic(0);
                t.flux.Tic(60);
            }, 3, new[] { false, true, false, true }, 0);
            yield return Apres401("La_requete_rejouee_morte", t =>
            {
                t.jetons.Retenir = false;
                t.jetons.EnAttente.SetResult("force");
                t.flux.Tic(0);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS + 60);
            }, 3, new[] { false, true, false, true }, 0);
        }

        static TestCaseData Apres401(string nom, Action<FluxSseTests> versLaRequeteSuivante, int ouvertures,
            bool[] demandes, int refus) =>
            new TestCaseData(versLaRequeteSuivante, ouvertures, demandes, refus)
                .SetName("Seul_un_401_sur_un_jeton_force_refuse_le_flux_apres_" + nom);

        [TestCaseSource(nameof(CheminsApresUnPremier401))]
        public void Seul_un_401_sur_un_jeton_force_refuse_le_flux(
            Action<FluxSseTests> versLaRequeteSuivante, int ouvertures, bool[] demandes, int refus)
        {
            var refuses = 0;
            flux.Refuse += () => refuses++;
            flux.Ouvrir();
            jetons.Retenir = true;
            connexion.Terminer(401);

            versLaRequeteSuivante(this);
            Assert.That(connexion.Ouvertures, Is.EqualTo(ouvertures));
            connexion.Terminer(401);

            Assert.That(jetons.Demandes, Is.EqualTo(demandes));
            Assert.That(refuses, Is.EqualTo(refus));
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

        void Avancer(double secondes)
        {
            horloge += secondes;
            flux.Tic(horloge);
        }

        // L'attente, en secondes, entre la fin qui vient d'avoir lieu et la demande de jeton qui
        // rouvre, mesurée à la demi-seconde.
        double Attente()
        {
            var demandes = jetons.Demandes.Count;
            var debut = horloge;
            Avancer(0);
            while (jetons.Demandes.Count == demandes && horloge - debut < 2 * FluxSse.DelaiDeReconnexionMaxS)
                Avancer(0.5);
            return horloge - debut;
        }

        // Chaque fin qui programme une réouverture sans octet reçu : la fin d'une réponse 200
        // vide, une erreur réseau, un autre code que 401, une connexion morte, un jeton manqué —
        // non forcé, ou forcé : la même suite de Demander.
        static IEnumerable<TestCaseData> FinsSansOctet()
        {
            yield return Fin("Une_reponse_200_vide", t => t.connexion.Terminer(200));
            yield return Fin("Une_erreur_reseau", t => t.connexion.Terminer(0));
            yield return Fin("Un_503", t => t.connexion.Terminer(503));
            yield return Fin("Une_connexion_morte", t =>
            {
                t.Avancer(0);
                t.Avancer(FluxSse.DelaiDeConnexionMorteS);
            });
            yield return Fin("Un_jeton_manque", _ => { }, t => t.jetons.Echouer = true);
        }

        static TestCaseData Fin(string nom, Action<FluxSseTests> finir, Action<FluxSseTests> preparer = null) =>
            new TestCaseData(preparer ?? (_ => { }), finir)
                .SetName("L_attente_double_a_chaque_fin_de_suite_jusqu_a_30_s_" + nom);

        [TestCaseSource(nameof(FinsSansOctet))]
        public void L_attente_double_a_chaque_fin_de_suite_jusqu_a_30_s(
            Action<FluxSseTests> preparer, Action<FluxSseTests> finir)
        {
            preparer(this);
            flux.Ouvrir();

            var attentes = new List<double>();
            for (var i = 0; i < 7; i++)
            {
                finir(this);
                attentes.Add(Attente());
            }

            Assert.That(attentes, Is.EqualTo(new double[] { 1, 2, 4, 8, 16, 30, 30 }));
        }

        // Ce qui remet l'attente à une seconde après deux fins de suite : le premier octet d'une
        // réponse 200, ou Fermer() puis Ouvrir(), qui rouvre sans attendre.
        static IEnumerable<TestCaseData> RemisesAUneSeconde()
        {
            yield return Remise("Le_premier_octet_d_une_reponse_200", t =>
            {
                t.connexion.Recevoir(": battement\n");
                t.connexion.Terminer(200);
            });
            yield return Remise("Fermer_puis_Ouvrir", t =>
            {
                t.flux.Fermer();
                t.flux.Ouvrir();
                t.connexion.Terminer(0);
            });
        }

        static TestCaseData Remise(string nom, Action<FluxSseTests> remettre) =>
            new TestCaseData(remettre).SetName("L_attente_repart_d_une_seconde_apres_" + nom);

        [TestCaseSource(nameof(RemisesAUneSeconde))]
        public void L_attente_repart_d_une_seconde(Action<FluxSseTests> remettre)
        {
            flux.Ouvrir();
            connexion.Terminer(0);
            Attente();
            connexion.Terminer(0);
            Assert.That(Attente(), Is.EqualTo(2));

            remettre(this);

            Assert.That(Attente(), Is.EqualTo(1));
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
                t.flux.Tic(FluxSse.DelaiDeReconnexionMinS);
            });
            yield return Chemin("Une_connexion_morte", t =>
            {
                t.flux.Tic(0);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS + FluxSse.DelaiDeReconnexionMinS);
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

        // Les levées d'un morceau, interrompues ou non : l'abonné d'EvenementRecu — au milieu du
        // morceau, sur son dernier événement, ou avant un id sans données — ou de Battement, levé
        // avant les événements, ferme le flux, puis le rouvre après la levée ou dans l'abonné. Un
        // événement « 5 » a été livré avant le morceau.
        static IEnumerable<TestCaseData> LeveesDUnMorceau()
        {
            const string SeptPuisHuit = Evenement7 + "id: 8\ndata: y\n\n";
            const string SixPuisSept = "id: 6\ndata: w\n\n" + Evenement7;
            const string SeptPuisIdSansDonnees = Evenement7 + "id: 9\n\n";
            const string BattementPuisSept = ": battement\n" + Evenement7;
            const string Battement = nameof(FluxSse.Battement);
            yield return Levee("Fermer_au_milieu_du_morceau", "x", false, SeptPuisHuit, "7");
            yield return Levee("Fermer_et_Ouvrir_au_milieu_du_morceau", "x", true, SeptPuisHuit, "7");
            yield return Levee("Fermer_sur_le_dernier_evenement", "x", false, SixPuisSept, "7");
            yield return Levee("Fermer_et_Ouvrir_sur_le_dernier_evenement", "x", true, SixPuisSept, "7");
            yield return Levee("Fermer_avant_un_id_sans_donnees", "x", false, SeptPuisIdSansDonnees, "7");
            yield return Levee("Fermer_sur_un_battement", Battement, false, BattementPuisSept, "5");
            yield return Levee("Fermer_et_Ouvrir_sur_un_battement", Battement, true, BattementPuisSept, "5");
            yield return Levee("Le_morceau_livre_en_entier", null, false, SeptPuisIdSansDonnees, "9");
        }

        static TestCaseData Levee(string nom, string fermePar, bool rouvreDansLAbonne, string morceau, string attendu) =>
            new TestCaseData(fermePar, rouvreDansLAbonne, morceau, attendu)
                .SetName("La_reouverture_reprend_au_dernier_evenement_leve_" + nom);

        [TestCaseSource(nameof(LeveesDUnMorceau))]
        public void La_reouverture_reprend_au_dernier_evenement_leve(
            string fermePar, bool rouvreDansLAbonne, string morceau, string attendu)
        {
            void Lever(string nom)
            {
                if (nom != fermePar)
                    return;
                fermePar = null;
                flux.Fermer();
                if (rouvreDansLAbonne)
                    flux.Ouvrir();
            }

            flux.EvenementRecu += evenement => Lever(evenement.Donnees);
            flux.Battement += () => Lever(nameof(FluxSse.Battement));
            flux.Ouvrir();
            connexion.Recevoir("id: 5\ndata: a\n\n");

            connexion.Recevoir(morceau);
            if (!rouvreDansLAbonne)
            {
                flux.Fermer();
                flux.Ouvrir();
            }

            Assert.That(connexion.Ouvertures, Is.EqualTo(2));
            Assert.That(connexion.DernierId, Is.EqualTo(attendu));
            Assert.That(flux.DernierId, Is.EqualTo(attendu));
        }

        // Chaque événement du flux — Ferme sous ses deux suites, reconnexion et rejeu du 401 —,
        // provoqué de sorte que le flux ait encore à lever ou à rouvrir après lui. Le test qui suit
        // la table vérifie qu'aucun événement public n'y manque.
        static IEnumerable<TestCaseData> EvenementsDuFlux()
        {
            yield return Provocation("EvenementRecu", nameof(FluxSse.EvenementRecu),
                t => t.connexion.Recevoir(Evenement7 + "data: y\n\n"));
            yield return Provocation("Battement", nameof(FluxSse.Battement),
                t => t.connexion.Recevoir(": battement\n" + Evenement7));
            yield return Provocation("Ferme_sur_une_fin_du_flux", nameof(FluxSse.Ferme),
                t => t.connexion.Terminer(200));
            yield return Provocation("Ferme_sur_un_401", nameof(FluxSse.Ferme),
                t => t.connexion.Terminer(401));
            yield return Provocation("Morte", nameof(FluxSse.Morte), t =>
            {
                t.flux.Tic(0);
                t.flux.Tic(FluxSse.DelaiDeConnexionMorteS);
            });
            yield return Provocation("Refuse", nameof(FluxSse.Refuse), t =>
            {
                t.connexion.Terminer(401);
                t.connexion.Terminer(401);
            });
        }

        static TestCaseData Provocation(string nom, string evenement, Action<FluxSseTests> provoquer) =>
            new TestCaseData(evenement, provoquer)
                .SetName("Fermer_depuis_un_abonne_de_" + nom + "_arrete_le_flux");

        [Test]
        public void Chaque_evenement_du_flux_a_sa_provocation()
        {
            var provoques = EvenementsDuFlux().Select(cas => (string)cas.Arguments[0]).Distinct();

            Assert.That(provoques, Is.EquivalentTo(typeof(FluxSse).GetEvents().Select(e => e.Name)));
        }

        [TestCaseSource(nameof(EvenementsDuFlux))]
        public void Fermer_depuis_un_abonne_arrete_le_flux(string evenement, Action<FluxSseTests> provoquer)
        {
            var leves = new List<string>();
            var ouverturesAuFermer = -1;
            void Noter(string nom)
            {
                leves.Add(nom);
                if (nom != evenement || ouverturesAuFermer >= 0)
                    return;
                flux.Fermer();
                ouverturesAuFermer = connexion.Ouvertures;
            }

            flux.EvenementRecu += _ => Noter(nameof(FluxSse.EvenementRecu));
            flux.Battement += () => Noter(nameof(FluxSse.Battement));
            flux.Ferme += _ => Noter(nameof(FluxSse.Ferme));
            flux.Morte += () => Noter(nameof(FluxSse.Morte));
            flux.Refuse += () => Noter(nameof(FluxSse.Refuse));
            flux.Ouvrir();

            provoquer(this);
            flux.Tic(100);
            flux.Tic(200);

            Assert.That(leves.Skip(leves.IndexOf(evenement) + 1), Is.Empty);
            Assert.That(connexion.Ouvertures, Is.EqualTo(ouverturesAuFermer));
        }
    }
}
