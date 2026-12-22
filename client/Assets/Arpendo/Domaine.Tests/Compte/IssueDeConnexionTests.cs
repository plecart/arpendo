using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>Ce que l'écran Connexion fait de chaque réponse de <c>SeConnecter</c>.</summary>
    public class IssueDeConnexionTests
    {
        // Les codes d'erreur que le serveur rend sur /v1/auth/nonce et /v1/auth/google, relevés dans
        // api/src le 22 décembre 2026.
        static readonly Dictionary<string, IssueDeConnexion> DuServeur = new Dictionary<string, IssueDeConnexion>
        {
            ["compte_banni"] = IssueDeConnexion.CompteBanni,
            ["id_token_invalide"] = IssueDeConnexion.Echec,
            ["google_injoignable"] = IssueDeConnexion.ServeurInjoignable,
            ["trop_de_requetes"] = IssueDeConnexion.ServeurInjoignable,
            ["mise_a_jour_requise"] = IssueDeConnexion.MiseAJourRequise,
            ["build_invalide"] = IssueDeConnexion.Echec,
            ["requete_invalide"] = IssueDeConnexion.Echec,
            ["corps_trop_volumineux"] = IssueDeConnexion.Echec,
        };

        // Sans code du serveur, le nom de l'issue de l'échange.
        static readonly Dictionary<string, IssueDeConnexion> DeLEchange = new Dictionary<string, IssueDeConnexion>
        {
            ["Succes"] = IssueDeConnexion.Echec,
            ["ReponseInvalide"] = IssueDeConnexion.Echec,
            ["NonAuthentifie"] = IssueDeConnexion.Echec,
            ["Interdit"] = IssueDeConnexion.Echec,
            ["CompteBanni"] = IssueDeConnexion.CompteBanni,
            ["MiseAJourRequise"] = IssueDeConnexion.MiseAJourRequise,
            ["TropDeRequetes"] = IssueDeConnexion.ServeurInjoignable,
            ["ErreurServeur"] = IssueDeConnexion.ServeurInjoignable,
            ["AutreStatut"] = IssueDeConnexion.Echec,
            ["DelaiDepasse"] = IssueDeConnexion.ServeurInjoignable,
            ["PasDeReseau"] = IssueDeConnexion.PasDeReseau,
            ["ServeurInjoignable"] = IssueDeConnexion.ServeurInjoignable,
        };

        static readonly Dictionary<string, IssueDeConnexion> DuTelephone = new Dictionary<string, IssueDeConnexion>
        {
            ["aucune_session"] = IssueDeConnexion.Echec,
            ["mise_a_jour_requise"] = IssueDeConnexion.MiseAJourRequise,
            ["stockage"] = IssueDeConnexion.Echec,
            ["interne"] = IssueDeConnexion.Echec,
            ["credential_manager"] = IssueDeConnexion.Echec,
            ["aucun_compte_google"] = IssueDeConnexion.Echec,
        };

        static readonly TestCaseData[] Codes = DuServeur.Concat(DeLEchange).Concat(DuTelephone)
            .GroupBy(ligne => ligne.Key).Select(lignes => new TestCaseData(lignes.Key, lignes.First().Value)).ToArray();

        [TestCaseSource(nameof(Codes))]
        [TestCase("code_inconnu", IssueDeConnexion.Echec)]
        [TestCase("", IssueDeConnexion.Echec)]
        [TestCase(null, IssueDeConnexion.Echec)]
        public void Un_echec_se_lit_a_son_code(string code, IssueDeConnexion attendue)
        {
            Assert.That(LectureDeLaConnexion.Lire(new Echec(code)), Is.EqualTo(attendue));
        }

        [Test]
        public void Chaque_nom_d_issue_et_chaque_code_du_telephone_a_sa_ligne()
        {
            Assert.That(DeLEchange.Keys, Is.EquivalentTo(Enum.GetNames(typeof(IssueDEchange))));
            var constantes = new[] { typeof(NomsDuPont.Codes), typeof(NomsDuPont.CodesDuPont) }
                .SelectMany(groupe => groupe.GetFields(BindingFlags.Public | BindingFlags.Static)).Select(champ => (string)champ.GetValue(null)).Distinct();
            Assert.That(DuTelephone.Keys, Is.EquivalentTo(constantes));
        }

        static readonly TestCaseData[] Reponses =
        {
            new TestCaseData(new SessionOuverte("jeton", 1, "compte", null, null), IssueDeConnexion.Ouverte),
            new TestCaseData(new Annule(), IssueDeConnexion.Annulee),
            // Hors du contrat de SeConnecter.
            new TestCaseData(new Jeton("jeton", 1), IssueDeConnexion.Echec),
            new TestCaseData(new AucuneSession(), IssueDeConnexion.Echec),
            new TestCaseData(new SessionPerdue("compte_banni"), IssueDeConnexion.Echec),
            new TestCaseData(new JetonIndisponible(IssueDEchange.PasDeReseau), IssueDeConnexion.Echec),
            new TestCaseData(new MiseAJourRequise(), IssueDeConnexion.Echec),
            new TestCaseData(new Fait(), IssueDeConnexion.Echec),
            new TestCaseData(null, IssueDeConnexion.Echec),
        };

        [TestCaseSource(nameof(Reponses))]
        public void Toute_autre_reponse_se_lit_a_son_type(ReponseDuRelais reponse, IssueDeConnexion attendue)
        {
            Assert.That(LectureDeLaConnexion.Lire(reponse), Is.EqualTo(attendue));
        }

        [Test]
        public void Chaque_reponse_du_relais_a_sa_ligne()
        {
            var types = typeof(ReponseDuRelais).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && type != typeof(Echec));
            Assert.That(Reponses.Select(ligne => ligne.Arguments[0]?.GetType()).Where(type => type != null), Is.EquivalentTo(types));
        }
    }
}
