using System.Text;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>
    /// La classification des échanges avec le serveur. Ses cas viennent d'<c>api_client_test.dart</c>
    /// et d'<c>api_exception_test.dart</c>, dans le socle Flutter (ADR client-07, « Erreurs
    /// d'API »), repris en liste de bords — délai dépassé, JSON invalide, corps vide — aux statuts de
    /// l'ADR backend-11, « Décision », points 3, 4 et 7. Les corps d'erreur ont la forme de l'ADR
    /// backend-09, point 4. Ce fichier tourne par <c>dotnet test</c> et en EditMode : il s'en tient
    /// au sous-ensemble de NUnit 3.5 (ADR client-03, décision 2).
    /// </summary>
    public class ClassificationDesEchangesTests
    {
        static EchangeClasse Reponse(int statut, string corps, string retryAfter = null) =>
            ClassificationDesEchanges.ClasserLaReponse(statut, retryAfter, corps == null ? null : Encoding.UTF8.GetBytes(corps));

        // ─── Le succès et la réponse invalide ──────────────────────────────────────────────────

        // Le corps du Dart, un texte en UTF-8 sur plusieurs octets, les bornes du succès, des blancs
        // autour de l'objet.
        [TestCase(200, @"{""version"":""1.0.0""}")]
        [TestCase(200, @"{""nom"":""Réessayer""}")]
        [TestCase(299, "{}")]
        [TestCase(201, " \n{ } \t")]
        public void Une_reponse_2xx_au_corps_objet_est_un_succes(int statut, string corps)
        {
            Assert.That(Reponse(statut, corps).Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        // Un 204 n'a pas de corps (RFC 9110, §15.3.5) : rien n'y est à lire, et il réussit. Les corps
        // que rend un moteur réseau pour une réponse sans corps : aucun, ou zéro octet.
        [TestCase(null)]
        [TestCase("")]
        public void Un_204_est_un_succes_sans_corps(string corps)
        {
            Assert.That(Reponse(204, corps).Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        // Corps absent, vide, fait de blancs, illisible, page d'un portail captif, racine qui n'est
        // pas un objet, objet coupé avant une valeur, mot après l'objet. Ce que la lecture tolère
        // est écrit dans la doc de `ClassificationDesEchanges`, et n'est pas épinglé.
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("pas du json")]
        [TestCase("<html><body>Connectez-vous au Wi-Fi</body></html>")]
        [TestCase("[1,2]")]
        [TestCase("42")]
        [TestCase(@"""objet""")]
        [TestCase("null")]
        [TestCase("true")]
        [TestCase(@"{""nom"":")]
        [TestCase(@"{""nom"":1} x")]
        public void Une_reponse_2xx_dont_le_corps_n_est_pas_un_objet_json_est_invalide(string corps)
        {
            Assert.That(Reponse(200, corps).Issue, Is.EqualTo(IssueDEchange.ReponseInvalide));
        }

        // Seul le 204 s'en passe : ses voisins sans corps restent invalides.
        [TestCase(201)]
        [TestCase(203)]
        [TestCase(205)]
        [TestCase(299)]
        public void Un_autre_2xx_sans_corps_est_invalide(int statut)
        {
            Assert.That(Reponse(statut, null).Issue, Is.EqualTo(IssueDEchange.ReponseInvalide));
        }

        [Test]
        public void Une_reponse_2xx_aux_octets_utf8_invalides_est_invalide()
        {
            var corps = new byte[] { 0x7b, 0xff, 0x7d };

            Assert.That(ClassificationDesEchanges.ClasserLaReponse(200, null, corps).Issue, Is.EqualTo(IssueDEchange.ReponseInvalide));
        }

        // Dix mille tableaux imbriqués dans l'objet racine : sous les quotas levés, la lecture va au
        // bout sans lever, dans les deux exécuteurs.
        [Test]
        public void Un_corps_tres_imbrique_se_classe_sans_lever()
        {
            const int Niveaux = 10000;
            var corps = @"{""a"":" + new string('[', Niveaux) + new string(']', Niveaux) + "}";

            Assert.That(Reponse(200, corps).Issue, Is.EqualTo(IssueDEchange.Succes));
        }

        // ─── Les statuts ───────────────────────────────────────────────────────────────────────

        // Chaque statut sous un corps vide : le statut décide seul, hors du code compte_banni. Les
        // bornes des 5xx, puis les autres 4xx, voisins compris, et ce que le serveur n'émet pas.
        [TestCase(401, IssueDEchange.NonAuthentifie)]
        [TestCase(403, IssueDEchange.Interdit)]
        [TestCase(426, IssueDEchange.MiseAJourRequise)]
        [TestCase(429, IssueDEchange.TropDeRequetes)]
        [TestCase(500, IssueDEchange.ErreurServeur)]
        [TestCase(503, IssueDEchange.ErreurServeur)]
        [TestCase(599, IssueDEchange.ErreurServeur)]
        [TestCase(400, IssueDEchange.AutreStatut)]
        [TestCase(402, IssueDEchange.AutreStatut)]
        [TestCase(404, IssueDEchange.AutreStatut)]
        [TestCase(409, IssueDEchange.AutreStatut)]
        [TestCase(422, IssueDEchange.AutreStatut)]
        [TestCase(425, IssueDEchange.AutreStatut)]
        [TestCase(427, IssueDEchange.AutreStatut)]
        [TestCase(428, IssueDEchange.AutreStatut)]
        [TestCase(430, IssueDEchange.AutreStatut)]
        [TestCase(499, IssueDEchange.AutreStatut)]
        [TestCase(600, IssueDEchange.AutreStatut)]
        [TestCase(100, IssueDEchange.AutreStatut)]
        [TestCase(199, IssueDEchange.AutreStatut)]
        [TestCase(300, IssueDEchange.AutreStatut)]
        [TestCase(302, IssueDEchange.AutreStatut)]
        [TestCase(0, IssueDEchange.AutreStatut)]
        [TestCase(-1, IssueDEchange.AutreStatut)]
        public void Chaque_statut_hors_2xx_a_sa_classe(int statut, IssueDEchange attendue)
        {
            Assert.That(Reponse(statut, "").Issue, Is.EqualTo(attendue));
        }

        // La classification ne connaît pas la route : une 426 vaut mise à jour requise d'où qu'elle
        // vienne. Le corps du serveur (`core/version.py`), aucun, un illisible.
        [TestCase(@"{""detail"":""Cette version de l'application n'est plus acceptée. Mettez-la à jour.""}")]
        [TestCase("")]
        [TestCase("<html></html>")]
        public void Une_reponse_426_exige_la_mise_a_jour_quel_que_soit_son_corps(string corps)
        {
            Assert.That(Reponse(426, corps).Issue, Is.EqualTo(IssueDEchange.MiseAJourRequise));
        }

        // ─── La raison ─────────────────────────────────────────────────────────────────────────

        // Le code de `detail`, sur toute réponse hors 2xx : les raisons d'une session perdue (ADR
        // backend-11, point 7), celles d'un 403 et d'un 409 (ADR backend-09, point 4), un code en
        // UTF-8 sur plusieurs octets, un code échappé, des blancs et un voisin dans le corps.
        [TestCase(401, @"{""detail"":{""code"":""session_remplacee""}}", "session_remplacee")]
        [TestCase(401, @"{""detail"":{""code"":""session_expiree""}}", "session_expiree")]
        [TestCase(403, @"{""detail"":{""code"":""pseudo_requis""}}", "pseudo_requis")]
        [TestCase(409, @"{""detail"":{""code"":""pseudo_indisponible""}}", "pseudo_indisponible")]
        [TestCase(503, @"{""detail"":{""code"":""maintenance""}}", "maintenance")]
        [TestCase(409, @"{""detail"":{""code"":""pseudo_refusé""}}", "pseudo_refusé")]
        [TestCase(401, @"{""detail"":{""code"":""session\u005fremplacee""}}", "session_remplacee")]
        [TestCase(401, @" { ""autre"" : 1 , ""detail"" : { ""motif"" : ""x"" , ""code"" : ""session_inconnue"" } } ", "session_inconnue")]
        public void La_raison_est_le_code_du_corps_d_erreur(int statut, string corps, string raison)
        {
            Assert.That(Reponse(statut, corps).Raison, Is.EqualTo(raison));
        }

        // Aucun corps, un `detail` texte — la forme des refus 426 et 429 du serveur —, un code qui
        // n'est pas une chaîne, un code hors de `detail`, un `detail` en tableau, un corps illisible.
        [TestCase("")]
        [TestCase(@"{""detail"":""Trop de requêtes. Réessayez dans 30 secondes.""}")]
        [TestCase(@"{""detail"":{""code"":42}}")]
        [TestCase(@"{""detail"":{""code"":null}}")]
        [TestCase(@"{""detail"":{""code"":{""valeur"":""session_remplacee""}}}")]
        [TestCase(@"{""code"":""session_remplacee""}")]
        [TestCase(@"{""detail"":[{""code"":""session_remplacee""}]}")]
        [TestCase(@"{""detail"":{""code"":session_remplacee}}")]
        public void Sans_code_lisible_un_refus_n_a_pas_de_raison(string corps)
        {
            var echange = Reponse(401, corps);

            Assert.That(echange.Issue, Is.EqualTo(IssueDEchange.NonAuthentifie));
            Assert.That(echange.Raison, Is.Null);
        }

        [Test]
        public void Un_succes_n_a_pas_de_raison()
        {
            Assert.That(Reponse(200, @"{""detail"":{""code"":""session_remplacee""}}").Raison, Is.Null);
        }

        // ─── Le compte banni ───────────────────────────────────────────────────────────────────

        [TestCase(@"{""detail"":{""code"":""compte_banni""}}")]
        [TestCase(@"{""detail"":{""code"":""compte\u005fbanni""}}")]
        public void Un_403_compte_banni_est_distingue(string corps)
        {
            var echange = Reponse(403, corps);

            Assert.That(echange.Issue, Is.EqualTo(IssueDEchange.CompteBanni));
            Assert.That(echange.Raison, Is.EqualTo("compte_banni"));
        }

        // La casse, un blanc de trop, le code en `detail` texte : le code se compare à l'identique.
        [TestCase(@"{""detail"":{""code"":""COMPTE_BANNI""}}")]
        [TestCase(@"{""detail"":{""code"":""compte_banni ""}}")]
        [TestCase(@"{""detail"":""compte_banni""}")]
        public void Un_403_sans_le_code_compte_banni_reste_interdit(string corps)
        {
            Assert.That(Reponse(403, corps).Issue, Is.EqualTo(IssueDEchange.Interdit));
        }

        // Le code ne distingue qu'un 403 : sous un autre statut, il reste une raison.
        [TestCase(401, IssueDEchange.NonAuthentifie)]
        [TestCase(409, IssueDEchange.AutreStatut)]
        [TestCase(200, IssueDEchange.Succes)]
        public void Le_code_compte_banni_ne_distingue_qu_un_403(int statut, IssueDEchange attendue)
        {
            Assert.That(Reponse(statut, @"{""detail"":{""code"":""compte_banni""}}").Issue, Is.EqualTo(attendue));
        }

        // ─── Le délai d'une 429 ────────────────────────────────────────────────────────────────

        [TestCase("30", 30)]
        [TestCase("0", 0)]
        [TestCase("007", 7)]
        public void Une_429_porte_le_delai_de_retry_after(string retryAfter, int secondes)
        {
            Assert.That(Reponse(429, "", retryAfter).DelaiSecondes, Is.EqualTo(secondes));
        }

        // Absent, vide, entouré de blancs, signé, décimal, en notation scientifique, en date HTTP,
        // au-delà d'un entier, en chiffres non ASCII.
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" 30")]
        [TestCase("30 ")]
        [TestCase("-5")]
        [TestCase("+5")]
        [TestCase("1.5")]
        [TestCase("1e3")]
        [TestCase("Wed, 21 Oct 2015 07:28:00 GMT")]
        [TestCase("99999999999")]
        [TestCase("٣٠")]
        public void Une_429_sans_retry_after_lisible_n_a_pas_de_delai(string retryAfter)
        {
            var echange = Reponse(429, "", retryAfter);

            Assert.That(echange.Issue, Is.EqualTo(IssueDEchange.TropDeRequetes));
            Assert.That(echange.DelaiSecondes, Is.Null);
        }

        [TestCase(503)]
        [TestCase(401)]
        [TestCase(200)]
        public void Seule_une_429_lit_retry_after(int statut)
        {
            Assert.That(Reponse(statut, "{}", "30").DelaiSecondes, Is.Null);
        }

        // ─── Les pannes de transport ───────────────────────────────────────────────────────────

        // Sans réseau, toute panne laisse hors ligne ; avec, le délai dépassé se distingue de la
        // connexion impossible.
        [TestCase(false, false, IssueDEchange.PasDeReseau)]
        [TestCase(true, false, IssueDEchange.PasDeReseau)]
        [TestCase(false, true, IssueDEchange.ServeurInjoignable)]
        [TestCase(true, true, IssueDEchange.DelaiDepasse)]
        public void Une_panne_se_classe_selon_le_delai_et_le_reseau(bool delaiDepasse, bool reseauPresent, IssueDEchange attendue)
        {
            Assert.That(ClassificationDesEchanges.ClasserLaPanne(delaiDepasse, reseauPresent).Issue, Is.EqualTo(attendue));
        }
    }
}
