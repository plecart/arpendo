using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Où mène chaque réponse de <c>SupprimerCompte</c> (issue #191, décisions 3, 4 et 15). Chaque table donne
    /// l'issue par son texte, celui de <see cref="Decrire"/> : l'écran et ce qu'il porte, ou le message de la boîte.
    /// </summary>
    public class LectureDeLaSuppressionTests
    {
        const string Supprime = "Connexion, compteSupprime";
        const string Perdue = "Connexion, bandeauSessionPerdue";
        const string Remplacee = "Connexion, bandeauSessionRemplacee";
        const string Banni = "Connexion, modale";
        const string Connexion = "Connexion";
        const string MiseAJour = "MiseAJour";
        const string SansReseau = "confirmationPasDeReseau";
        const string Injoignable = "attenteServeurInjoignable";

        // Les codes d'erreur que le serveur rend sur DELETE /v1/compte, et sur le rafraîchissement qui peut le
        // précéder, relevés dans api/src le 1er janvier 2027.
        static readonly Dictionary<string, string> DuServeur = new Dictionary<string, string>
        {
            ["session_inconnue"] = Supprime,
            ["session_remplacee"] = Remplacee,
            ["session_fermee"] = Perdue,
            ["session_expiree"] = Perdue,
            ["compte_banni"] = Banni,
            ["jeton_invalide"] = Injoignable,
            ["trop_de_requetes"] = Injoignable,
            ["mise_a_jour_requise"] = MiseAJour,
            ["build_invalide"] = Injoignable,
            ["requete_invalide"] = Injoignable,
            ["corps_trop_volumineux"] = Injoignable,
        };

        // Sans code du serveur, le nom de l'issue de l'échange.
        static readonly Dictionary<string, string> DeLEchange = new Dictionary<string, string>
        {
            ["Succes"] = Injoignable,
            ["ReponseInvalide"] = Injoignable,
            ["NonAuthentifie"] = Injoignable,
            ["Interdit"] = Injoignable,
            ["CompteBanni"] = Banni,
            ["MiseAJourRequise"] = MiseAJour,
            ["TropDeRequetes"] = Injoignable,
            ["ErreurServeur"] = Injoignable,
            ["AutreStatut"] = Injoignable,
            ["DelaiDepasse"] = Injoignable,
            ["PasDeReseau"] = SansReseau,
            ["ServeurInjoignable"] = Injoignable,
        };

        static readonly Dictionary<string, string> DuTelephone = new Dictionary<string, string>
        {
            ["aucune_session"] = Connexion,
            ["mise_a_jour_requise"] = MiseAJour,
            ["stockage"] = Perdue,
            ["interne"] = Injoignable,
            ["credential_manager"] = Injoignable,
            ["aucun_compte_google"] = Injoignable,
        };

        static readonly Dictionary<string, string> DUnePerte = new Dictionary<string, string>
        {
            ["session_remplacee"] = Remplacee,
            ["session_inconnue"] = Supprime,
            ["session_expiree"] = Perdue,
            ["session_fermee"] = Perdue,
            ["compte_banni"] = Banni,
            ["stockage"] = Perdue,
        };

        // Un code de deux tables n'a qu'une ligne, sauf si elles se contredisent.
        static readonly TestCaseData[] Codes = DuServeur.Concat(DeLEchange).Concat(DuTelephone).Concat(DUnePerte)
            .Distinct().Select(ligne => new TestCaseData(ligne.Key, ligne.Value)).ToArray();

        static string Decrire(IssueDeSuppression issue)
        {
            Assert.That(issue.Arret == null, Is.Not.EqualTo(issue.Message == null), "un arrêt ou un message, jamais les deux");
            if (issue.Arret == null)
                return issue.Message;
            var portes = new[] { issue.Arret.BandeauDeSessionPerdue, issue.Arret.ModaleDuCompteBanni ? "modale" : null, issue.Arret.MessageDeConnexion };
            return string.Join(", ", portes.Where(porte => porte != null).Prepend(issue.Arret.Ecran.ToString()));
        }

        static void Verifier(ReponseDuRelais reponse, string attendue)
        {
            Assert.That(Decrire(LectureDeLaSuppression.Lire(reponse)), Is.EqualTo(attendue));
            Assert.That(LectureDeLaSuppression.SessionMorte(reponse), Is.EqualTo(reponse is Fait || reponse is Echec echec && Mortes.Contains(echec.Code)));
        }

        [TestCaseSource(nameof(Codes))]
        [TestCase("code_inconnu", Injoignable)]
        [TestCase("", Injoignable)]
        [TestCase(null, Injoignable)]
        public void Un_echec_mene_ou_le_dit_son_code(string code, string attendue)
        {
            Verifier(new Echec(code), attendue);
        }

        // Les codes qui disent la session morte (issue #191, décisions 3 et 16) : rien n'est nettoyé d'un compte banni.
        static readonly string[] Mortes = { "session_inconnue", "session_remplacee", "session_expiree", "session_fermee", "stockage", "aucune_session" };

        static IEnumerable<string> Constantes(params Type[] groupes) => groupes
            .SelectMany(groupe => groupe.GetFields(BindingFlags.Public | BindingFlags.Static)).Select(champ => (string)champ.GetValue(null)).Distinct();

        [Test]
        public void Chaque_nom_d_issue_chaque_code_du_telephone_et_chaque_raison_a_sa_ligne()
        {
            Assert.That(DeLEchange.Keys, Is.EquivalentTo(Enum.GetNames(typeof(IssueDEchange))));
            Assert.That(DuTelephone.Keys, Is.EquivalentTo(Constantes(typeof(NomsDuPont.Codes), typeof(NomsDuPont.CodesDuPont))));
            Assert.That(DUnePerte.Keys, Is.EquivalentTo(Constantes(typeof(NomsDuPont.Raisons))));
        }

        static readonly TestCaseData[] Reponses =
        {
            new TestCaseData(new Fait(), Supprime),
            // Hors du contrat de SupprimerCompte.
            new TestCaseData(new SessionOuverte("jeton", 1, "compte", null, null), Injoignable),
            new TestCaseData(new Annule(), Injoignable),
            new TestCaseData(new Jeton("jeton", 1), Injoignable),
            new TestCaseData(new AucuneSession(), Injoignable),
            new TestCaseData(new SessionPerdue("session_inconnue"), Injoignable),
            new TestCaseData(new JetonIndisponible(IssueDEchange.PasDeReseau), Injoignable),
            new TestCaseData(new MiseAJourRequise(), Injoignable),
            new TestCaseData(null, Injoignable),
        };

        [TestCaseSource(nameof(Reponses))]
        public void Toute_autre_reponse_se_lit_a_son_type(ReponseDuRelais reponse, string attendue)
        {
            Verifier(reponse, attendue);
        }

        [Test]
        public void Chaque_reponse_du_relais_a_sa_ligne()
        {
            var types = typeof(ReponseDuRelais).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && type != typeof(Echec));
            Assert.That(Reponses.Select(ligne => ligne.Arguments[0]?.GetType()).Where(type => type != null), Is.EquivalentTo(types));
        }

        [Test]
        public void Chaque_message_de_la_boite_a_son_texte()
        {
            var messages = Codes.Select(ligne => LectureDeLaSuppression.Lire(new Echec((string)ligne.Arguments[0])).Message).Where(message => message != null).Distinct();

            Assert.That(messages, Is.EquivalentTo(new[] { SansReseau, Injoignable }));
            Assert.That(messages.Where(message => !Textes.Fr.ContainsKey(message)), Is.Empty);
        }
    }
}
