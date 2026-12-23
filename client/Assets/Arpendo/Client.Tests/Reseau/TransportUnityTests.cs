using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Tests.Reseau
{
    /// <summary>
    /// La tentative par <c>UnityWebRequest</c>, contre un faux serveur TCP sur la boucle locale : une
    /// réponse HTTP, même d'erreur, est classée avec son corps ; un corps coupé en route et une
    /// réponse qui ne vient pas dans le délai reçu sont des pannes, sans corps ; une redirection
    /// n'est pas suivie.
    /// </summary>
    public class TransportUnityTests
    {
        // Le délai de la tentative du test du délai, et l'attente au-delà de laquelle elle est tenue
        // pour perdue : un ordre de grandeur sous le délai de 10 s du jeu, que la tentative ne doit
        // pas garder en dur.
        const int DelaiCourtSecondes = 1;
        const float AttenteDuDelaiCourtSecondes = 4f;

        // L'attente de toute autre tentative, que rien ne retient.
        const float AttenteSecondes = 15f;

        static readonly IReadOnlyDictionary<string, string> AucunEnTete = new Dictionary<string, string>();

        // Un serveur d'une seule connexion : il lit la requête jusqu'à la ligne vide qui clôt ses
        // en-têtes, puis écrit la réponse donnée et ferme ; sans réponse, il garde la connexion
        // ouverte jusqu'à sa fin. Ses attentes ne reviennent pas sur le fil d'Unity.
        sealed class FauxServeur : IDisposable
        {
            readonly TcpListener ecoute = new TcpListener(IPAddress.Loopback, 0);
            TcpClient connexion;

            public FauxServeur(string reponse = null)
            {
                ecoute.Start();
                Requete = Servir(reponse);
            }

            public string Url => "http://127.0.0.1:" + ((IPEndPoint)ecoute.LocalEndpoint).Port + "/version";

            // La requête reçue, en-têtes compris, une fois la réponse écrite.
            public Task<string> Requete { get; }

            // null si le serveur est fermé avant la fin de la requête : une tentative qui ne l'a
            // jamais jointe, ou qui l'a quitté en route.
            async Task<string> Servir(string reponse)
            {
                try
                {
                    return await Repondre(reponse).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is ObjectDisposedException || exception is SocketException || exception is IOException)
                {
                    return null;
                }
            }

            async Task<string> Repondre(string reponse)
            {
                connexion = await ecoute.AcceptTcpClientAsync().ConfigureAwait(false);
                var flux = connexion.GetStream();
                var requete = new StringBuilder();
                var tampon = new byte[1024];
                int lus;
                while (!requete.ToString().Contains("\r\n\r\n") && (lus = await flux.ReadAsync(tampon, 0, tampon.Length).ConfigureAwait(false)) > 0)
                    requete.Append(Encoding.ASCII.GetString(tampon, 0, lus));
                if (reponse != null)
                {
                    var octets = Encoding.UTF8.GetBytes(reponse);
                    await flux.WriteAsync(octets, 0, octets.Length).ConfigureAwait(false);
                    connexion.Close();
                }
                return requete.ToString();
            }

            public void Dispose()
            {
                connexion?.Close();
                ecoute.Stop();
            }
        }

        static IEnumerator Attendre(Task tache, float secondes = AttenteSecondes)
        {
            var limite = Time.realtimeSinceStartup + secondes;
            while (!tache.IsCompleted && Time.realtimeSinceStartup < limite)
                yield return null;
            Assert.That(tache.IsCompleted, Is.True, "la tentative n'a pas fini dans l'attente");
        }

        // La panne que rend la tentative, selon l'état du réseau du poste au moment du test.
        static IssueDEchange Panne(bool delaiDepasse) =>
            ClassificationDesEchanges.ClasserLaPanne(delaiDepasse, Application.internetReachability != NetworkReachability.NotReachable).Issue;

        [UnityTest]
        public IEnumerator Un_succes_est_classe_avec_son_corps_et_la_requete_porte_ses_en_tetes()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Obtenir(serveur.Url, new Dictionary<string, string> { ["X-Client-Build"] = "42" }, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            Assert.That(Encoding.UTF8.GetString(tentative.Result.Corps), Is.EqualTo("{}"));
            Assert.That(serveur.Requete.Result, Does.StartWith("GET /version HTTP/1.1"));
            Assert.That(serveur.Requete.Result, Does.Contain("X-Client-Build: 42"));
        }

        // Une réponse d'erreur est une réponse, jamais une panne : son statut la classe.
        [UnityTest]
        public IEnumerator Une_reponse_d_erreur_est_classee_avec_son_corps()
        {
            using var serveur = new FauxServeur("HTTP/1.1 503 Service Unavailable\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(IssueDEchange.ErreurServeur));
            Assert.That(Encoding.UTF8.GetString(tentative.Result.Corps), Is.EqualTo("{}"));
        }

        // Le nom en minuscules, comme uvicorn l'émet.
        [UnityTest]
        public IEnumerator L_heure_du_serveur_est_celle_de_l_en_tete_date()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\ndate: Tue, 22 Dec 2026 23:10:09 GMT\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.HeureDuServeur, Is.EqualTo(new DateTimeOffset(2026, 12, 22, 23, 10, 9, TimeSpan.Zero)));
        }

        [UnityTest]
        public IEnumerator Sans_en_tete_date_l_heure_du_serveur_est_inconnue()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.HeureDuServeur, Is.Null);
        }

        // Le serveur annonce 100 octets et ferme après 5 : une panne, jamais une réponse.
        [UnityTest]
        public IEnumerator Un_corps_coupe_en_route_est_une_panne_sans_corps()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 100\r\n\r\n{" + '"' + "id" + '"');
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(Panne(delaiDepasse: false)));
            Assert.That(tentative.Result.Corps, Is.Null);
        }

        [UnityTest]
        public IEnumerator Une_reponse_qui_ne_vient_pas_dans_le_delai_recu_est_une_panne_de_delai()
        {
            using var serveur = new FauxServeur();
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, DelaiCourtSecondes);

            yield return Attendre(tentative, AttenteDuDelaiCourtSecondes);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(Panne(delaiDepasse: true)));
            Assert.That(tentative.Result.Corps, Is.Null);
        }

        // Une redirection emporterait ailleurs l'en-tête Authorization : la cible n'est jamais jointe.
        [UnityTest]
        public IEnumerator Une_redirection_n_est_pas_suivie()
        {
            using var cible = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            using var serveur = new FauxServeur("HTTP/1.1 302 Found\r\nLocation: " + cible.Url + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.Not.EqualTo(IssueDEchange.Succes));
            Assert.That(cible.Requete.IsCompleted, Is.False);
        }
    }
}
