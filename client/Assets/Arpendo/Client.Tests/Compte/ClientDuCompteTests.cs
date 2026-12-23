using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Tests.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// <c>GET /v1/compte</c>, la première requête REST du C#, sur un faux relais et une fausse
    /// tentative derrière le client HTTP du domaine : l'URL, les en-têtes <c>Authorization: Bearer</c>
    /// et <c>X-Client-Build</c>, et le compte lu dans le corps (<c>api/README.md</c>,
    /// « Authentification »).
    /// </summary>
    public class ClientDuCompteTests
    {
        // NUnit garde une instance par classe de tests : chaque test reçoit ses faux. Le relais donne
        // un jeton.
        FauxRelais relais;
        FausseTentative tentative;

        [SetUp]
        public void Preparer()
        {
            relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            tentative = new FausseTentative();
        }

        ReponseDuCompte MonCompte()
        {
            var client = new ClientHttp(tentative, new Reprises(_ => Task.CompletedTask), 42);
            var reponse = new ClientDuCompte(relais, client, "https://api.example/").MonCompte();
            Assert.That(reponse.IsCompleted, Is.True);
            return reponse.Result;
        }

        [Test]
        public void Le_compte_se_demande_avec_le_jeton_et_le_numero_de_build()
        {
            tentative.Corps = @"{""id"":""compte-1"",""pseudo"":null}";

            MonCompte();

            var (url, entetes) = tentative.Requetes[0];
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
            tentative.Corps = corps;

            var reponse = MonCompte();

            Assert.That(reponse.Id, Is.EqualTo("compte-1"));
            Assert.That(reponse.Pseudo, Is.EqualTo(pseudo));
            Assert.That(reponse.Issue.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        [Test]
        public void Un_succes_sans_identifiant_ne_rend_aucun_compte()
        {
            tentative.Corps = @"{""pseudo"":""Alex""}";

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
            Assert.That(tentative.Requetes, Is.Empty);
        }
    }
}
