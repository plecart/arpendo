using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// La machine du contrôle de version. Ses cas viennent des tests Flutter du démarrage (ADR
    /// client-07, « Démarrage et version ») ; les bornes du succès 2xx et du seuil 426 sont celles de
    /// la classification des échanges, qui lui donne son entrée. Ce fichier tourne par
    /// <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR
    /// client-03, décision 2).
    /// </summary>
    public class ControleDeVersionTests
    {
        [Test]
        public void Une_reponse_426_exige_la_mise_a_jour()
        {
            Assert.That(ControleDeVersion.ApresLaReponse(IssueDEchange.MiseAJourRequise), Is.EqualTo(EtatDuDemarrage.MiseAJourRequise));
        }

        // Le contrôle ne lit pas le corps : un 2xx accepte la version, que son corps soit un objet
        // JSON ou non.
        [TestCase(IssueDEchange.Succes)]
        [TestCase(IssueDEchange.ReponseInvalide)]
        public void Une_reponse_2xx_accepte_la_version_quel_que_soit_son_corps(IssueDEchange issue)
        {
            Assert.That(ControleDeVersion.ApresLaReponse(issue), Is.EqualTo(EtatDuDemarrage.VersionAcceptee));
        }

        // Les pannes de transport, puis chaque refus et erreur du serveur.
        [TestCase(IssueDEchange.PasDeReseau)]
        [TestCase(IssueDEchange.ServeurInjoignable)]
        [TestCase(IssueDEchange.DelaiDepasse)]
        [TestCase(IssueDEchange.ErreurServeur)]
        [TestCase(IssueDEchange.AutreStatut)]
        [TestCase(IssueDEchange.TropDeRequetes)]
        [TestCase(IssueDEchange.NonAuthentifie)]
        [TestCase(IssueDEchange.Interdit)]
        [TestCase(IssueDEchange.CompteBanni)]
        public void Toute_autre_issue_rend_le_serveur_injoignable(IssueDEchange issue)
        {
            Assert.That(ControleDeVersion.ApresLaReponse(issue), Is.EqualTo(EtatDuDemarrage.Injoignable));
        }

        [Test]
        public void Reessayer_depuis_injoignable_repasse_par_l_attente_qui_relance_le_controle()
        {
            Assert.That(ControleDeVersion.Reessayer(EtatDuDemarrage.Injoignable), Is.EqualTo(EtatDuDemarrage.Attente));
        }

        [TestCase(EtatDuDemarrage.Attente)]
        [TestCase(EtatDuDemarrage.MiseAJourRequise)]
        [TestCase(EtatDuDemarrage.VersionAcceptee)]
        public void Reessayer_laisse_tout_autre_etat_tel_quel(EtatDuDemarrage etat)
        {
            Assert.That(ControleDeVersion.Reessayer(etat), Is.EqualTo(etat));
        }
    }
}
