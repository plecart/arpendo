using System;
using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Rendu.Tests;
using Mapbox.BaseModule.Data.Platform;
using Mapbox.BaseModule.Data.Platform.Cache;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// La source de tuiles : le jeton courant à chaque tentative, l'attente sans jeton, et rien du jeton
    /// au journal. Aucun de ces tests ne joint Mapbox.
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

            public SourceSansReseau(Func<string> jetonCourant) : base(jetonCourant, () => "sku")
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

        string jeton;
        SourceSansReseau source;

        [SetUp]
        public void Preparer()
        {
            jeton = "tk.a";
            source = new SourceSansReseau(() => jeton);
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
            jeton = "tk.b";
            yield return Attendre(() => source.Parties.Count == 2);

            Assert.That(source.Parties[0], Does.Contain("access_token=tk.a&sku=sku"));
            Assert.That(source.Parties[1], Does.Contain("access_token=tk.b&sku=sku"));
            Assert.That(requete.RawUri, Is.EqualTo(Tuile));
        }

        [UnityTest]
        public IEnumerator Sans_jeton_chaque_tentative_attend_le_suivant()
        {
            jeton = null;
            source.MapboxDataRequest(Tuile, _ => { });
            yield return QuelquesImages();
            Assert.That(source.Parties, Is.Empty);

            jeton = "tk.a";
            yield return Attendre(() => source.Parties.Count == 1);
            jeton = null;
            yield return new WaitForSeconds(0.1f);
            Assert.That(source.Parties, Has.Count.EqualTo(1));

            jeton = "tk.b";
            yield return Attendre(() => source.Parties.Count == 2);
            Assert.That(source.Parties[1], Does.Contain("access_token=tk.b"));
        }

        // La destruction passe par l'interface, comme celle du SDK.
        [UnityTest]
        public IEnumerator Une_attente_annulee_ou_une_source_detruite_ne_fait_rien_partir([Values] bool destruction)
        {
            jeton = null;
            WebRequestResponse reponse = null;
            var requete = source.MapboxDataRequest(Tuile, recue => reponse = recue);

            if (destruction)
                ((IFileSource)source).OnDestroy();
            else
                requete.Abort();
            yield return Attendre(() => reponse != null);
            jeton = "tk.a";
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
            new SourceDeTuiles(() => jeton, () => "sku").MapboxImageRequest(serveur.Url, recue => reponse = recue, "etag");
            jeton = null;

            yield return Attendre(() => reponse != null);

            Assert.That(reponse.Result, Is.EqualTo(WebResponseResult.Success));
            Assert.That(reponse.StatusCode, Is.EqualTo(304));
        }

        // Le SDK redemande une image illisible sans pause : cette tentative attend aussi son jeton.
        [UnityTest]
        public IEnumerator Une_image_illisible_ne_se_redemande_pas_sans_jeton()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var requete = (ResilientWebRequest)new SourceDeTuiles(() => jeton, () => "sku").MapboxImageRequest(serveur.Url, _ => { });
            jeton = null;

            yield return Attendre(() => requete.Core.isDone);
            Assert.That(requete.result, Is.EqualTo(UnityWebRequest.Result.DataProcessingError));
            yield return QuelquesImages();

            Assert.That(requete.TryCount, Is.EqualTo(1));
            requete.Abort();
        }

        // La description du jeu de tuiles, que le SDK demande par l'interface. Le SDK ne lit son sku
        // qu'en attachant le jeton : c'est là que la requête part.
        [UnityTest]
        public IEnumerator La_description_du_jeu_de_tuiles_attend_aussi_un_jeton()
        {
            jeton = null;
            var parties = 0;
            Response reponse = null;
            IFileSource description = new SourceDeTuiles(() => jeton, () => "sku" + ++parties);

            description.Request(TuileInjoignable, recue => reponse = recue, 1);
            yield return QuelquesImages();
            Assert.That(parties, Is.Zero);

            jeton = "tk.a";
            yield return Attendre(() => reponse != null);
            Assert.That(parties, Is.EqualTo(1));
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
            jeton = "tk.secret";
            Time.timeScale = 100f;
            Application.logMessageReceivedThreaded += Relever;
            try
            {
                new SourceDeTuiles(() => jeton, () => "sku").MapboxDataRequest(TuileInjoignable, recue => reponse = recue, timeout: 2);
                yield return Attendre(() => reponse?.Result == WebResponseResult.Failed);
            }
            finally
            {
                Application.logMessageReceivedThreaded -= Relever;
            }

            lock (journal)
            {
                Assert.That(journal, Has.Some.Contains("retries for web request failed"));
                Assert.That(journal, Has.None.Contains(jeton));
            }
            Assert.That(reponse.ExceptionsAsString, Does.Contain("retries for web request failed").And.Not.Contain(jeton));
        }
    }
}
