using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Les réponses du relais de session : la lecture d'un rappel de <c>Pont</c>, tel que
    /// <c>AndroidJavaProxy</c> le livre — son nom et ses arguments, une chaîne Java en
    /// <c>string</c>, un <c>Long</c> en <c>long</c>, un <c>null</c> Java en <c>null</c> —, leur texte,
    /// qui ne porte jamais un jeton, et le rangement des raisons d'une session perdue (ADR
    /// backend-11, « Décision », points 2, 3 et 7). Les noms des rappels sont écrits en littéraux,
    /// dans l'orthographe de <c>Rappel.kt</c>. Ce fichier tourne par <c>dotnet test</c> et en
    /// EditMode : il s'en tient au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ReponseDuRelaisTests
    {
        // Chaque rappel de Rappel.kt, ses arguments, et le texte de la réponse lue.
        static readonly object[] Rappels =
        {
            new object[] { "sessionOuverte", new object[] { "jeton-a", 1700000900L, "compte-1", "Alex", "joueur@example.com" }, "sessionOuverte(compte=compte-1, pseudo=Alex)" },
            new object[] { "sessionOuverte", new object[] { "jeton-a", 1700000900L, "compte-1", null, null }, "sessionOuverte(compte=compte-1, pseudo=aucun)" },
            new object[] { "annule", new object[0], "annule" },
            new object[] { "echec", new object[] { "credential_manager" }, "echec(credential_manager)" },
            new object[] { "jeton", new object[] { "jeton-a", 1700000900L }, "jeton(exp=1700000900)" },
            new object[] { "aucuneSession", new object[0], "aucuneSession" },
            new object[] { "sessionPerdue", new object[] { "session_remplacee" }, "sessionPerdue(session_remplacee)" },
            new object[] { "reseau", new object[] { "PasDeReseau" }, "reseau(PasDeReseau)" },
            new object[] { "miseAJourRequise", new object[0], "miseAJourRequise" },
            new object[] { "fait", new object[0], "fait" },
        };

        [TestCaseSource(nameof(Rappels))]
        public void Un_rappel_se_lit_en_la_reponse_de_meme_nom(string rappel, object[] arguments, string texte)
        {
            Assert.That(ReponseDuRelais.DuRappel(rappel, arguments).ToString(), Is.EqualTo(texte));
        }

        [Test]
        public void Une_session_ouverte_porte_le_jeton_son_echeance_le_compte_et_l_adresse()
        {
            var reponse = (SessionOuverte)ReponseDuRelais.DuRappel("sessionOuverte", new object[] { "jeton-a", 1700000900L, "compte-1", "Alex", "joueur@example.com" });

            Assert.That(reponse.Jeton, Is.EqualTo("jeton-a"));
            Assert.That(reponse.Exp, Is.EqualTo(1700000900L));
            Assert.That(reponse.CompteId, Is.EqualTo("compte-1"));
            Assert.That(reponse.Pseudo, Is.EqualTo("Alex"));
            Assert.That(reponse.Adresse, Is.EqualTo("joueur@example.com"));
        }

        [Test]
        public void Un_jeton_porte_sa_valeur_et_son_echeance()
        {
            var reponse = (Jeton)ReponseDuRelais.DuRappel("jeton", new object[] { "jeton-a", 1700000900L });

            Assert.That(reponse.Valeur, Is.EqualTo("jeton-a"));
            Assert.That(reponse.Exp, Is.EqualTo(1700000900L));
        }

        [Test]
        public void Une_panne_porte_l_issue_de_l_echange()
        {
            var reponse = (JetonIndisponible)ReponseDuRelais.DuRappel("reseau", new object[] { "TropDeRequetes" });

            Assert.That(reponse.Issue, Is.EqualTo(IssueDEchange.TropDeRequetes));
        }

        // Une méthode que Java appelle sur tout objet, ou un nom qu'aucun rappel ne porte : ce n'est
        // pas une réponse, et AndroidJavaProxy la traite lui-même.
        [TestCase("toString")]
        [TestCase("hashCode")]
        [TestCase("Jeton")]
        [TestCase("")]
        [TestCase(null)]
        public void Un_nom_qui_n_est_pas_un_rappel_ne_se_lit_pas(string nom)
        {
            Assert.That(ReponseDuRelais.DuRappel(nom, new object[0]), Is.Null);
        }

        // Un argument manquant, de trop, d'un autre type, un Long devenu Integer, une issue inconnue ou
        // donnée par son numéro, aucun tableau.
        static readonly object[] RappelsIllisibles =
        {
            new object[] { "jeton", new object[] { "jeton-a" } },
            new object[] { "echec", new object[] { "stockage", "de trop" } },
            new object[] { "fait", new object[] { "de trop" } },
            new object[] { "jeton", new object[] { "jeton-a", 1700000900 } },
            new object[] { "jeton", new object[] { "jeton-a", null } },
            new object[] { "sessionOuverte", new object[0] },
            new object[] { "sessionPerdue", new object[] { 42L } },
            new object[] { "echec", null },
            new object[] { "reseau", new object[] { "Inconnue" } },
            new object[] { "reseau", new object[] { "3" } },
            new object[] { "reseau", new object[] { null } },
        };

        [TestCaseSource(nameof(RappelsIllisibles))]
        public void Un_rappel_aux_arguments_illisibles_rend_un_echec_interne(string rappel, object[] arguments)
        {
            Assert.That(ReponseDuRelais.DuRappel(rappel, arguments).ToString(), Is.EqualTo("echec(interne)"));
        }

        [Test]
        public void Le_texte_d_une_reponse_ne_porte_jamais_le_jeton()
        {
            Assert.That(new SessionOuverte("jeton-secret", 1, "compte-1", "Alex", "joueur@example.com").ToString(), Does.Not.Contain("jeton-secret"));
            Assert.That(new Jeton("jeton-secret", 1).ToString(), Does.Not.Contain("jeton-secret"));
        }

        [Test]
        public void Le_texte_d_une_session_ouverte_ne_porte_pas_l_adresse()
        {
            Assert.That(new SessionOuverte("jeton-a", 1, "compte-1", "Alex", "joueur@example.com").ToString(), Does.Not.Contain("joueur@example.com"));
        }

        // Les six raisons de contrats/pont.json, une raison inconnue et aucune.
        [TestCase("session_remplacee", CauseDePerte.AutreTelephone)]
        [TestCase("compte_banni", CauseDePerte.Banni)]
        [TestCase("session_inconnue", CauseDePerte.Generique)]
        [TestCase("session_expiree", CauseDePerte.Generique)]
        [TestCase("session_fermee", CauseDePerte.Generique)]
        [TestCase("stockage", CauseDePerte.Generique)]
        [TestCase("raison_de_demain", CauseDePerte.Generique)]
        [TestCase(null, CauseDePerte.Generique)]
        public void Une_session_perdue_se_range_selon_sa_raison(string raison, CauseDePerte cause)
        {
            Assert.That(new SessionPerdue(raison).Cause, Is.EqualTo(cause));
        }
    }
}
