using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Partie;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Partie
{
    /// <summary>
    /// Les routes de la partie, sur un faux relais et une fausse tentative derrière le client HTTP du
    /// domaine : l'URL, la méthode et le corps envoyés, et ce qui se lit de la réponse
    /// (<c>api/README.md</c>, « Partie »).
    /// </summary>
    public class ClientDeLaPartieTests
    {
        const string CorpsDePartie = @"{""id"":""partie-1"",""code"":""K7MP2Q"",""ends_at"":""2026-12-27T10:00:00Z"",""steal_cooldown_seconds"":300,""color_id"":3,""pattern_id"":""plein""}";

        FauxRelais relais;
        FausseTentative tentative;

        [SetUp]
        public void Preparer()
        {
            relais = new FauxRelais { Reponse = new Jeton("jeton-a", 1) };
            tentative = new FausseTentative();
        }

        // Une reprise lève : sur une fausse tentative qui rend toujours la même réponse, elle n'aurait pas de fin.
        T Demander<T>(Func<IPartieDuJoueur, Task<T>> demande)
        {
            var client = new ClientHttp(tentative, new Reprises(_ => throw new InvalidOperationException("une reprise")), 42);
            var reponse = demande(new ClientDeLaPartie(new ClientAuthentifie(relais, client, "https://api.example/")));
            Assert.That(reponse.IsCompleted, Is.True);
            return reponse.GetAwaiter().GetResult();
        }

        ReponseDeMaPartie MaPartie(string corps)
        {
            tentative.Corps = corps;
            return Demander(partie => partie.MaPartie(avecReprises: false));
        }

        static void VerifierLaPartie(PartieActive partie)
        {
            Assert.That(partie.Id, Is.EqualTo("partie-1"));
            Assert.That(partie.Code, Is.EqualTo("K7MP2Q"));
            Assert.That(partie.EndsAt, Is.EqualTo(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero)));
            Assert.That(partie.VerrouSecondes, Is.EqualTo(300));
            Assert.That(partie.ColorId, Is.EqualTo(3));
            Assert.That(partie.PatternId, Is.EqualTo("plein"));
        }

        // ─── La partie active ───────────────────────────────────────────────────────────────────

        [TestCase("true", true)]
        [TestCase("false", false)]
        public void La_partie_active_se_lit_avec_l_avertissement(string lu, bool attendu)
        {
            var reponse = MaPartie(@"{""partie"":" + CorpsDePartie + @",""avertissement_lu"":" + lu + "}");

            Assert.That(tentative.Requetes[0].Url, Is.EqualTo("https://api.example/v1/partie"));
            Assert.That(tentative.Requetes[0].Entetes["Authorization"], Is.EqualTo("Bearer jeton-a"));
            Assert.That(reponse.Lue, Is.True);
            VerifierLaPartie(reponse.Partie);
            Assert.That(reponse.AvertissementLu, Is.EqualTo(attendu));
        }

        [TestCase("true", true)]
        [TestCase("false", false)]
        public void Sans_partie_active_l_absence_se_lit_avec_l_avertissement(string lu, bool attendu)
        {
            var reponse = MaPartie(@"{""partie"":null,""avertissement_lu"":" + lu + "}");

            Assert.That(reponse.Lue, Is.True);
            Assert.That(reponse.Partie, Is.Null);
            Assert.That(reponse.AvertissementLu, Is.EqualTo(attendu));
        }

        // Les champs d'une partie, un par un : absent, null, ou hors de ses valeurs. Puis un corps qui n'est
        // pas celui de la route.
        static IEnumerable<string> PartiesIllisibles()
        {
            foreach (var (champ, fausses) in new[]
            {
                (@"""id"":""partie-1""", new[] { @"""id"":null", @"""id"":""""" }),
                (@"""code"":""K7MP2Q""", new[] { @"""code"":null", @"""code"":""""" }),
                (@"""ends_at"":""2026-12-27T10:00:00Z""", new[] { @"""ends_at"":null", @"""ends_at"":""demain""" }),
                (@"""steal_cooldown_seconds"":300", new[] { @"""steal_cooldown_seconds"":null", @"""steal_cooldown_seconds"":-1", @"""steal_cooldown_seconds"":""x""" }),
                (@"""color_id"":3", new[] { @"""color_id"":null", @"""color_id"":0", @"""color_id"":11" }),
                (@"""pattern_id"":""plein""", new[] { @"""pattern_id"":null", @"""pattern_id"":""""" }),
            })
            {
                yield return CorpsDePartie.Replace(champ, @"""absent"":0");
                foreach (var fausse in fausses)
                    yield return CorpsDePartie.Replace(champ, fausse);
            }
            yield return @"{""id"":""partie-1""}";
            yield return @"{""id"":null}";
        }

        [TestCaseSource(nameof(PartiesIllisibles))]
        public void Une_partie_illisible_n_est_jamais_une_absence_de_partie(string partie)
        {
            var reponse = MaPartie(@"{""partie"":" + partie + @",""avertissement_lu"":true}");

            Assert.That(reponse.Lue, Is.False);
            Assert.That(reponse.Partie, Is.Null);
            Assert.That(reponse.Issue.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        [TestCase("{}")]
        [TestCase(@"{""partie"":null}")]
        [TestCase(@"{""partie"":null,""avertissement_lu"":null}")]
        [TestCase(@"{""partie"":null,""avertissement_lu"":""oui""}")]
        [TestCase(@"{""partie"":" + CorpsDePartie + "}")]
        public void Un_corps_sans_l_avertissement_n_est_pas_lu(string corps)
        {
            Assert.That(MaPartie(corps).Lue, Is.False);
        }

        // Le serveur ne rend pas de 204 ici : le lecteur n'en lit rien, sans lever.
        [Test]
        public void Un_succes_sans_corps_n_est_pas_lu()
        {
            tentative.Statut = 204;

            Assert.That(MaPartie("").Lue, Is.False);
        }

        [Test]
        public void Sans_session_aucune_requete_ne_part_et_l_issue_le_dit()
        {
            var aucune = new AucuneSession();
            relais.Reponse = aucune;

            var reponse = MaPartie("{}");

            Assert.That(reponse.Lue, Is.False);
            Assert.That(reponse.Issue.SansJeton, Is.SameAs(aucune));
            Assert.That(tentative.Requetes, Is.Empty);
        }

        // ─── Le code ────────────────────────────────────────────────────────────────────────────

        [TestCase("[]", new int[0])]
        [TestCase("[1,3,10]", new[] { 1, 3, 10 })]
        public void Un_code_verifie_rend_les_couleurs_prises(string prises, int[] attendues)
        {
            tentative.Corps = @"{""couleurs_prises"":" + prises + "}";

            var reponse = Demander(partie => partie.VerifierLeCode("K7MP2Q"));

            Assert.That(tentative.Requetes[0].Url, Is.EqualTo("https://api.example/v1/invitation?code=K7MP2Q"));
            Assert.That(tentative.Envoyes, Is.Empty);
            Assert.That(reponse.CouleursPrises, Is.EqualTo(attendues));
        }

        [TestCase("{}")]
        [TestCase(@"{""couleurs_prises"":[1,0]}")]
        [TestCase(@"{""couleurs_prises"":[11]}")]
        [TestCase(@"{""couleurs_prises"":[1,null]}")]
        public void Des_couleurs_illisibles_ne_sont_pas_rendues(string corps)
        {
            tentative.Corps = corps;

            Assert.That(Demander(partie => partie.VerifierLeCode("K7MP2Q")).CouleursPrises, Is.Null);
        }

        // ─── Hors ligne ─────────────────────────────────────────────────────────────────────────

        // Les deux GET d'IPartieDuJoueur, tels qu'un geste du joueur les lance.
        static IEnumerable<TestCaseData> LecturesDUnGeste()
        {
            yield return new TestCaseData((Func<IPartieDuJoueur, Task<IssueAuthentifiee>>)(async partie => (await partie.MaPartie(avecReprises: false)).Issue)).SetName("Hors_ligne_MaPartie_d_un_geste_echoue_a_la_premiere_tentative");
            yield return new TestCaseData((Func<IPartieDuJoueur, Task<IssueAuthentifiee>>)(async partie => (await partie.VerifierLeCode("K7MP2Q")).Issue)).SetName("Hors_ligne_VerifierLeCode_d_un_geste_echoue_a_la_premiere_tentative");
        }

        // Le joueur attend la réponse : l'échec se rend aussitôt, au lieu d'attendre le réseau (spec UX §5.1
        // et §5.2).
        [TestCaseSource(nameof(LecturesDUnGeste))]
        public void Hors_ligne_la_lecture_d_un_geste_echoue_a_la_premiere_tentative(Func<IPartieDuJoueur, Task<IssueAuthentifiee>> lire)
        {
            tentative.Statut = 0;

            Assert.That(Demander(lire).Echange.Issue, Is.EqualTo(IssueDEchange.PasDeReseau));
            Assert.That(tentative.Requetes.Count, Is.EqualTo(1));
        }

        // Au démarrage, la partie active attend le réseau : ici, la reprise lève.
        [Test]
        public void Hors_ligne_la_lecture_du_demarrage_garde_ses_reprises()
        {
            tentative.Statut = 0;

            Assert.That(() => Demander(partie => partie.MaPartie(avecReprises: true)), Throws.InvalidOperationException.With.Message.EqualTo("une reprise"));
        }

        // ─── Créer et rejoindre ─────────────────────────────────────────────────────────────────

        // Les deux gestes, et leur envoi attendu.
        static IEnumerable<TestCaseData> Participations()
        {
            yield return new TestCaseData(
                (Func<IPartieDuJoueur, Task<ReponseDeParticipation>>)(partie => partie.Creer(DureeDePartie.Preselection, 3)),
                "https://api.example/v1/partie", @"POST {""duration_seconds"":86400,""color_id"":3}").SetName("Creer");
            yield return new TestCaseData(
                (Func<IPartieDuJoueur, Task<ReponseDeParticipation>>)(partie => partie.Rejoindre("K7MP2Q", 3)),
                "https://api.example/v1/invitation", @"POST {""code"":""K7MP2Q"",""color_id"":3}").SetName("Rejoindre");
        }

        [TestCaseSource(nameof(Participations))]
        public void Une_participation_s_envoie_par_POST_et_rend_la_partie(Func<IPartieDuJoueur, Task<ReponseDeParticipation>> participer, string url, string envoi)
        {
            tentative.Statut = 201;
            tentative.Corps = CorpsDePartie;

            var reponse = Demander(participer);

            Assert.That(tentative.Requetes[0].Url, Is.EqualTo(url));
            Assert.That(tentative.Envoyes, Is.EqualTo(new[] { envoi }));
            VerifierLaPartie(reponse.Partie);

            tentative.Corps = "{}";
            Assert.That(Demander(participer).Partie, Is.Null, "un corps illisible ne rend pas de partie");
        }

        // Le terme se compare à l'heure du téléphone, qui peut être fausse.
        [TestCase(1)]
        [TestCase(-1)]
        public void Le_terme_est_a_l_heure_du_telephone(int heuresDAvance)
        {
            tentative.AvanceDuTelephone = TimeSpan.FromHours(heuresDAvance);
            var attendu = new DateTimeOffset(2026, 12, 27, 10 + heuresDAvance, 0, 0, TimeSpan.Zero);

            Assert.That(MaPartie(@"{""partie"":" + CorpsDePartie + @",""avertissement_lu"":true}").Partie.EndsAt, Is.EqualTo(attendu));

            tentative.Statut = 201;
            tentative.Corps = CorpsDePartie;
            Assert.That(Demander(partie => partie.Creer(DureeDePartie.Preselection, 3)).Partie.EndsAt, Is.EqualTo(attendu));
        }

        // Le 401 précède l'écriture : il se rejoue une fois (ADR backend-11, « Décision », point 3).
        [TestCase(0, 1)]
        [TestCase(429, 1)]
        [TestCase(500, 1)]
        [TestCase(401, 2)]
        public void Une_participation_ne_se_rejoue_que_sur_un_401_et_une_seule_fois(int statut, int envois)
        {
            tentative.Statut = statut;

            Assert.That(Demander(partie => partie.Creer(DureeDePartie.Preselection, 3)).Partie, Is.Null);

            Assert.That(tentative.Envoyes.Count, Is.EqualTo(envois));
        }

        // ─── Les refus et l'avertissement ───────────────────────────────────────────────────────

        // Chaque refus de la table d'api/README.md, « Partie », et les deux communs à ses routes.
        [Test]
        public void Un_refus_rend_son_code(
            [Values("403 pseudo_requis", "422 requete_invalide", "429 trop_de_requetes", "409 deja_dans_une_partie", "404 code_inconnu",
                "409 partie_terminee", "409 partie_complete", "409 couleur_prise")] string refus)
        {
            tentative.Statut = int.Parse(refus.Substring(0, 3));
            var code = refus.Substring(4);
            tentative.Corps = @"{""detail"":{""code"":""" + code + @"""}}";

            var verification = Demander(partie => partie.VerifierLeCode("K7MP2Q"));
            var creation = Demander(partie => partie.Creer(DureeDePartie.Preselection, 1));
            var participation = Demander(partie => partie.Rejoindre("K7MP2Q", 1));

            Assert.That(new[] { verification.Issue.Echange.Raison, creation.Issue.Echange.Raison, participation.Issue.Echange.Raison }, Is.All.EqualTo(code));
            Assert.That(verification.CouleursPrises, Is.Null);
            Assert.That(creation.Partie, Is.Null);
            Assert.That(participation.Partie, Is.Null);
        }

        [Test]
        public void La_lecture_de_l_avertissement_se_date_par_un_PUT_dont_le_204_est_un_succes()
        {
            tentative.Statut = 204;
            tentative.Corps = "";

            var issue = Demander(partie => partie.DaterLAvertissement());

            Assert.That(issue.Echange.Issue, Is.EqualTo(IssueDEchange.Succes));
            Assert.That(tentative.Requetes[0].Url, Is.EqualTo("https://api.example/v1/compte/avertissement"));
            Assert.That(tentative.Envoyes, Is.EqualTo(new[] { "PUT {}" }));
        }
    }
}
