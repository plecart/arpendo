package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.json.JSONObject
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertThrows
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import java.net.InetAddress
import java.net.ServerSocket

/**
 * Le client HTTP de `:capture`, contre un faux serveur. Ses règles de classement sont celles de
 * `ClassificationDesEchanges`, dans le domaine C#, à un écart près : le 204.
 */
class ClientHttpTest {

    /** Ce qu'un échange rend, comparable d'un bloc : le corps par son texte JSON. */
    private data class Vu(val issue: Issue, val raison: String? = null, val delaiSecondes: Int? = null, val corps: String? = null) {
        constructor(echange: Echange) : this(echange.issue, echange.raison, echange.delaiSecondes, echange.corps?.toString())
    }

    private class Cas(val nom: String, val reponse: ReponseScriptee, val attendu: Vu)

    @get:Rule
    val ecarts = ErrorCollector()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    private fun client(racine: String = serveur.racine, reseauPresent: () -> Boolean = { true }) =
        ClientHttp(racine, NUMERO_DE_BUILD, reseauPresent, delaiLectureMs = DELAI_DE_LECTURE_MS)

    private fun portFerme(): Int = ServerSocket(0, 0, InetAddress.getByName("127.0.0.1")).use { it.localPort }

    // ─── Le classement d'une réponse ──────────────────────────────────────────────────────────

    @Test
    fun chaque_reponse_se_classe_selon_sa_regle() {
        for (cas in REPONSES) {
            serveur.reponse = cas.reponse

            ecarts.checkThat(cas.nom, Vu(client().envoyer(GET_COMPTE)), equalTo(cas.attendu))
        }
    }

    // ─── Les pannes ───────────────────────────────────────────────────────────────────────────

    @Test
    fun une_reponse_qui_tarde_au_dela_du_delai_de_lecture_est_un_delai_depasse() {
        serveur.reponse = ReponseScriptee(200, retenue = true)

        assertEquals(Issue.DelaiDepasse, client().envoyer(GET_COMPTE).issue)
    }

    // Le port fermé est refusé sous le délai de connexion par défaut, 5 s. Mesuré sur le poste le
    // 16 décembre 2026 (JDK 17.0.21, Windows 11) : ConnectException « Connection refused » en 0 à
    // 16 ms, sous des délais de connexion de 500 ms à 10 s, deux fois.
    @Test
    fun un_port_ferme_rend_le_serveur_injoignable() {
        assertEquals(Issue.ServeurInjoignable, client("http://127.0.0.1:${portFerme()}").envoyer(GET_COMPTE).issue)
    }

    @Test
    fun sans_reseau_toute_panne_est_une_absence_de_reseau() {
        serveur.reponse = ReponseScriptee(200, retenue = true)
        val pannes = mapOf(
            "délai dépassé" to client(reseauPresent = { false }),
            "port fermé" to client("http://127.0.0.1:${portFerme()}", reseauPresent = { false }),
        )

        for ((nom, client) in pannes) {
            ecarts.checkThat(nom, client.envoyer(GET_COMPTE).issue, equalTo(Issue.PasDeReseau))
        }
    }

    // L'état du réseau ne se lit qu'au moment d'un échec.
    @Test
    fun une_reponse_l_emporte_sur_l_etat_du_reseau() {
        assertEquals(Issue.Succes, client(reseauPresent = { false }).envoyer(GET_COMPTE).issue)
    }

    // ─── Ce que la requête emporte ────────────────────────────────────────────────────────────

    @Test
    fun chaque_requete_porte_le_numero_de_build_et_demande_du_json() {
        listOf(
            Requete("GET", "/v1/compte", jetonAcces = "a"),
            Requete("POST", "/v1/auth/nonce"),
            Requete("POST", "/v1/auth/refresh", JSONObject().put("refresh_token", "r")),
            Requete("DELETE", "/v1/compte", jetonAcces = "a"),
        ).forEach { client().envoyer(it) }

        assertEquals(
            listOf("GET /v1/compte", "POST /v1/auth/nonce", "POST /v1/auth/refresh", "DELETE /v1/compte"),
            serveur.requetes.map { "${it.methode} ${it.chemin}" },
        )
        for (recue in serveur.requetes) {
            val nom = "${recue.methode} ${recue.chemin}"
            ecarts.checkThat(nom, recue.enTetes.getFirst("X-Client-Build"), equalTo("42"))
            ecarts.checkThat(nom, recue.enTetes.getFirst("Accept"), equalTo("application/json"))
        }
    }

