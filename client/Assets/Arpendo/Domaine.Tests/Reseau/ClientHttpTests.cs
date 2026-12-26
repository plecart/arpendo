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
    /// de 10 s, les reprises d'un <c>GET</c> sur réseau absent et sur un 429 à court délai, la tentative
    /// unique d'un <c>PUT</c>, d'un <c>POST</c> et d'un <c>GET</c> sans reprise, et la 426 définitive. Les échanges
    /// se lisent d'un mot (<see cref="Echanges.De"/>). Ce fichier tourne par <c>dotnet test</c> et en
    /// EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ClientHttpTests
    {
        const long Build = 42;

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

            public EchangeHttp Obtenir(string url = "https://api/version", IReadOnlyDictionary<string, string> entetes = null) =>
                Fini(Client.Obtenir(url, entetes));

            public EchangeHttp Envoyer(string methode, string url = "https://api/v1/partie", byte[] corps = null, IReadOnlyDictionary<string, string> entetes = null) =>
                Fini(Client.Envoyer(methode, url, corps ?? new byte[] { 2 }, entetes));

            // Une requête du client par son nom : GET, « GET sans reprise », PUT ou POST.
            public EchangeHttp Demander(string requete) => requete switch
            {
                "GET" => Obtenir(),
                "GET sans reprise" => Fini(Client.Obtenir("https://api/v1/invitation", avecReprises: false)),
                _ => Envoyer(requete),
            };

            static EchangeHttp Fini(Task<EchangeHttp> requete)
            {
                Assert.That(requete.IsCompleted, Is.True);
                return requete.Result;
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

        [TestCase("PUT")]
        [TestCase("POST")]
        public void Un_envoi_porte_la_methode_l_url_le_corps_le_type_JSON_le_numero_de_build_et_le_delai_de_10_s(string methode)
        {
            var banc = new Banc("200");
            var corps = new byte[] { 3, 4 };

            banc.Envoyer(methode, "https://api/v1/compte/pseudo", corps, new Dictionary<string, string> { ["Authorization"] = "Bearer jeton" });

            var tentative = banc.Serveur.Tentatives.Single();
            Assert.That(tentative.Methode, Is.EqualTo(methode));
            Assert.That(tentative.Url, Is.EqualTo("https://api/v1/compte/pseudo"));
            Assert.That(tentative.Corps, Is.EqualTo(corps));
            Assert.That(tentative.Entetes, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer jeton",
                ["Content-Type"] = "application/json",
                ["X-Client-Build"] = "42",
            }));
            Assert.That(tentative.DelaiSecondes, Is.EqualTo(10));
        }

        // Sans tenir compte de la casse du nom, comme pour le numéro de build.
        [TestCase("Content-Type")]
        [TestCase("content-type")]
        public void Le_type_JSON_d_un_envoi_remplace_celui_de_l_appelant(string nom)
        {
            var banc = new Banc("200");

            banc.Envoyer("PUT", entetes: new Dictionary<string, string> { [nom] = "text/plain" });

            Assert.That(banc.Serveur.Tentatives.Single().Entetes.Values, Is.EquivalentTo(new[] { "application/json", "42" }));
        }

        // ─── Les reprises ───────────────────────────────────────────────────────────────────────

        // « Réseau absent » est repris jusqu'à ce qu'une tentative passe ; « serveur injoignable »
        // — injoignable, délai dépassé, 5xx — est rendu dès la première tentative (décision 4 de
        // #188). Un 429 à court délai attend son Retry-After ; ses limites sont dans ReprisesTests.
        [TestCase(new[] { "sans-reseau", "sans-reseau", "200" }, IssueDEchange.Succes, new double[] { 1, 2 })]
        [TestCase(new[] { "sans-reseau", "injoignable" }, IssueDEchange.ServeurInjoignable, new double[] { 1 })]
        [TestCase(new[] { "injoignable" }, IssueDEchange.ServeurInjoignable, new double[0])]
        [TestCase(new[] { "delai" }, IssueDEchange.DelaiDepasse, new double[0])]
        [TestCase(new[] { "500" }, IssueDEchange.ErreurServeur, new double[0])]
        [TestCase(new[] { "429:3", "200" }, IssueDEchange.Succes, new double[] { 3 })]
        [TestCase(new[] { "429:11" }, IssueDEchange.TropDeRequetes, new double[0])]
        public void Seuls_le_reseau_absent_et_un_429_a_court_delai_sont_repris(string[] mots, IssueDEchange issue, double[] attentes)
        {
            var banc = new Banc(mots);

            var echange = banc.Obtenir();

            Assert.That(echange.Echange.Issue, Is.EqualTo(issue));
            Assert.That(banc.Attentes, Is.EqualTo(attentes));
            Assert.That(banc.Serveur.Tentatives.Count, Is.EqualTo(mots.Length));
        }

        // Une écriture irréversible ne repart pas d'elle-même (décision 4 de #189), et la vérification
        // d'un code échoue hors ligne au lieu d'attendre le réseau (spec UX §5.2) : chaque mot que
        // reprendrait un GET, et les autres pannes, rendus dès la première tentative.
        [Test]
        public void Un_envoi_et_un_GET_sans_reprise_rendent_leur_premiere_tentative(
            [Values("PUT", "POST", "GET sans reprise")] string requete,
            [Values("sans-reseau", "429:3", "429:11", "500", "injoignable", "delai")] string mot)
        {
            var banc = new Banc(mot, "200");
            var bascules = 0;
            banc.Reprises.ReseauAbsentChange += () => bascules++;

            var echange = banc.Demander(requete);

            Assert.That(echange.Echange.Issue, Is.EqualTo(Echanges.De(mot).Issue));
            Assert.That(banc.Serveur.Tentatives.Count, Is.EqualTo(1));
            Assert.That(banc.Attentes, Is.Empty);
            Assert.That(bascules, Is.EqualTo(0));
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

        // La 426 vaut pour le processus : celle d'une requête arrête toutes les autres.
        [Test]
        public void Une_426_arrete_aussi_toute_autre_requete(
            [Values("GET", "GET sans reprise", "PUT", "POST")] string refusee,
            [Values("GET", "GET sans reprise", "PUT", "POST")] string suivante)
        {
            var banc = new Banc("426");

            var refus = banc.Demander(refusee);
            var suivant = banc.Demander(suivante);

            Assert.That(refus.Echange.Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
            Assert.That(suivant.Echange.Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
            Assert.That(banc.Serveur.Tentatives.Count, Is.EqualTo(1));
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

            public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes) => Retenir();

            public Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes) => Retenir();

            Task<EchangeHttp> Retenir()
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
