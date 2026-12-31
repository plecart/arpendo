using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Tests.Compte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// Ce que l'écran Jeu fait de chaque issue d'un échange authentifié, toutes formes comptées : celles d'une session
    /// perdue par raison, celles du relais sans jeton, et celles du serveur, un second 401 compris.
    /// Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient au sous-ensemble de
    /// NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class SessionEnPartieTests
    {
        const string Generique = "bandeauSessionPerdue", AutreTelephone = "bandeauSessionRemplacee";

        // Le nom de la forme, le texte de son bandeau, et si l'écran Jeu rend la main à la séquence de démarrage.
        static readonly Dictionary<string, (string Texte, bool RendLaMain)> Attendus = new Dictionary<string, (string, bool)>
        {
            ["sessionPerdue(session_remplacee)"] = (AutreTelephone, false),
            ["sessionPerdue(session_inconnue)"] = (Generique, false),
            ["sessionPerdue(session_expiree)"] = (Generique, false),
            ["sessionPerdue(session_fermee)"] = (Generique, false),
            ["sessionPerdue(stockage)"] = (Generique, false),
            ["sessionPerdue(raison_a_venir)"] = (Generique, false),
            ["sessionPerdue(compte_banni)"] = (null, true),
            ["aucuneSession"] = (null, true),
            ["miseAJourRequise"] = (null, true),
            [nameof(IssueDEchange.CompteBanni)] = (null, true),
            [nameof(IssueDEchange.MiseAJourRequise)] = (null, true),
        };

        // Un 401 du serveur, rejoué une fois, est la session perdue de sa raison : il n'a pas de forme à lui.
        static IEnumerable<(string Forme, IssueAuthentifiee Issue)> Formes() =>
            NomsDuPont.Raisons.Toutes.Append("raison_a_venir").Select(raison => (ReponseDuRelais)new SessionPerdue(raison))
                .Concat(Issues.SansJeton.Select(cas => cas.Reponse).Where(reponse => !(reponse is SessionPerdue)))
                .Select(reponse => (reponse.ToString(), Issues.De(reponse)))
                .Concat(Enum.GetValues(typeof(IssueDEchange)).Cast<IssueDEchange>().Where(issue => issue != IssueDEchange.NonAuthentifie)
                    .Select(issue => (issue.ToString(), Issues.De(issue))));

        public static IEnumerable<object[]> Cas() => Formes().Select(cas => new object[] { cas.Forme, cas.Issue });

        [TestCaseSource(nameof(Cas))]
        public void Chaque_forme_a_son_bandeau_rend_la_main_ou_ne_change_rien(string forme, IssueAuthentifiee issue)
        {
            var (texte, rendLaMain) = Attendus.TryGetValue(forme, out var attendu) ? attendu : (null, false);

            Assert.That(SessionEnPartie.TexteDuBandeau(issue), Is.EqualTo(texte));
            Assert.That(SessionEnPartie.RendLaMain(issue), Is.EqualTo(rendLaMain));
        }

        [Test]
        public void Chaque_forme_attendue_est_essayee_et_chaque_reponse_du_relais_en_a_une()
        {
            Assert.That(Attendus.Keys.Except(Formes().Select(cas => cas.Forme)), Is.Empty);

            var reponses = typeof(ReponseDuRelais).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ReponseDuRelais)) && type != typeof(Jeton));
            Assert.That(reponses.Except(Issues.SansJeton.Select(cas => cas.Reponse.GetType())), Is.Empty);
        }

        [TestCase("session_remplacee", AutreTelephone)]
        [TestCase("session_expiree", Generique)]
        [TestCase("jeton_invalide", Generique)]
        public void Un_second_401_a_le_bandeau_de_sa_raison(string code, string texte)
        {
            Assert.That(SessionEnPartie.TexteDuBandeau(Issues.Refus(401, code)), Is.EqualTo(texte));
        }
    }
}
