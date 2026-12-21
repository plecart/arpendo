using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>
    /// Le client HTTP unique du processus, sur un faux serveur et une fausse horloge (story 21 ;
    /// ADR backend-11, « Décision », points 3 et 4) : l'en-tête <c>X-Client-Build</c>, la tentative
    /// de 10 s, les reprises sur réseau absent seulement, et la 426 définitive. Les échanges se lisent
    /// d'un mot (<see cref="Echanges.De"/>). Ce fichier tourne par <c>dotnet test</c> et en
    /// EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ClientHttpTests
    {
        const long Build = 42;

        // Une tentative reçue par le faux serveur.
        sealed class Tentative
        {
            public string Url;
            public Dictionary<string, string> Entetes;
            public int DelaiSecondes;
        }

        sealed class FauxServeur : ITentativeHttp
        {
            readonly Queue<EchangeHttp> echanges;

            public FauxServeur(params string[] mots)
            {
                echanges = new Queue<EchangeHttp>(mots.Select(mot => new EchangeHttp(Echanges.De(mot), new byte[] { 1 })));
            }

            public List<Tentative> Tentatives { get; } = new List<Tentative>();

            public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes)
            {
                Tentatives.Add(new Tentative { Url = url, Entetes = entetes.ToDictionary(e => e.Key, e => e.Value), DelaiSecondes = delaiSecondes });
                return Task.FromResult(echanges.Dequeue());
            }
        }

        // Le client, et les délais attendus par sa fausse horloge.
        sealed class Banc
        {
            public Banc(params string[] mots)
            {
                Serveur = new FauxServeur(mots);
                Reprises = new Reprises(delai =>
                {
                    Attentes.Add(delai.TotalSeconds);
                    PendantLAttente?.Invoke();
                    return Task.CompletedTask;
                });
                Client = new ClientHttp(Serveur, Reprises, Build);
                Client.MiseAJourRequiseConstatee += () => Constats++;
            }

            public FauxServeur Serveur { get; }

            public Reprises Reprises { get; }

            public ClientHttp Client { get; }

            public List<double> Attentes { get; } = new List<double>();

            public Action PendantLAttente { get; set; }

            public int Constats { get; private set; }

            public EchangeHttp Obtenir(string url = "https://api/version", IReadOnlyDictionary<string, string> entetes = null)
            {
                var obtenu = Client.Obtenir(url, entetes);
                Assert.That(obtenu.IsCompleted, Is.True);
                return obtenu.Result;
            }
        }

        // ─── La requête ─────────────────────────────────────────────────────────────────────────

        [Test]
        public void Chaque_tentative_porte_l_url_le_numero_de_build_et_le_delai_de_10_s()
        {
            var banc = new Banc("sans-reseau", "200");

            banc.Obtenir("https://api/v1/compte");

            Assert.That(banc.Serveur.Tentatives.Select(t => t.Url), Is.EqualTo(new[] { "https://api/v1/compte", "https://api/v1/compte" }));
            Assert.That(banc.Serveur.Tentatives.Select(t => t.Entetes["X-Client-Build"]), Is.EqualTo(new[] { "42", "42" }));
            Assert.That(banc.Serveur.Tentatives.Select(t => t.DelaiSecondes), Is.EqualTo(new[] { 10, 10 }));
        }

        [Test]
        public void Les_en_tetes_de_l_appelant_sont_portes_sans_etre_modifies()
        {
            var banc = new Banc("200");
            var entetes = new Dictionary<string, string> { ["Authorization"] = "Bearer jeton", ["Accept"] = "application/json" };

            banc.Obtenir(entetes: entetes);

            Assert.That(banc.Serveur.Tentatives.Single().Entetes, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer jeton",
                ["Accept"] = "application/json",
                ["X-Client-Build"] = "42",
            }));
            Assert.That(entetes.Keys, Is.EquivalentTo(new[] { "Authorization", "Accept" }));
        }

        // Le nom d'un en-tête ne tient pas compte de la casse (RFC 9110, §5.1) : celui de l'appelant,
        // en toute casse, laisse la place au numéro de build du processus, qui n'est porté qu'une fois.
        [TestCase("X-Client-Build")]
        [TestCase("x-client-build")]
        public void Le_numero_de_build_du_processus_remplace_celui_de_l_appelant(string nom)
        {
            var banc = new Banc("200");

            banc.Obtenir(entetes: new Dictionary<string, string> { [nom] = "1" });

            Assert.That(banc.Serveur.Tentatives.Single().Entetes, Is.EquivalentTo(new Dictionary<string, string> { ["X-Client-Build"] = "42" }));
        }

        // ─── Les reprises ───────────────────────────────────────────────────────────────────────

        // « Réseau absent » est repris jusqu'à ce qu'une tentative passe ; « serveur injoignable »
        // — injoignable, délai dépassé, 5xx — est rendu dès la première tentative (décision 4 de
        // #188). Le 429 attend son Retry-After.
        [TestCase(new[] { "sans-reseau", "sans-reseau", "200" }, IssueDEchange.Succes, new double[] { 1, 2 })]
        [TestCase(new[] { "sans-reseau", "injoignable" }, IssueDEchange.ServeurInjoignable, new double[] { 1 })]
        [TestCase(new[] { "injoignable" }, IssueDEchange.ServeurInjoignable, new double[0])]
        [TestCase(new[] { "delai" }, IssueDEchange.DelaiDepasse, new double[0])]
        [TestCase(new[] { "500" }, IssueDEchange.ErreurServeur, new double[0])]
        [TestCase(new[] { "429:3", "200" }, IssueDEchange.Succes, new double[] { 3 })]
        public void Seul_le_reseau_absent_et_le_429_sont_repris(string[] mots, IssueDEchange issue, double[] attentes)
        {
            var banc = new Banc(mots);

            var echange = banc.Obtenir();

            Assert.That(echange.Echange.Issue, Is.EqualTo(issue));
            Assert.That(banc.Attentes, Is.EqualTo(attentes));
            Assert.That(banc.Serveur.Tentatives.Count, Is.EqualTo(mots.Length));
        }

        [Test]
        public void Le_reseau_absent_est_observable_pendant_les_reprises()
        {
            var banc = new Banc("sans-reseau", "200");
            var pendant = new List<bool>();
            banc.PendantLAttente = () => pendant.Add(banc.Reprises.ReseauAbsent);

            banc.Obtenir();

            Assert.That(pendant, Is.EqualTo(new[] { true }));
            Assert.That(banc.Reprises.ReseauAbsent, Is.False);
        }

        [Test]
        public void Le_corps_de_la_tentative_qui_passe_est_rendu()
        {
            var banc = new Banc("200");

            Assert.That(banc.Obtenir().Corps, Is.EqualTo(new byte[] { 1 }));
        }

        // ─── La mise à jour requise ─────────────────────────────────────────────────────────────

        [Test]
        public void Une_426_est_rendue_et_rend_la_mise_a_jour_requise_observable_une_fois()
        {
            var banc = new Banc("426");

            var echange = banc.Obtenir();

            Assert.That(echange.Echange.Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
            Assert.That(banc.Client.MiseAJourRequise, Is.True);
            Assert.That(banc.Constats, Is.EqualTo(1));
        }

        // Critère de #188 : après une 426, de quelque route que ce soit, aucune autre route n'est
        // appelée ; le constat n'est pas signalé deux fois.
        [Test]
        public void Apres_une_426_aucune_route_n_est_plus_appelee()
        {
            var banc = new Banc("426");
            banc.Obtenir("https://api/v1/compte");

            var suivant = banc.Obtenir("https://api/version");

            Assert.That(suivant.Echange.Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
            Assert.That(suivant.Corps, Is.Null);
            Assert.That(banc.Serveur.Tentatives.Select(t => t.Url), Is.EqualTo(new[] { "https://api/v1/compte" }));
            Assert.That(banc.Constats, Is.EqualTo(1));
        }

        // Une requête qui attend sa reprise ne repart pas si une autre a reçu la 426 entre-temps.
        [Test]
        public void Une_426_recue_pendant_une_reprise_arrete_cette_reprise()
        {
            var banc = new Banc("sans-reseau", "426");
            banc.PendantLAttente = () =>
            {
                banc.PendantLAttente = null;
                banc.Obtenir("https://api/v1/compte");
            };

            var repris = banc.Obtenir("https://api/version");

            Assert.That(repris.Echange.Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
            Assert.That(banc.Serveur.Tentatives.Select(t => t.Url), Is.EqualTo(new[] { "https://api/version", "https://api/v1/compte" }));
        }

        // Un serveur qui retient ses réponses : deux requêtes partent avant qu'aucune ne revienne.
        sealed class ServeurRetenu : ITentativeHttp
        {
            public List<TaskCompletionSource<EchangeHttp>> EnVol { get; } = new List<TaskCompletionSource<EchangeHttp>>();

            public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes)
            {
                var reponse = new TaskCompletionSource<EchangeHttp>();
                EnVol.Add(reponse);
                return reponse.Task;
            }
        }

        [Test]
        public void Deux_426_en_vol_ne_signalent_la_mise_a_jour_requise_qu_une_fois()
        {
            var serveur = new ServeurRetenu();
            var client = new ClientHttp(serveur, new Reprises(_ => Task.CompletedTask), Build);
            var constats = 0;
            client.MiseAJourRequiseConstatee += () => constats++;
            var premiere = client.Obtenir("https://api/version");
            var seconde = client.Obtenir("https://api/v1/compte");

            foreach (var reponse in serveur.EnVol)
                reponse.SetResult(new EchangeHttp(Echanges.De("426"), null));

            Assert.That(premiere.IsCompleted && seconde.IsCompleted, Is.True);
            Assert.That(constats, Is.EqualTo(1));
        }

        [Test]
        public void Sans_426_la_mise_a_jour_n_est_pas_requise()
        {
            var banc = new Banc("200", "500");

            banc.Obtenir();
            banc.Obtenir();

            Assert.That(banc.Client.MiseAJourRequise, Is.False);
            Assert.That(banc.Constats, Is.EqualTo(0));
        }

        // ─── La construction ────────────────────────────────────────────────────────────────────

        // La numérotation des builds commence à 1 : sous 1, le serveur rendrait 400 build_invalide à
        // chaque requête (api/src/arpendo_api/core/version.py).
        [TestCase(0)]
        [TestCase(-1)]
        public void Un_numero_de_build_sous_1_est_refuse(long numero)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClientHttp(new FauxServeur(), new Reprises(_ => Task.CompletedTask), numero));
        }

        [Test]
        public void La_tentative_et_les_reprises_sont_exigees()
        {
            Assert.Throws<ArgumentNullException>(() => new ClientHttp(null, new Reprises(_ => Task.CompletedTask), Build));
            Assert.Throws<ArgumentNullException>(() => new ClientHttp(new FauxServeur(), null, Build));
        }
    }
}
