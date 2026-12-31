using System;
using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Carte;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Platform.Cache;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// La source de tuiles : le jeton courant à chaque tentative, l'attente sans jeton ou pendant un refus de Mapbox,
    /// la fin de chaque requête, et rien du jeton au journal. Aucun de ces tests ne joint Mapbox.
    /// </summary>
    public class SourceDeTuilesTests
    {
        const string Tuile = "https://api.mapbox.com/v4/arpendo.test/16/1/2.vector.pbf";
        const float AttenteSecondes = 15f;

        // Un nom d'hôte de Mapbox, qui reçoit donc le jeton, mais dont le premier segment passe les 63
        // caractères du DNS : il ne se résout nulle part.
        static readonly string TuileInjoignable = "https://" + new string('a', 64) + ".mapbox.com/v4/arpendo.test.json";

        // Deux tentatives par requête, préparées comme celles du SDK mais jamais envoyées.
        sealed class SourceSansReseau : SourceDeTuiles
        {
            public readonly List<string> Parties = new List<string>();

            public SourceSansReseau(AccesAuxTuiles acces) : base(acces, () => "sku")
            {
            }

            protected override IEnumerator FetchWebData(ResilientWebRequest requete, Action<WebRequestResponse> callback)
            {
                for (var tentative = 0; tentative < 2; tentative++)
                {
                    using (requete.Ready())
                    {
                        Parties.Add(requete.Url);
                        yield return new WaitForSeconds(0.01f);
                    }
                }
            }
        }

        // Le SDK lève avant d'envoyer la requête, déjà autorisée à partir.
        sealed class SourceEnPanne : SourceDeTuiles
        {
            public SourceEnPanne(AccesAuxTuiles acces) : base(acces, () => "sku")
            {
            }

            protected override IEnumerator FetchWebData(ResilientWebRequest requete, Action<WebRequestResponse> callback)
            {
                yield return requete.Core ?? throw new InvalidOperationException("panne");
            }
        }

        JetonDEssai jeton;
        SourceSansReseau source;

        [SetUp]
        public void Preparer()
        {
            jeton = new JetonDEssai("tk.a");
            source = new SourceSansReseau(jeton.Acces);
        }

        [TearDown]
        public void RendreLeTemps() => Time.timeScale = 1f;

        static IEnumerator Attendre(Func<bool> condition)
        {
            var limite = Time.realtimeSinceStartup + AttenteSecondes;
            while (!condition() && Time.realtimeSinceStartup < limite)
                yield return null;
            Assert.That(condition(), Is.True, "rien n'est venu dans l'attente");
        }

        static IEnumerator QuelquesImages()
        {
            for (var image = 0; image < 5; image++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Chaque_tentative_porte_le_jeton_courant_et_la_requete_ne_le_garde_pas([Values] bool image)
        {
            var requete = (ResilientWebRequest)(image
                ? source.MapboxImageRequest(Tuile, _ => { })
                : source.MapboxDataRequest(Tuile, _ => { }));
            jeton.Donner("tk.b");
            yield return Attendre(() => source.Parties.Count == 2);

            Assert.That(source.Parties[0], Does.Contain("access_token=tk.a&sku=sku"));
            Assert.That(source.Parties[1], Does.Contain("access_token=tk.b&sku=sku"));
            Assert.That(requete.RawUri, Is.EqualTo(Tuile));
        }

        [UnityTest]
        public IEnumerator Sans_jeton_chaque_tentative_attend_le_suivant()
        {
            jeton.Expirer();
            source.MapboxDataRequest(Tuile, _ => { });
            yield return QuelquesImages();
            Assert.That(source.Parties, Is.Empty);

            jeton.Donner("tk.a");
            yield return Attendre(() => source.Parties.Count == 1);
            jeton.Expirer();
            yield return new WaitForSeconds(0.1f);
            Assert.That(source.Parties, Has.Count.EqualTo(1));

            jeton.Donner("tk.b");
            yield return Attendre(() => source.Parties.Count == 2);
            Assert.That(source.Parties[1], Does.Contain("access_token=tk.b"));
        }

        // La destruction passe par l'interface, comme celle du SDK.
        [UnityTest]
        public IEnumerator Une_attente_annulee_ou_une_source_detruite_ne_fait_rien_partir([Values] bool destruction)
        {
            jeton.Expirer();
            WebRequestResponse reponse = null;
            var requete = source.MapboxDataRequest(Tuile, recue => reponse = recue);

            if (destruction)
                ((IFileSource)source).OnDestroy();
            else
                requete.Abort();
            yield return Attendre(() => reponse != null);
            jeton.Donner("tk.a");
            yield return QuelquesImages();

            Assert.That(reponse.Result, Is.EqualTo(WebResponseResult.Cancelled));
            Assert.That(source.Parties, Is.Empty);
        }

        // Un 304 n'a pas d'image : Unity le dit illisible, mais le SDK le rend, il ne le redemande pas.
        [UnityTest]
        public IEnumerator Une_image_inchangee_est_rendue_meme_sans_jeton()
        {
            using var serveur = new FauxServeur("HTTP/1.1 304 Not Modified\r\nConnection: close\r\n\r\n");
            WebRequestResponse reponse = null;
            new SourceDeTuiles(jeton.Acces, () => "sku").MapboxImageRequest(serveur.Url, recue => reponse = recue, "etag");
            jeton.Expirer();

            yield return Attendre(() => reponse != null);

            Assert.That(reponse.Result, Is.EqualTo(WebResponseResult.Success));
            Assert.That(reponse.StatusCode, Is.EqualTo(304));
        }

        // Le SDK redemande une image illisible sans pause : cette tentative attend aussi son jeton.
        [UnityTest]
        public IEnumerator Une_image_illisible_ne_se_redemande_pas_sans_jeton()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var requete = (ResilientWebRequest)new SourceDeTuiles(jeton.Acces, () => "sku").MapboxImageRequest(serveur.Url, _ => { });
            jeton.Expirer();

            yield return Attendre(() => requete.Core.isDone);
            Assert.That(requete.result, Is.EqualTo(UnityWebRequest.Result.DataProcessingError));
            yield return QuelquesImages();

            Assert.That(requete.TryCount, Is.EqualTo(1));
            requete.Abort();
        }

        // ─── Le refus de Mapbox ───

        const string Inchangee = "HTTP/1.1 304 Not Modified\r\nConnection: close\r\n\r\n";

        const string CorpsHorsJson = "HTTP/1.1 503 Service Unavailable\r\nContent-Length: 9\r\nConnection: close\r\n\r\n<h1>Panne";

        static string Sans(string statut) => "HTTP/1.1 " + statut + "\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}";

        // Les trois voies par lesquelles le SDK demande quelque chose à Mapbox.
        public enum Voie
        {
            Donnees,
            Image,
            Description,
        }

        // Rend de quoi annuler la requête.
        static Action Demander(IFileSource source, Voie voie, string url, Action rendue = null)
        {
            switch (voie)
            {
                case Voie.Donnees: return source.MapboxDataRequest(url, _ => rendue?.Invoke(), "etag", 1).Abort;
                case Voie.Image: return source.MapboxImageRequest(url, _ => rendue?.Invoke(), "etag", 1).Abort;
                default: return source.Request(url, _ => rendue?.Invoke(), 1).Cancel;
            }
        }

        SourceDeTuiles Source() => new SourceDeTuiles(jeton.Acces, () => "sku");

        [UnityTest]
        public IEnumerator Une_requete_refusee_garde_sa_place_et_repart_apres_l_attente(
            [Values(Voie.Donnees, Voie.Image)] Voie voie,
            [Values("401 Unauthorized", "403 Forbidden", "429 Too Many Requests")] string refus)
        {
            using var serveur = new FauxServeur(Sans(refus), Inchangee);
            var rendues = 0;
            Demander(Source(), voie, serveur.Url, () => rendues++);
            yield return Attendre(() => jeton.Acces.EnRefus);
            yield return QuelquesImages();

            Assert.That((serveur.Recues, rendues), Is.EqualTo((1, 0)));
            Assert.That(jeton.Acces.Jeton, Is.EqualTo(refus.StartsWith("429") ? "tk.a" : null));

            jeton.Avancer(TimeSpan.FromSeconds(30));
            yield return Attendre(() => rendues == 1);

            Assert.That(serveur.Recues, Is.EqualTo(2));
            Assert.That(jeton.Acces.EnRefus, Is.False);
        }

        // L'initialisation du SDK attend la réponse de la description, que TileJSON lit comme ici : une réponse vide la
        // laisse finir, un corps hors de JSON l'arrêterait.
        public enum Empechement
        {
            SansJeton,
            RefusEnCours,
            SourceDetruite,
            Refusee,
            EnPanne,
        }

        [UnityTest]
        public IEnumerator La_description_du_jeu_de_tuiles_n_attend_jamais([Values] Empechement empechement)
        {
            using var serveur = new FauxServeur(empechement == Empechement.EnPanne ? CorpsHorsJson : Sans("401 Unauthorized"));
            IFileSource description = Source();
            if (empechement == Empechement.SansJeton)
                jeton.Expirer();
            else if (empechement == Empechement.RefusEnCours)
                jeton.Acces.Partir().Finir(429);
            else if (empechement == Empechement.SourceDetruite)
                description.OnDestroy();
            var part = empechement == Empechement.Refusee || empechement == Empechement.EnPanne;
            var reponses = new List<Response>();

            description.Request(serveur.Url, reponses.Add, 1);
            if (part)
                yield return Attendre(() => reponses.Count > 0);

            Assert.That(reponses, Has.Count.EqualTo(1));
            Assert.That(reponses[0].Data, Is.Null);
            Assert.That(serveur.Recues, Is.EqualTo(part ? 1 : 0));
            Assert.That(jeton.Acces.EnRefus, Is.EqualTo(empechement == Empechement.RefusEnCours || empechement == Empechement.Refusee));
        }

        [UnityTest]
        public IEnumerator La_description_livree_est_rendue_entiere()
        {
            using var serveur = new FauxServeur(Sans("200 OK"));
            Response reponse = null;

            ((IFileSource)Source()).Request(serveur.Url, recue => reponse = recue, 1);
            yield return Attendre(() => reponse != null);

            Assert.That(System.Text.Encoding.UTF8.GetString(reponse.Data), Is.EqualTo("{}"));
        }

        // Le délai est dans la réponse : celui de Retry-After, sinon l'intervalle du débit de Mapbox.
        [UnityTest]
        public IEnumerator Un_429_attend_le_delai_de_sa_reponse(
            [Values(Voie.Donnees, Voie.Image)] Voie voie, [Values("Retry-After: 5\r\nX-Rate-Limit-Interval: 60", "X-Rate-Limit-Interval: 5")] string delai)
        {
            using var serveur = new FauxServeur(Sans("429 Too Many Requests\r\n" + delai), Inchangee);
            Demander(Source(), voie, serveur.Url);
            yield return Attendre(() => jeton.Acces.EnRefus);

            jeton.Avancer(TimeSpan.FromSeconds(4.9));
            yield return QuelquesImages();
            Assert.That(serveur.Recues, Is.EqualTo(1));

            jeton.Avancer(TimeSpan.FromSeconds(0.1));
            yield return Attendre(() => !jeton.Acces.EnRefus);
        }

        // La deuxième réponse ne vient pas : l'essai reste en route, et le serveur attend une troisième requête.
        [UnityTest]
        public IEnumerator Pendant_un_refus_une_seule_requete_est_en_route()
        {
            using var serveur = new FauxServeur(Sans("429 Too Many Requests"), null, Inchangee);
            var source = Source();
            source.MapboxDataRequest(serveur.Url, _ => { });
            yield return Attendre(() => jeton.Acces.EnRefus);
            for (var requete = 0; requete < 3; requete++)
                source.MapboxDataRequest(serveur.Url, _ => { });
            yield return QuelquesImages();
            Assert.That(serveur.Recues, Is.EqualTo(1));

            jeton.Avancer(TimeSpan.FromSeconds(30));
            yield return Attendre(() => serveur.Recues == 2);
            yield return new WaitForSeconds(0.2f);

            Assert.That(serveur.Recues, Is.EqualTo(2));
            ((IFileSource)source).OnDestroy();
        }

        [UnityTest]
        public IEnumerator Les_requetes_en_attente_partent_toutes_a_la_livraison_de_l_essai()
        {
            using var serveur = new FauxServeur(Sans("401 Unauthorized"), Inchangee, Inchangee, Inchangee, Inchangee);
            var source = Source();
            var rendues = new List<WebResponseResult>();
            source.MapboxDataRequest(serveur.Url, reponse => rendues.Add(reponse.Result));
            yield return Attendre(() => jeton.Acces.EnRefus);
            for (var requete = 0; requete < 3; requete++)
                source.MapboxDataRequest(serveur.Url, reponse => rendues.Add(reponse.Result));

            jeton.Avancer(TimeSpan.FromSeconds(30));
            yield return Attendre(() => rendues.Count == 4);

            Assert.That(rendues, Is.All.EqualTo(WebResponseResult.Success));
            Assert.That(serveur.Recues, Is.EqualTo(5));
        }

        // Toutes les fins d'une requête partie, quelle que soit sa voie : aucune ne garde la place de l'essai, et le
        // refus se lève quand Mapbox a accepté le jeton. « Sans réponse » dépasse le délai d'une seconde.
        static readonly Dictionary<string, (string Reponse, bool Leve)> Fins = new Dictionary<string, (string, bool)>
        {
            ["livrée"] = (Inchangee, true),
            ["livrée, image illisible"] = (Sans("200 OK"), true),
            ["refusée"] = (Sans("403 Forbidden"), false),
            ["absente"] = (Sans("404 Not Found"), true),
            ["en panne"] = (Sans("503 Service Unavailable"), false),
            ["coupée en route"] = ("HTTP/1.1 200 OK\r\nContent-Length: 100\r\n\r\n{", false),
            ["sans réponse"] = (null, false),
            ["annulée"] = (null, false),
            ["source détruite"] = (null, false),
        };

        static IEnumerable<string> NomsDesFins => Fins.Keys;

        [UnityTest]
        public IEnumerator Aucune_fin_de_l_essai_ne_bloque_les_suivants([Values] Voie voie, [ValueSource(nameof(NomsDesFins))] string fin)
        {
            using var serveur = new FauxServeur(Fins[fin].Reponse);
            var source = Source();
            jeton.Acces.Partir().Finir(429);
            jeton.Avancer(TimeSpan.FromSeconds(30));

            var annuler = Demander(source, voie, serveur.Url);
            yield return Attendre(() => serveur.Recues == 1);
            if (fin == "annulée")
                annuler();
            else if (fin == "source détruite")
                ((IFileSource)source).OnDestroy();

            // L'attente la plus longue, 15 min, passe d'un coup : seule la place de l'essai peut encore retenir.
            AccesAuxTuiles.Depart suivant = null;
            yield return Attendre(() =>
            {
                jeton.Avancer(TimeSpan.FromMinutes(15));
                return (suivant ??= jeton.Acces.Partir()) != null;
            });
            Assert.That(jeton.Acces.EnRefus, Is.EqualTo(!Fins[fin].Leve));
            annuler();
        }

        [Test]
        public void Une_exception_du_SDK_ne_garde_pas_la_place_de_l_essai()
        {
            jeton.Acces.Partir().Finir(429);
            jeton.Avancer(TimeSpan.FromSeconds(30));
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: panne");

            new SourceEnPanne(jeton.Acces).MapboxDataRequest(Tuile, _ => { });

            jeton.Avancer(TimeSpan.FromMinutes(15));
            Assert.That(jeton.Acces.Partir(), Is.Not.Null);
        }

        // Le temps s'accélère pour les pauses du SDK entre ses six tentatives.
        [UnityTest]
        public IEnumerator L_echec_de_toutes_les_tentatives_ne_dit_pas_le_jeton()
        {
            var journal = new List<string>();
            void Relever(string message, string pile, LogType type)
            {
                lock (journal)
                    journal.Add(message);
            }

            WebRequestResponse reponse = null;
            const string secret = "tk.secret";
            jeton.Donner(secret);
            Time.timeScale = 100f;
            Application.logMessageReceivedThreaded += Relever;
            try
            {
                new SourceDeTuiles(jeton.Acces, () => "sku").MapboxDataRequest(TuileInjoignable, recue => reponse = recue, timeout: 2);
                yield return Attendre(() => reponse?.Result == WebResponseResult.Failed);
            }
            finally
            {
                Application.logMessageReceivedThreaded -= Relever;
            }

            lock (journal)
            {
                Assert.That(journal, Has.Some.Contains("retries for web request failed"));
                Assert.That(journal, Has.None.Contains(secret));
            }
            Assert.That(reponse.ExceptionsAsString, Does.Contain("retries for web request failed").And.Not.Contain(secret));
        }
    }
}
