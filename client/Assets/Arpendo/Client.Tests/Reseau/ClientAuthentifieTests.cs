using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Reseau
{
    /// <summary>Le point par où passe toute route à jeton : l'issue de chaque échange s'y signale, quelle que soit la
    /// méthode de l'appel.</summary>
    public class ClientAuthentifieTests
    {
        const string Chemin = "/v1/essai";

        static readonly Dictionary<string, Func<ClientAuthentifie, Task<IssueAuthentifiee>>> Appels = new Dictionary<string, Func<ClientAuthentifie, Task<IssueAuthentifiee>>>
        {
            ["GET"] = async client => (await client.Obtenir<Corps>(Chemin)).Issue,
            ["GET, sans reprise"] = async client => (await client.Obtenir<Corps>(Chemin, avecReprises: false)).Issue,
            ["PUT"] = client => client.Envoyer(Chemin, new Corps()),
            ["POST"] = async client => (await client.Poster<Corps>(Chemin, new Corps())).Issue,
        };

        static IEnumerable<string> Methodes => Appels.Keys;

        [Serializable]
        sealed class Corps
        {
        }

        // Un 401 rejoué une fois reste un seul échange.
        [Test]
        public void L_issue_de_chaque_echange_se_signale_une_fois([ValueSource(nameof(Methodes))] string methode, [Values(200, 401, 403, 500)] int statut)
        {
            var client = new ClientAuthentifie(new FauxRelais { Reponse = new Jeton("jeton", 1) },
                new ClientHttp(new FausseTentative { Statut = statut }, new Reprises(_ => Task.CompletedTask), 42), "https://api.example");
            var signalees = new List<IssueAuthentifiee>();
            client.EchangeFini += signalees.Add;

            var issue = Appels[methode](client).Result;

            Assert.That(signalees, Is.EqualTo(new[] { issue }));
            Assert.That(issue.SansJeton is SessionPerdue, Is.EqualTo(statut == 401));
        }

        [Test]
        public void Un_echange_oublie_en_route_ne_se_signale_pas_mais_rend_son_issue([ValueSource(nameof(Methodes))] string methode)
        {
            var reponse = new TaskCompletionSource<(int, string)>();
            var client = new ClientAuthentifie(new FauxRelais { Reponse = new Jeton("jeton", 1) },
                new ClientHttp(new FausseTentative { EnRoute = reponse }, new Reprises(_ => Task.CompletedTask), 42), "https://api.example");
            var signalees = new List<IssueAuthentifiee>();
            client.EchangeFini += signalees.Add;

            var oublie = Appels[methode](client);
            client.OublierLesEchangesEnRoute();
            reponse.SetResult((403, @"{""detail"":{""code"":""compte_banni""}}"));
            Assert.That(oublie.IsCompleted, Is.True);
            Assert.That(oublie.Result.Echange.Issue, Is.EqualTo(IssueDEchange.CompteBanni));
            Assert.That(signalees, Is.Empty);

            var suivant = Appels[methode](client).Result;
            Assert.That(signalees, Is.EqualTo(new[] { suivant }));
        }
    }
}
