using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Le bandeau de la carte, sans jeton puis ouverte, cas par cas (spec UX §2.4, et §3.2, « États »).
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class BandeauDeLaCarteTests
    {
        const ConditionDuBandeau Reseau = ConditionDuBandeau.PasDeReseau;
        const ConditionDuBandeau Serveur = ConditionDuBandeau.ServeurInjoignable;

        // Un 401 rejoué est une session perdue, telle qu'EchangeAuthentifie la rend.
        static readonly Dictionary<IssueDEchange, ConditionDuBandeau?> ParIssue = new Dictionary<IssueDEchange, ConditionDuBandeau?>
        {
            [IssueDEchange.Succes] = null,
            [IssueDEchange.ReponseInvalide] = Serveur,
            [IssueDEchange.NonAuthentifie] = null,
            [IssueDEchange.Interdit] = Serveur,
            [IssueDEchange.CompteBanni] = null,
            [IssueDEchange.MiseAJourRequise] = null,
            [IssueDEchange.TropDeRequetes] = Serveur,
            [IssueDEchange.ErreurServeur] = Serveur,
            [IssueDEchange.AutreStatut] = Serveur,
            [IssueDEchange.DelaiDepasse] = Serveur,
            [IssueDEchange.PasDeReseau] = Reseau,
            [IssueDEchange.ServeurInjoignable] = Serveur,
        };

        // Les trois dernières sont hors du contrat de JetonAcces : un serveur injoignable, comme au
        // démarrage (EchecDEtape).
        static readonly Dictionary<ReponseDuRelais, ConditionDuBandeau?> ParReponse = new Dictionary<ReponseDuRelais, ConditionDuBandeau?>
        {
            [new AucuneSession()] = null,
            [new SessionPerdue(NomsDuPont.Raisons.SessionRemplacee)] = null,
            [new SessionPerdue(NomsDuPont.Raisons.CompteBanni)] = null,
            [new MiseAJourRequise()] = null,
            [new JetonIndisponible(IssueDEchange.PasDeReseau)] = Reseau,
            [new Echec(NomsDuPont.CodesDuPont.Interne)] = Serveur,
            [new SessionOuverte("jeton", 1, "compte", null, null)] = Serveur,
            [new Annule()] = Serveur,
            [new Fait()] = Serveur,
        };

        static IEnumerable<IssueDEchange> ToutesLesIssues => Enum.GetValues(typeof(IssueDEchange)).Cast<IssueDEchange>();

        static IEnumerable<ReponseDuRelais> Reponses => ParReponse.Keys;

        static ConditionDuBandeau? Apres(IssueAuthentifiee echec) =>
            BandeauDeLaCarte.Condition(reseauAbsent: false, demandeEnException: false, echec);

        // Une issue ajoutée à l'énumération sans être classée ici rougit : ParIssue ne l'a pas.
        [TestCaseSource(nameof(ToutesLesIssues))]
        public void L_issue_de_l_echange_choisit_le_bandeau(IssueDEchange issue)
        {
            Assert.That(Apres(Issues.De(issue)), Is.EqualTo(ParIssue[issue]));
        }

        [TestCaseSource(nameof(Reponses))]
        public void La_reponse_du_relais_choisit_le_bandeau(ReponseDuRelais reponse)
        {
            Assert.That(Apres(Issues.De(reponse)), Is.EqualTo(ParReponse[reponse]));
        }

        // La session est gardée, quelle que soit l'issue qui retient le jeton d'accès.
        [TestCaseSource(nameof(ToutesLesIssues))]
        public void Un_jeton_d_acces_indisponible_dit_le_reseau_ou_le_serveur(IssueDEchange issue)
        {
            Assert.That(Apres(Issues.De(new JetonIndisponible(issue))), Is.EqualTo(issue == IssueDEchange.PasDeReseau ? Reseau : Serveur));
        }

        // Un Jeton n'est jamais une issue sans jeton ; toute autre réponse a son cas ci-dessus.
        [Test]
        public void Chaque_reponse_du_relais_hors_du_jeton_est_classee()
        {
            var types = typeof(ReponseDuRelais).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && type != typeof(Jeton));

            Assert.That(ParReponse.Keys.Select(reponse => reponse.GetType()).Distinct(), Is.EquivalentTo(types));
        }

        [Test]
        public void Rien_n_a_echoue_aucun_bandeau()
        {
            Assert.That(Apres(null), Is.Null);
        }

        // Le client reprend sans fin l'absence de réseau : la demande reste en vol, et son échec
        // n'arrive pas. Ce que dit la demande d'avant est alors périmé.
        [Test]
        public void Le_reseau_absent_l_emporte_sur_ce_qui_l_a_precede()
        {
            foreach (var echec in new[] { null, Issues.De(IssueDEchange.ErreurServeur), Issues.De(new AucuneSession()) })
                foreach (var enException in new[] { false, true })
                    Assert.That(BandeauDeLaCarte.Condition(reseauAbsent: true, enException, echec), Is.EqualTo(Reseau));
        }

        // Le dernier échec est alors celui d'une demande plus ancienne (JetonDeCarte.DernierEchec).
        [Test]
        public void Une_exception_est_un_serveur_injoignable_quel_que_soit_l_echec_d_avant()
        {
            foreach (var echec in new[] { null, Issues.De(IssueDEchange.PasDeReseau), Issues.De(new AucuneSession()) })
                Assert.That(BandeauDeLaCarte.Condition(reseauAbsent: false, demandeEnException: true, echec), Is.EqualTo(Serveur));
        }

        [TestCase(true, Serveur)]
        [TestCase(false, null)]
        public void Carte_ouverte_seul_un_refus_de_Mapbox_se_dit(bool enRefus, ConditionDuBandeau? condition)
        {
            Assert.That(BandeauDeLaCarte.ConditionCarteOuverte(enRefus), Is.EqualTo(condition));
        }
    }
}
