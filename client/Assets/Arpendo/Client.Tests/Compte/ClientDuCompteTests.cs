using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// Les routes du compte, sur un faux relais et une fausse tentative derrière le client HTTP du
    /// domaine : l'URL, les en-têtes <c>Authorization: Bearer</c> et <c>X-Client-Build</c>, le corps
    /// envoyé, et ce qui se lit de la réponse (<c>api/README.md</c>, « Authentification » ; ADR
    /// backend-09, « Décision », point 4).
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

        T Demander<T>(Func<ICompteDuJoueur, Task<T>> demande)
        {
            var client = new ClientHttp(tentative, new Reprises(_ => Task.CompletedTask), 42);
            var reponse = demande(new ClientDuCompte(new ClientAuthentifie(relais, client, "https://api.example/")));
            Assert.That(reponse.IsCompleted, Is.True);
            return reponse.Result;
        }

        ReponseDuCompte MonCompte() => Demander(compte => compte.MonCompte());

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

        // Le client ne demande que des pseudos au format ; l'échappement garde l'URL juste pour tout texte.
        [Test]
        public void La_disponibilite_se_demande_pour_un_pseudo_echappe()
        {
            Demander(compte => compte.Disponibilite("a&b c"));

            Assert.That(tentative.Requetes[0].Url, Is.EqualTo("https://api.example/v1/compte/pseudo/disponibilite?pseudo=a%26b%20c"));
            Assert.That(tentative.Requetes[0].Entetes["Authorization"], Is.EqualTo("Bearer jeton-a"));
        }

        [TestCase(200, @"{""disponible"":true,""motif"":null}", true, null)]
        [TestCase(200, @"{""disponible"":false,""motif"":""pseudo_refuse""}", false, "pseudo_refuse")]
        [TestCase(500, @"{""disponible"":true}", false, null)]
        public void La_disponibilite_et_son_motif_se_lisent_dans_un_succes(int statut, string corps, bool disponible, string motif)
        {
            tentative.Statut = statut;
            tentative.Corps = corps;

            var reponse = Demander(compte => compte.Disponibilite("Alex"));

            Assert.That(reponse.Disponible, Is.EqualTo(disponible));
            Assert.That(reponse.Motif, Is.EqualTo(motif));
            Assert.That(reponse.Issue.Echange.Issue, Is.EqualTo(statut == 200 ? IssueDEchange.Succes : IssueDEchange.ErreurServeur));
        }

        [Test]
        public void Le_pseudo_s_enregistre_par_un_PUT_avec_le_jeton()
        {
            tentative.Corps = @"{""pseudo"":""Alex""}";

            var issue = Demander(compte => compte.ChoisirLePseudo("Alex"));

            Assert.That(issue.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            Assert.That(tentative.Envoyes, Is.EqualTo(new[] { @"PUT {""pseudo"":""Alex""}" }));
            Assert.That(tentative.Requetes[0].Url, Is.EqualTo("https://api.example/v1/compte/pseudo"));
            Assert.That(tentative.Requetes[0].Entetes["Authorization"], Is.EqualTo("Bearer jeton-a"));
        }

        [Test]
        public void Un_enregistrement_refuse_rend_son_code_sans_se_rejouer()
        {
            tentative.Statut = 409;
            tentative.Corps = @"{""detail"":{""code"":""pseudo_indisponible""}}";

            var issue = Demander(compte => compte.ChoisirLePseudo("Alex"));

            Assert.That(issue.Echange.Raison, Is.EqualTo("pseudo_indisponible"));
            Assert.That(tentative.Envoyes.Count, Is.EqualTo(1));
        }

        // Le 401 précède l'écriture : il se rejoue une fois avec un jeton forcé, comme sur toute route à
        // jeton (ADR backend-11, « Décision », point 3).
        [Test]
        public void Un_enregistrement_non_authentifie_se_rejoue_une_seule_fois()
        {
            tentative.Statut = 401;

            var issue = Demander(compte => compte.ChoisirLePseudo("Alex"));

            Assert.That(issue.SansJeton, Is.InstanceOf<SessionPerdue>());
            Assert.That(tentative.Envoyes.Count, Is.EqualTo(2));
        }
    }
}
