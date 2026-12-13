using Arpendo.Domaine.Demarrage;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Demarrage
{
    /// <summary>
    /// La machine du contrôle de version. Ses cas viennent des tests Flutter du démarrage (ADR
    /// client-07, « Démarrage et version »), plus les bornes du succès 2xx et du seuil 426. Ce
    /// fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ControleDeVersionTests
    {
        [Test]
        public void Une_reponse_426_exige_la_mise_a_jour()
        {
            Assert.That(ControleDeVersion.ApresLaReponse(426), Is.EqualTo(EtatDuDemarrage.MiseAJourRequise));
        }

        [TestCase(200)]
        [TestCase(204)]
        [TestCase(299)]
        public void Une_reponse_2xx_accepte_la_version(int statut)
        {
            Assert.That(ControleDeVersion.ApresLaReponse(statut), Is.EqualTo(EtatDuDemarrage.VersionAcceptee));
        }

        // Aucune réponse (hors ligne, serveur injoignable, délai dépassé), une erreur HTTP, et les
        // bornes du succès et du seuil 426.
        [TestCase(null)]
        [TestCase(503)]
        [TestCase(500)]
        [TestCase(404)]
        [TestCase(199)]
        [TestCase(300)]
        [TestCase(425)]
        [TestCase(427)]
        public void Toute_autre_issue_rend_le_serveur_injoignable(int? statut)
        {
            Assert.That(ControleDeVersion.ApresLaReponse(statut), Is.EqualTo(EtatDuDemarrage.Injoignable));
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