    @Test
    fun le_jeton_d_acces_part_en_bearer_et_seulement_avec_lui() {
        client().envoyer(Requete("GET", "/v1/compte", jetonAcces = "jeton-d-acces"))
        client().envoyer(Requete("POST", "/v1/auth/nonce"))

        assertEquals(listOf("Bearer jeton-d-acces", null), serveur.requetes.map { it.enTetes.getFirst("Authorization") })
    }

    @Test
    fun le_corps_part_en_json_utf8() {
        client().envoyer(Requete("PUT", "/v1/compte/pseudo", JSONObject().put("pseudo", "Zoé")))

        val recue = serveur.requetes.single()
        assertEquals("application/json; charset=utf-8", recue.enTetes.getFirst("Content-Type"))
        assertEquals("Zoé", JSONObject(String(recue.corps, Charsets.UTF_8)).getString("pseudo"))
    }

    // Un `data class` les écrirait champ par champ : un journal qui les cite porterait les jetons.
    @Test
    fun ni_la_requete_ni_l_echange_ne_montrent_un_jeton_dans_leur_texte() {
        serveur.reponse = ReponseScriptee(200, """{"access_token":"secret-de-reponse"}""")
        val requete = Requete("POST", "/v1/auth/refresh", JSONObject().put("refresh_token", "secret-de-corps"), jetonAcces = "secret-d-en-tete")

        val texte = "$requete ${client().envoyer(requete)}"

        assertFalse(texte, texte.contains("secret"))
    }

    // ─── La racine et le chemin ───────────────────────────────────────────────────────────────

    @Test
    fun une_racine_a_barre_finale_vise_le_meme_chemin() {
        client(serveur.racine + "/").envoyer(GET_COMPTE)

        assertEquals("/v1/compte", serveur.requetes.single().chemin)
    }

    @Test
    fun une_racine_hors_http_et_https_est_refusee() {
        for (racine in listOf("ftp://127.0.0.1", "127.0.0.1:8000", "")) {
            assertThrows(racine, IllegalArgumentException::class.java) { client(racine) }
        }
    }

    @Test
    fun un_chemin_sans_barre_initiale_est_refuse() {
        assertThrows(IllegalArgumentException::class.java) { Requete("GET", "v1/compte") }
    }

