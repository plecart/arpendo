using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// L'échange authentifié sur un faux relais (ADR backend-11, « Décision », point 3) : sur un 401,
    /// un jeton forcé et une seule nouvelle tentative, puis la session perdue ; sans jeton, la réponse
    /// du relais telle quelle, sans requête. Chaque cas compte les appels au relais et à la requête.
    /// Le relais et la requête rendent des tâches déjà terminées : l'échange l'est aussi au retour.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class EchangeAuthentifieTests
    {
        // Le relais : ses réponses à JetonAcces, dans l'ordre, et la valeur de forcer à chaque appel.
        sealed class FauxRelais : IRelaisDeSession
        {
            readonly Queue<ReponseDuRelais> jetons;

            public FauxRelais(params ReponseDuRelais[] jetons)
            {
                this.jetons = new Queue<ReponseDuRelais>(jetons);
            }

            public List<bool> Forces { get; } = new List<bool>();

            public Task<ReponseDuRelais> JetonAcces(bool forcer)
            {
                Forces.Add(forcer);
                return Task.FromResult(jetons.Dequeue());
            }

            public Task<ReponseDuRelais> SeConnecter() => throw new NotSupportedException();

            public Task<ReponseDuRelais> SeDeconnecter() => throw new NotSupportedException();

            public Task<ReponseDuRelais> SupprimerCompte() => throw new NotSupportedException();
        }

        // La requête : ses échanges, dans l'ordre, et le jeton reçu à chaque appel.
        sealed class FausseRequete
        {
            readonly Queue<EchangeClasse> echanges;

            public FausseRequete(params EchangeClasse[] echanges)
            {
                this.echanges = new Queue<EchangeClasse>(echanges);
            }

            public List<string> Jetons { get; } = new List<string>();

            public Task<EchangeClasse> Envoyer(string jeton)
            {
                Jetons.Add(jeton);
                return Task.FromResult(echanges.Dequeue());
            }
        }

        static EchangeClasse Reponse(int statut, string corps = null) =>
            ClassificationDesEchanges.ClasserLaReponse(statut, null, corps == null ? null : Encoding.UTF8.GetBytes(corps));

        static EchangeClasse Refus401(string code) => Reponse(401, @"{""detail"":{""code"":""" + code + @"""}}");

        static IssueAuthentifiee Echanger(FauxRelais relais, FausseRequete requete)
        {
            var echange = EchangeAuthentifie.Echanger(relais, requete.Envoyer);
            Assert.That(echange.IsCompleted, Is.True);
            return echange.Result;
        }

        // Un succès, et les issues qui ne sont pas un 401 : elles ne forcent aucun jeton.
        [TestCase(200, IssueDEchange.Succes)]
        [TestCase(403, IssueDEchange.Interdit)]
        [TestCase(426, IssueDEchange.MiseAJourRequise)]
        [TestCase(500, IssueDEchange.ErreurServeur)]
        public void Un_echange_sans_401_est_rendu_sans_jeton_force(int statut, IssueDEchange issue)
        {
            var relais = new FauxRelais(new Jeton("jeton-a", 1));
            var requete = new FausseRequete(Reponse(statut, "{}"));

            var resultat = Echanger(relais, requete);

            Assert.That(resultat.Echange.Issue, Is.EqualTo(issue));
            Assert.That(resultat.SansJeton, Is.Null);
            Assert.That(relais.Forces, Is.EqualTo(new[] { false }));
            Assert.That(requete.Jetons, Is.EqualTo(new[] { "jeton-a" }));
        }

        [Test]
        public void Un_401_force_un_jeton_et_rejoue_la_requete_qui_reussit()
        {
            var relais = new FauxRelais(new Jeton("jeton-a", 1), new Jeton("jeton-b", 2));
            var requete = new FausseRequete(Refus401("jeton_invalide"), Reponse(200, "{}"));

            var resultat = Echanger(relais, requete);

            Assert.That(resultat.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            Assert.That(resultat.SansJeton, Is.Null);
            Assert.That(relais.Forces, Is.EqualTo(new[] { false, true }));
            Assert.That(requete.Jetons, Is.EqualTo(new[] { "jeton-a", "jeton-b" }));
        }

        // Le code du second 401, s'il est une raison de perte — les cinq codes du serveur et
        // stockage —, et session_inconnue sinon : sans code, ou d'un code qui n'en est pas une.
        [TestCase("session_remplacee", "session_remplacee")]
        [TestCase("session_inconnue", "session_inconnue")]
        [TestCase("session_expiree", "session_expiree")]
        [TestCase("session_fermee", "session_fermee")]
        [TestCase("compte_banni", "compte_banni")]
        [TestCase("stockage", "stockage")]
        [TestCase("jeton_invalide", "session_inconnue")]
        [TestCase(null, "session_inconnue")]
        public void Un_second_401_perd_la_session_sans_troisieme_tentative(string code, string raison)
        {
            var relais = new FauxRelais(new Jeton("jeton-a", 1), new Jeton("jeton-b", 2));
            var requete = new FausseRequete(Refus401("jeton_invalide"), code == null ? Reponse(401) : Refus401(code));

            var resultat = Echanger(relais, requete);

            Assert.That(resultat.Echange, Is.Null);
            Assert.That(resultat.SansJeton, Is.InstanceOf<SessionPerdue>());
            Assert.That(((SessionPerdue)resultat.SansJeton).Raison, Is.EqualTo(raison));
            Assert.That(relais.Forces, Is.EqualTo(new[] { false, true }));
            Assert.That(requete.Jetons, Is.EqualTo(new[] { "jeton-a", "jeton-b" }));
        }

        // Chaque réponse de JetonAcces qui n'est pas un jeton, et un échec interne.
        static readonly ReponseDuRelais[] SansJeton =
        {
            new AucuneSession(),
            new SessionPerdue("session_remplacee"),
            new JetonIndisponible(IssueDEchange.PasDeReseau),
            new MiseAJourRequise(),
            new Echec("interne"),
        };

        [TestCaseSource(nameof(SansJeton))]
        public void Sans_jeton_la_reponse_du_relais_est_rendue_sans_requete(ReponseDuRelais reponse)
        {
            var relais = new FauxRelais(reponse);
            var requete = new FausseRequete();

            var resultat = Echanger(relais, requete);

            Assert.That(resultat.SansJeton, Is.SameAs(reponse));
            Assert.That(resultat.Echange, Is.Null);
            Assert.That(relais.Forces, Is.EqualTo(new[] { false }));
            Assert.That(requete.Jetons, Is.Empty);
        }

        [TestCaseSource(nameof(SansJeton))]
        public void Sans_jeton_force_apres_un_401_la_reponse_du_relais_est_rendue_sans_nouvelle_requete(ReponseDuRelais reponse)
        {
            var relais = new FauxRelais(new Jeton("jeton-a", 1), reponse);
            var requete = new FausseRequete(Refus401("jeton_invalide"));

            var resultat = Echanger(relais, requete);

            Assert.That(resultat.SansJeton, Is.SameAs(reponse));
            Assert.That(resultat.Echange, Is.Null);
            Assert.That(relais.Forces, Is.EqualTo(new[] { false, true }));
            Assert.That(requete.Jetons, Is.EqualTo(new[] { "jeton-a" }));
        }
    }
}
