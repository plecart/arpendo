using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// L'étape de version de la séquence de démarrage (spec UX §2.1, étape 1 ; §11.2), sur un faux
    /// serveur et une horloge qui n'attend pas. Les échanges se lisent d'un mot
    /// (<see cref="Echanges.De"/>). Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en
    /// tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EtapeDeVersionTests
    {
        static ArretDuDemarrage Executer(FauxServeur serveur, string racine = "https://api.arpendo.fr")
        {
            var client = new ClientHttp(serveur, new Reprises(_ => Task.CompletedTask), 42);
            var executee = new EtapeDeVersion(client, racine).Executer();
            Assert.That(executee.IsCompleted, Is.True);
            return executee.Result;
        }

        // GET /version est à la racine, sans /v1 (api, `create_app`) ; un / final de la racine est
        // retiré.
        [TestCase("https://api.arpendo.fr")]
        [TestCase("https://api.arpendo.fr/")]
        public void L_etape_lit_la_version_a_la_racine_de_l_api(string racine)
        {
            var serveur = new FauxServeur("200");

            Executer(serveur, racine);

            Assert.That(serveur.Tentatives.Select(t => t.Url), Is.EqualTo(new[] { "https://api.arpendo.fr/version" }));
        }

        // Un 2xx passe à l'étape suivante, quel que soit son corps ; une 426 arrête sur l'écran de
        // mise à jour ; le réseau absent est repris jusqu'à ce qu'une tentative passe. Les mots des
        // échanges successifs sont séparés par une espace.
        [TestCase("200")]
        [TestCase("204")]
        [TestCase("sans-reseau sans-reseau 200")]
        public void Une_version_acceptee_passe_a_l_etape_suivante(string mots)
        {
            Assert.That(Executer(new FauxServeur(mots.Split(' '))), Is.Null);
        }

        [TestCase("426")]
        [TestCase("sans-reseau 426")]
        public void Une_426_arrete_sur_l_ecran_de_mise_a_jour(string mots)
        {
            Assert.That(Executer(new FauxServeur(mots.Split(' '))), Is.SameAs(ArretDuDemarrage.MiseAJour));
        }

        // Toute autre issue arrête sur « Le serveur ne répond pas. » et « Réessayer », sans reprise
        // (décision 4 de #188) — dont un 429 qui figerait l'écran d'attente plus de 10 s, ou qui ne dit
        // pas combien attendre (spec UX §2.1).
        [TestCase("injoignable")]
        [TestCase("delai")]
        [TestCase("500")]
        [TestCase("404")]
        [TestCase("401")]
        [TestCase("429:11")]
        [TestCase("429")]
        public void Toute_autre_issue_arrete_sur_le_serveur_injoignable(string mot)
        {
            var serveur = new FauxServeur(mot);

            Assert.That(Executer(serveur), Is.SameAs(ArretDuDemarrage.ServeurInjoignable));
            Assert.That(serveur.Tentatives.Count, Is.EqualTo(1));
        }
    }
}