    private companion object {
        const val NUMERO_DE_BUILD = 42L

        // Court, pour qu'une réponse retenue expire vite ; large devant celles du faux serveur, qui
        // partent aussitôt.
        const val DELAI_DE_LECTURE_MS = 1_000

        val GET_COMPTE = Requete("GET", "/v1/compte")

        fun refus(code: String) = """{"detail":{"code":"$code"}}"""

        // Une ligne par règle et par bord, groupées comme les règles de ClientHttp.
        val REPONSES = listOf(
            // 2xx : un objet JSON, ou une réponse invalide ; le 204, l'écart avec le domaine C#, où
            // il est une réponse invalide.
            Cas("200 objet", ReponseScriptee(200, """{"nonce":"n"}"""), Vu(Issue.Succes, corps = """{"nonce":"n"}""")),
            Cas("299 objet", ReponseScriptee(299, "{}"), Vu(Issue.Succes, corps = "{}")),
            Cas("200 au code d'erreur, sans raison", ReponseScriptee(200, refus("x")), Vu(Issue.Succes, corps = refus("x"))),
            Cas("200 vide", ReponseScriptee(200, ""), Vu(Issue.ReponseInvalide)),
            Cas("200 illisible", ReponseScriptee(200, "<html><body>Connectez-vous au Wi-Fi</body></html>"), Vu(Issue.ReponseInvalide)),
            Cas("200 tableau", ReponseScriptee(200, "[1,2]"), Vu(Issue.ReponseInvalide)),
            // « ÿ » en latin-1 : l'octet 0xFF, jamais valide en UTF-8. Un décodage qui le
            // remplacerait par U+FFFD rendrait un succès.
            Cas("200 UTF-8 invalide", ReponseScriptee(200, """{"n":"ÿ"}""".toByteArray(Charsets.ISO_8859_1)), Vu(Issue.ReponseInvalide)),
            Cas("204", ReponseScriptee(204), Vu(Issue.Succes)),
            // 401 : la raison est le code du corps d'erreur, s'il est une chaîne sous `detail`.
            Cas("401 session_remplacee", ReponseScriptee(401, refus("session_remplacee")), Vu(Issue.NonAuthentifie, "session_remplacee")),
            // Le refus d'une route à jeton d'accès (api/README.md, « Authentification »).
            Cas("401 sans corps, défi Bearer", ReponseScriptee(401, "", mapOf("WWW-Authenticate" to "Bearer")), Vu(Issue.NonAuthentifie)),
            Cas("401 au code non textuel", ReponseScriptee(401, """{"detail":{"code":42}}"""), Vu(Issue.NonAuthentifie)),
            Cas("401 au detail textuel", ReponseScriptee(401, """{"detail":"session_remplacee"}"""), Vu(Issue.NonAuthentifie)),
            // 403 : compte_banni le distingue, et lui seul ; sous un autre statut, il reste une raison.
            Cas("403 compte_banni", ReponseScriptee(403, refus("compte_banni")), Vu(Issue.CompteBanni, "compte_banni")),
            Cas("403 pseudo_requis", ReponseScriptee(403, refus("pseudo_requis")), Vu(Issue.Interdit, "pseudo_requis")),
            Cas("403 sans corps", ReponseScriptee(403), Vu(Issue.Interdit)),
            Cas("401 compte_banni", ReponseScriptee(401, refus("compte_banni")), Vu(Issue.NonAuthentifie, "compte_banni")),
            Cas("426", ReponseScriptee(426, refus("mise_a_jour_requise")), Vu(Issue.MiseAJourRequise, "mise_a_jour_requise")),
            // 429 : Retry-After en secondes, des chiffres ASCII seuls (RFC 9110, §10.2.3) ; un
            // signe, que toIntOrNull admet, le rend illisible. Seul un 429 le lit.
            Cas("429 Retry-After 7", ReponseScriptee(429, refus("trop_de_requetes"), mapOf("Retry-After" to "7")), Vu(Issue.TropDeRequetes, "trop_de_requetes", 7)),
            Cas("429 sans Retry-After", ReponseScriptee(429, refus("trop_de_requetes")), Vu(Issue.TropDeRequetes, "trop_de_requetes")),
            Cas("429 Retry-After en date HTTP", ReponseScriptee(429, "", mapOf("Retry-After" to "Wed, 21 Oct 2015 07:28:00 GMT")), Vu(Issue.TropDeRequetes)),
            Cas("429 Retry-After signé", ReponseScriptee(429, "", mapOf("Retry-After" to "+5")), Vu(Issue.TropDeRequetes)),
            Cas("503 Retry-After 7", ReponseScriptee(503, "", mapOf("Retry-After" to "7")), Vu(Issue.ErreurServeur)),
            // 5xx, et ses bornes.
            Cas("500", ReponseScriptee(500), Vu(Issue.ErreurServeur)),
            Cas("503 google_injoignable", ReponseScriptee(503, refus("google_injoignable")), Vu(Issue.ErreurServeur, "google_injoignable")),
            Cas("599", ReponseScriptee(599), Vu(Issue.ErreurServeur)),
            Cas("600", ReponseScriptee(600), Vu(Issue.AutreStatut)),
            // Tout autre statut. Suivie, la redirection reviendrait ici jusqu'à l'abandon du
            // client : une panne.
            Cas("400 build_invalide", ReponseScriptee(400, refus("build_invalide")), Vu(Issue.AutreStatut, "build_invalide")),
            Cas("404 aucun_compte", ReponseScriptee(404, refus("aucun_compte")), Vu(Issue.AutreStatut, "aucun_compte")),
            Cas("300", ReponseScriptee(300), Vu(Issue.AutreStatut)),
            Cas("302 non suivi", ReponseScriptee(302, "", mapOf("Location" to "/v1/ailleurs")), Vu(Issue.AutreStatut)),
        )
    }
}
