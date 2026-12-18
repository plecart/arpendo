using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// <c>GET /v1/compte</c>, la première requête REST du C#, sur un faux relais et un faux transport :
    /// l'URL, les en-têtes <c>Authorization: Bearer</c> et <c>X-Client-Build</c>, et le compte lu
    /// dans le corps (<c>api/README.md</c>, « Authentification »).
    /// </summary>
    public class ClientDuCompteTests
    {
        // Le transport : la réponse d'un 200 au corps donné, et chaque requête reçue.
        sealed class FauxTransport : ITransportHttp
        {
            public string Corps { get; set; }

            public List<(string Url, IReadOnlyDictionary<string, string> Entetes)> Requetes { get; } =
                new List<(string, IReadOnlyDictionary<string, string>)>();

            public Task<ReponseHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes)
            {
                Requetes.Add((url, entetes));
                var corps = Encoding.UTF8.GetBytes(Corps);
                return Task.FromResult(new ReponseHttp(ClassificationDesEchanges.ClasserLaReponse(200, null, corps), corps));
            }
        }

        // NUnit garde une instance par classe de tests : chaque test reçoit ses faux. Le relais donne
        // un jeton.
        FauxRelais relais;
        FauxTransport transport;

        [SetUp]
        public void Preparer()
        {
            relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            transport = new FauxTransport();
        }

        ReponseDuCompte MonCompte()
        {
            var reponse = new ClientDuCompte(relais, transport, "https://api.example/", 42).MonCompte();
            Assert.That(reponse.IsCompleted, Is.True);
            return reponse.Result;
        }

        [Test]
        public void Le_compte_se_demande_avec_le_jeton_et_le_numero_de_build()
        {
            transport.Corps = @"{""id"":""compte-1"",""pseudo"":null}";

            MonCompte();

            var (url, entetes) = transport.Requetes[0];
            Assert.That(url, Is.EqualTo("https://api.example/v1/compte"));
            Assert.That(entetes, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer jeton-a",
                ["X-Client-Build"] = "42",
            }));
        }

        [TestCase(@"{""id"":""compte-1"",""pseudo"":null}", null)]
        [TestCase(@"{""id"":""compte-1"",""pseudo"":""Alex""}", "Alex")]
        public void Un_succes_rend_l_identifiant_et_le_pseudo(string corps, string pseudo)
        {
            transport.Corps = corps;

            var reponse = MonCompte();

            Assert.That(reponse.Id, Is.EqualTo("compte-1"));
            Assert.That(reponse.Pseudo, Is.EqualTo(pseudo));
            Assert.That(reponse.Issue.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        [Test]
        public void Un_succes_sans_identifiant_ne_rend_aucun_compte()
        {
            transport.Corps = @"{""pseudo"":""Alex""}";

            var reponse = MonCompte();

            Assert.That(reponse.Id, Is.Null);
            Assert.That(reponse.Pseudo, Is.Null);
        }

        [Test]
        public void Sans_session_aucune_requete_ne_part_et_l_issue_le_dit()
        {
            var aucune = new AucuneSession();
            relais.Reponse = aucune;

            var reponse = MonCompte();

            Assert.That(reponse.Id, Is.Null);
            Assert.That(reponse.Issue.SansJeton, Is.SameAs(aucune));
            Assert.That(transport.Requetes, Is.Empty);
        }
    }
}
