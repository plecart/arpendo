using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Client.Rendu.Tests;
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
    /// n'est pas suivie ; un envoi porte sa méthode, son corps et son type ; l'avance du
    /// téléphone se mesure à l'envoi de chaque tentative.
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

        const string CorpsEnvoye = @"{""pseudo"":""Alex""}";

        static readonly IReadOnlyDictionary<string, string> AucunEnTete = new Dictionary<string, string>();

        // L'heure du serveur, et le temps que l'application passe suspendue.
        static readonly DateTimeOffset HeureDuServeur = new DateTimeOffset(2026, 12, 22, 23, 10, 9, TimeSpan.Zero);
        static readonly TimeSpan Pause = TimeSpan.FromMinutes(56);

        // Une réponse datée. Le nom de l'en-tête en minuscules, comme uvicorn l'émet.
        static string Reponse(string statut, DateTimeOffset date) =>
            "HTTP/1.1 " + statut + "\r\ndate: " + date.ToString("r") + "\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}";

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

        // Sans type de l'appelant, le moteur pose le sien : le serveur n'en reçoit qu'un.
        [UnityTest]
        public IEnumerator Un_envoi_porte_sa_methode_son_corps_et_le_type_de_l_appelant([Values("PUT", "POST")] string methode)
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Envoyer(methode, serveur.Url, new Dictionary<string, string> { ["Content-Type"] = "application/json" }, Encoding.UTF8.GetBytes(CorpsEnvoye), 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            var requete = serveur.Requete.Result;
            Assert.That(requete, Does.StartWith(methode + " /version HTTP/1.1"));
            Assert.That(requete, Does.EndWith("\r\n\r\n" + CorpsEnvoye));
            Assert.That(requete.Split('\n').Where(ligne => ligne.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase)).Select(ligne => ligne.Trim()),
                Is.EqualTo(new[] { "Content-Type: application/json" }));
        }

        [UnityTest]
        public IEnumerator Un_envoi_refuse_est_classe_avec_sa_raison()
        {
            const string refus = @"{""detail"":{""code"":""pseudo_indisponible""}}";
            using var serveur = new FauxServeur("HTTP/1.1 409 Conflict\r\nContent-Length: " + refus.Length + "\r\nConnection: close\r\n\r\n" + refus);
            var tentative = new TransportUnity().Envoyer("POST", serveur.Url, AucunEnTete, Encoding.UTF8.GetBytes(CorpsEnvoye), 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(IssueDEchange.AutreStatut));
            Assert.That(tentative.Result.Echange.Raison, Is.EqualTo("pseudo_indisponible"));
        }

        // Ce que le moteur rend d'une réponse sans corps, du serveur jusqu'à l'issue.
        [UnityTest]
        public IEnumerator Un_204_est_un_succes()
        {
            using var serveur = new FauxServeur("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");
            var tentative = new TransportUnity().Envoyer("PUT", serveur.Url, AucunEnTete, Encoding.UTF8.GetBytes("{}"), 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        // L'application suspendue entre l'envoi et la lecture de la réponse : la pause n'est pas une avance.
        [UnityTest]
        public IEnumerator Une_horloge_qui_avance_pendant_la_tentative_n_ajoute_rien_a_l_avance_du_telephone()
        {
            var avance = TimeSpan.FromHours(1);
            var telephone = HeureDuServeur + avance;
            using var serveur = new FauxServeur(Reponse("200 OK", HeureDuServeur));
            var tentative = new TransportUnity(() => telephone).Obtenir(serveur.Url, AucunEnTete, 10);
            telephone += Pause;

            yield return Attendre(tentative);

            Assert.That(tentative.Result.AvanceDuTelephone, Is.EqualTo(avance));
        }

        // Le faux serveur ne sert qu'une connexion : chaque tentative a le sien.
        [UnityTest]
        public IEnumerator Apres_une_reprise_l_avance_du_telephone_est_celle_de_la_derniere_tentative()
        {
            var telephone = HeureDuServeur;
            using var occupe = new FauxServeur(Reponse("429 Too Many Requests\r\nRetry-After: 1", HeureDuServeur));
            using var libre = new FauxServeur(Reponse("200 OK", HeureDuServeur + Pause));
            var serveurs = new Queue<FauxServeur>(new[] { occupe, libre });
            var transport = new TransportUnity(() => telephone);
            var reprises = new Reprises(_ =>
            {
                telephone += Pause;
                return Task.CompletedTask;
            });
            var echange = reprises.Mener(() => transport.Obtenir(serveurs.Dequeue().Url, AucunEnTete, 10), recu => recu.Echange);

            yield return Attendre(echange);

            Assert.That(echange.Result.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            Assert.That(echange.Result.AvanceDuTelephone, Is.EqualTo(TimeSpan.Zero));
        }

        [UnityTest]
        public IEnumerator Sans_en_tete_date_l_avance_du_telephone_est_inconnue()
        {
            using var serveur = new FauxServeur("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            var tentative = new TransportUnity().Obtenir(serveur.Url, AucunEnTete, 10);

            yield return Attendre(tentative);

            Assert.That(tentative.Result.AvanceDuTelephone, Is.Null);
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
