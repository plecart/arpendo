package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.json.JSONObject
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import java.io.EOFException
import java.io.FileNotFoundException
import java.io.IOException
import java.io.InterruptedIOException
import java.net.ConnectException
import java.net.HttpRetryException
import java.net.HttpURLConnection
import java.net.InetAddress
import java.net.MalformedURLException
import java.net.NoRouteToHostException
import java.net.ProtocolException
import java.net.ServerSocket
import java.net.SocketException
import java.net.SocketTimeoutException
import java.net.URL
import java.net.URLConnection
import java.net.UnknownHostException
import java.net.UnknownServiceException
import java.nio.file.FileSystemException
import javax.net.ssl.SSLHandshakeException
import javax.net.ssl.SSLPeerUnverifiedException
import kotlin.concurrent.thread

/**
 * Le client HTTP de `:capture`, contre un faux serveur. Ses règles de classement sont celles de
 * `ClassificationDesEchanges`, dans le domaine C#.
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

    private fun client(
        racine: String = serveur.racine,
        reseauPresent: () -> Boolean = { true },
        ouvrirConnexion: (URL) -> URLConnection = URL::openConnection,
    ) = ClientHttp(racine, NUMERO_DE_BUILD, reseauPresent, delaiLectureMs = DELAI_DE_LECTURE_MS, ouvrirConnexion = ouvrirConnexion)


    // ─── Le classement d'une réponse ──────────────────────────────────────────────────────────

    @Test
    fun chaque_reponse_se_classe_selon_sa_regle() {
        for (cas in REPONSES) {
            serveur.reponse = cas.reponse

            ecarts.checkThat(cas.nom, Vu(client().envoyer(GET_COMPTE)), equalTo(cas.attendu))
        }
    }

    // ─── L'heure du serveur ───────────────────────────────────────────────────────────────────

    // Le faux serveur, HttpServer du JDK, date lui-même ses réponses à l'heure du poste
    // (ExchangeImpl.sendResponseHeaders, sources du JDK 17) : une réponse écrite telle quelle porte
    // ici l'en-tête voulu, ou aucun.
    @Test
    fun chaque_reponse_porte_l_heure_du_serveur_quel_que_soit_son_statut() {
        val cas = listOf(
            Triple(200, "Date: $DATE_HTTP", DATE_MS),
            Triple(204, "Date: $DATE_HTTP", DATE_MS),
            Triple(302, "Date: $DATE_HTTP", DATE_MS),
            Triple(401, "Date: $DATE_HTTP", DATE_MS),
            Triple(409, "Date: $DATE_HTTP", DATE_MS),
            Triple(429, "Date: $DATE_HTTP", DATE_MS),
            Triple(503, "Date: $DATE_HTTP", DATE_MS),
            Triple(200, "X-Sans-Date: 1", null),
            Triple(503, "X-Sans-Date: 1", null),
            Triple(200, "Date: hier", null),
            Triple(200, "Date:", null),
            // Avant l'epoch : aucune horloge de serveur ne la rend.
            Triple(200, "Date: Wed, 31 Dec 1969 23:59:59 GMT", null),
        )

        for ((statut, enTete, attendu) in cas) {
            val vu = reponseBrute("HTTP/1.1 $statut Motif\r\n$enTete\r\nContent-Length: 0\r\n\r\n") { client(it).envoyer(GET_COMPTE) }

            ecarts.checkThat("$statut, $enTete", vu.dateServeurMs, equalTo(attendu))
        }
    }

    @Test
    fun une_panne_sans_reponse_n_a_pas_d_heure_du_serveur() {
        assertNull(client(FauxServeur.racineFermee()).envoyer(GET_COMPTE).dateServeurMs)
    }

    // Joue [geste] contre un serveur qui lit une requête sans corps, puis rend [reponse] telle quelle.
    private fun <T> reponseBrute(reponse: String, geste: (racine: String) -> T): T =
        ServerSocket(0, 1, InetAddress.getByName("127.0.0.1")).use { ecoute ->
            thread(isDaemon = true) {
                ecoute.accept().use { liaison ->
                    liaison.getInputStream().bufferedReader().lineSequence().takeWhile { it.isNotEmpty() }.count()
                    liaison.getOutputStream().write(reponse.toByteArray(Charsets.US_ASCII))
                }
            }
            geste("http://127.0.0.1:${ecoute.localPort}")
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
        assertEquals(Issue.ServeurInjoignable, client(FauxServeur.racineFermee()).envoyer(GET_COMPTE).issue)
    }

    @Test
    fun sans_reseau_toute_panne_est_une_absence_de_reseau() {
        serveur.reponse = ReponseScriptee(200, retenue = true)
        val pannes = mapOf(
            "délai dépassé" to client(reseauPresent = { false }),
            "port fermé" to client(FauxServeur.racineFermee(), reseauPresent = { false }),
        )

        for ((nom, client) in pannes) {
            ecarts.checkThat(nom, client.envoyer(GET_COMPTE).issue, equalTo(Issue.PasDeReseau))
        }
    }

    /**
     * Chaque exception de transport, levée par une connexion en panne, et ce qu'elle devient.
     *
     * Population : les `IOException` qu'`HttpURLConnection` lève, relevées le 16 décembre 2026 dans
     * les sources de celle d'Android (`com.android.okhttp`, android-36) et de celle du JDK 17.0.21
     * (`sun.net.www.protocol.http`, `sun.net.www.http`, `NioSocketImpl`), plus les refus du système
     * (`ConnectException`, `NoRouteToHostException`) et du TLS (`SSLHandshakeException`) : 16
     * types. Avant ce test, 2 fuyaient en `ServeurInjoignable`, une panne qu'on espace et qu'on
     * reprend : `UnknownServiceException`, une configuration refusée, et `InterruptedIOException`
     * hors délai, un fil interrompu. Elles lèvent ; la `SocketTimeoutException`, qui hérite
     * d'`InterruptedIOException`, reste un délai dépassé.
     */
    @Test
    fun chaque_exception_de_transport_a_son_issue() {
        val cas = listOf(
            SocketTimeoutException("timeout") to "DelaiDepasse",
            InterruptedIOException("thread interrupted") to LEVE,
            UnknownServiceException("CLEARTEXT communication not supported") to LEVE,
            IOException("Cleartext HTTP traffic to 10.0.2.2 not permitted") to "ServeurInjoignable",
            SocketException("Connection reset") to "ServeurInjoignable",
            ConnectException("Connection refused") to "ServeurInjoignable",
            NoRouteToHostException("No route to host") to "ServeurInjoignable",
            UnknownHostException("api.example") to "ServeurInjoignable",
            ProtocolException("Unexpected status line") to "ServeurInjoignable",
            EOFException("unexpected end of stream") to "ServeurInjoignable",
            MalformedURLException("no protocol") to "ServeurInjoignable",
            HttpRetryException("cannot retry", 401) to "ServeurInjoignable",
            FileNotFoundException("/v1/compte") to "ServeurInjoignable",
            FileSystemException("socket") to "ServeurInjoignable",
            SSLHandshakeException("handshake failed") to "ServeurInjoignable",
            SSLPeerUnverifiedException("Hostname not verified") to "ServeurInjoignable",
        )
        assertEquals("les 16 types de la population", 16, cas.map { it.first.javaClass }.toSet().size)

        for ((panne, attendu) in cas) {
            // Sans réseau, toute panne devient une absence de réseau ; ce qui lève lève encore.
            for ((reseau, attenduIci) in listOf(true to attendu, false to if (attendu == LEVE) LEVE else "PasDeReseau")) {
                val client = client(reseauPresent = { reseau }, ouvrirConnexion = { ConnexionEnPanne(it, panne) })
                val vu = try {
                    client.envoyer(GET_COMPTE).issue.name
                } catch (e: IOException) {
                    if (e === panne) LEVE else "autre exception : $e"
                }
                ecarts.checkThat("${panne.javaClass.simpleName}, réseau $reseau", vu, equalTo(attenduIci))
            }
        }
    }

    /**
     * Les délais de chaque connexion, lus sur elle. Population : les délais de `ClientHttp`,
     * connexion et lecture (2). Avant ce test, 1 fuyait : la connexion, qu'aucun test n'attendait —
     * un port fermé est refusé sans attente. Une adresse qui ne répond pas, `192.0.2.1` (RFC 5737),
     * expire bien sur le poste — `SocketTimeoutException` en 505 à 534 ms sous un délai de 500 ms,
     * trois fois, le 16 décembre 2026, JDK 17.0.21 —, mais rien ne dit qu'un runner de la CI ne la
     * rejetterait pas aussitôt : le test lit donc les délais sur la connexion qu'ouvre le client.
     */
    @Test
    fun chaque_connexion_porte_ses_deux_delais() {
        val ouvertes = mutableListOf<URLConnection>()
        val espionne = { url: URL -> url.openConnection().also { ouvertes += it } }

        ClientHttp(serveur.racine, NUMERO_DE_BUILD, { true }, delaiConnexionMs = 700, delaiLectureMs = 900, ouvrirConnexion = espionne).envoyer(GET_COMPTE)
        ClientHttp(serveur.racine, NUMERO_DE_BUILD, { true }, ouvrirConnexion = espionne).envoyer(GET_COMPTE)

        // Par défaut, 5 s chacun : les 10 s d'une tentative (spec UX §2.1).
        assertEquals(listOf(listOf(700, 900), listOf(5_000, 5_000)), ouvertes.map { listOf(it.connectTimeout, it.readTimeout) })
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

    // HttpURLConnection changerait le GET en POST pour l'envoyer.
    @Test
    fun un_get_qui_porterait_un_corps_est_refuse() {
        assertThrows(IllegalArgumentException::class.java) { Requete("GET", "/v1/compte", JSONObject()) }
    }

    /** Une connexion qui lève [panne] dès qu'on lui demande sa réponse. */
    private class ConnexionEnPanne(url: URL, private val panne: IOException) : HttpURLConnection(url) {
        override fun connect() = throw panne
        override fun getResponseCode(): Int = throw panne
        override fun disconnect() = Unit
        override fun usingProxy() = false
    }

    private companion object {
        const val NUMERO_DE_BUILD = 42L

        const val LEVE = "lève"

        // Court, pour qu'une réponse retenue expire vite ; large devant celles du faux serveur, qui
        // partent aussitôt.
        const val DELAI_DE_LECTURE_MS = 1_000

        // La même heure, en date HTTP et en millisecondes depuis l'epoch.
        const val DATE_HTTP = "Tue, 29 Dec 2026 12:00:00 GMT"
        const val DATE_MS = 1_798_545_600_000L

        val GET_COMPTE = Requete("GET", "/v1/compte")

        fun refus(code: String) = """{"detail":{"code":"$code"}}"""

        // Une ligne par règle et par bord, groupées comme les règles de ClientHttp.
        val REPONSES = listOf(
            // 2xx : un objet JSON, ou une réponse invalide ; le 204, un succès sans corps.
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
