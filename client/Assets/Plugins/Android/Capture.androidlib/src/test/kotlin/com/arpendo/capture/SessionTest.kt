package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.io.File
import java.io.IOException
import java.io.InterruptedIOException
import java.net.UnknownServiceException
import java.security.ProviderException
import java.util.concurrent.Callable
import java.util.concurrent.CountDownLatch
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit

/**
 * La session de `:capture`, sur le faux serveur, le chiffre factice et une horloge réglable. Chaque
 * session lit son magasin à sa création : une session neuve sur le même dossier est `:capture` tué
 * puis relancé.
 */
class SessionTest {

    /** Ce qu'une ligne de table observe : la réponse, le magasin relu, puis les appels suivants. */
    private data class Vu(val reponse: String, val magasin: String, val suite: List<String>)

    /**
     * Une réponse du rafraîchissement et son effet.
     *
     * @param echeanceMs ce qui sépare le premier appel de la prochaine requête, une fois la panne
     *   guérie : la suite appelle 1 ms avant, puis à l'échéance ; `0` appelle aussitôt ; `null`
     *   appelle un jour plus tard, et n'attend aucune requête.
     * @param reponse la réponse du faux serveur au premier appel ; `null` pour une panne de [racine].
     */
    private class Ligne(
        val nom: String,
        val attendu: Vu,
        val echeanceMs: Long?,
        val reponse: ReponseScriptee? = null,
        val racine: String? = null,
        val reseau: Boolean = true,
    )

    @get:Rule
    val dossier = TemporaryFolder()

    @get:Rule
    val ecarts = ErrorCollector()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    @Volatile
    private var maintenant = T0

    @Volatile
    private var reseau = true

    // Une racine en panne, guérie : elle mène au faux serveur.
    private val detours = mutableMapOf<String, String>()

    private fun client(racine: String) =
        ClientHttp(detours[racine] ?: racine, NUMERO_DE_BUILD, { reseau }, delaiLectureMs = DELAI_DE_LECTURE_MS)

    private fun magasin(dossier: File) = Magasin(dossier, ChiffreFactice())

    private fun session(dossier: File) = Session(magasin(dossier), ::client, { maintenant })

    // Une session écrite par un `:capture` précédent, sans jeton d'accès en mémoire.
    private fun sessionStockee(dossier: File = this.dossier.root, racine: String = serveur.racine): Session {
        magasin(dossier).ecrire(SessionStockee(racine, RAFRAICHISSEMENT))
        return session(dossier)
    }

    private fun decrire(reponse: ReponseJeton) = when (reponse) {
        is ReponseJeton.Jeton -> "Jeton(${reponse.valeur})"
        ReponseJeton.AucuneSession -> "AucuneSession"
        is ReponseJeton.SessionPerdue -> "SessionPerdue(${reponse.raison})"
        is ReponseJeton.Reseau -> "Reseau(${reponse.issue})"
        ReponseJeton.MiseAJourRequise -> "MiseAJourRequise"
    }

    private fun etat(dossier: File): String {
        val magasin = magasin(dossier)
        val session = when (val lecture = magasin.lire()) {
            is Lecture.Presente -> "session ${lecture.session.jetonDeRafraichissement}"
            Lecture.Aucune -> "aucune session"
            Lecture.Illisible -> "session illisible"
        }
        return "$session, perte ${magasin.perte()}"
    }

    // Un appel à l'instant donné : sa réponse, et le nombre de requêtes qu'il a envoyées.
    private fun appel(session: Session, instant: Long, forcer: Boolean = false): String {
        maintenant = instant
        val avant = serveur.requetes.size
        val reponse = decrire(session.jetonAcces(forcer))
        return "$reponse +${serveur.requetes.size - avant}"
    }

    // ─── La table de la décision 4 ────────────────────────────────────────────────────────────

    @Test
    fun chaque_reponse_du_rafraichissement_a_son_effet_sur_la_session() {
        FauxServeur().use { lent ->
            lent.reponse = ReponseScriptee(200, retenue = true)
            val ferme = FauxServeur.racineFermee()
            val lignes = listOf(
                Ligne("200", Vu("Jeton(acces)", GARDEE, listOf("Jeton(acces) +0", "Jeton(frais) +1")), 840_000, ReponseScriptee(200, acces("acces", 900))),
                Ligne("200 incomplet", reseau(Issue.ReponseInvalide), 1_000, ReponseScriptee(200, """{"access_token":"acces"}""")),
                Ligne("401 session_remplacee", perdue("session_remplacee"), null, refus(401, "session_remplacee")),
                Ligne("401 session_inconnue", perdue("session_inconnue"), null, refus(401, "session_inconnue")),
                Ligne("401 session_expiree", perdue("session_expiree"), null, refus(401, "session_expiree")),
                Ligne("401 session_fermee", perdue("session_fermee"), null, refus(401, "session_fermee")),
                Ligne("401 sans code", perdue("session_fermee"), null, ReponseScriptee(401)),
                Ligne("401 au code inconnu", perdue("session_fermee"), null, refus(401, "jeton_invalide")),
                Ligne("403 compte_banni", perdue("compte_banni"), null, refus(403, "compte_banni")),
                Ligne("403 autre", reseau(Issue.Interdit), 1_000, refus(403, "pseudo_requis")),
                // Retry-After l'emporte sur l'espacement, qui donnerait 1 s.
                Ligne("429 Retry-After 7", reseau(Issue.TropDeRequetes), 7_000, ReponseScriptee(429, refus("trop_de_requetes"), mapOf("Retry-After" to "7"))),
                Ligne("429 sans Retry-After", reseau(Issue.TropDeRequetes), 1_000, refus(429, "trop_de_requetes")),
                Ligne("426", Vu("MiseAJourRequise", GARDEE, listOf("Jeton(frais) +1")), 0, refus(426, "mise_a_jour_requise")),
                Ligne("500", reseau(Issue.ErreurServeur), 1_000, ReponseScriptee(500)),
                Ligne("délai", reseau(Issue.DelaiDepasse), 1_000, racine = lent.racine),
                Ligne("port fermé", reseau(Issue.ServeurInjoignable), 1_000, racine = ferme),
                Ligne("sans réseau", reseau(Issue.PasDeReseau), 1_000, racine = ferme, reseau = false),
            )

            for (ligne in lignes) {
                ecarts.checkThat(ligne.nom, observer(ligne), equalTo(ligne.attendu))
            }
        }
    }

    private fun observer(ligne: Ligne): Vu {
        val dossierDeLigne = dossier.newFolder()
        val racine = ligne.racine ?: serveur.racine
        val session = sessionStockee(dossierDeLigne, racine)
        ligne.reponse?.let { serveur.reponse = it }
        reseau = ligne.reseau
        detours.clear()

        maintenant = T0
        val reponse = decrire(session.jetonAcces(false))
        val magasin = etat(dossierDeLigne)

        // La panne guérit : le serveur rend un jeton frais, et la racine en panne y mène.
        serveur.reponse = ReponseScriptee(200, acces("frais", 900))
        reseau = true
        detours[racine] = serveur.racine
        val instants = when (val echeance = ligne.echeanceMs) {
            null -> listOf(T0 + UN_JOUR_MS)
            0L -> listOf(T0)
            else -> listOf(T0 + echeance - 1, T0 + echeance)
        }
        return Vu(reponse, magasin, instants.map { appel(session, it) })
    }

    // ─── Le seuil, l'échéance du jeton et l'espacement ────────────────────────────────────────

    // Une session dont le jeton d'accès, de [dureeS], a été reçu à T0 ; le serveur rend ensuite un
    // jeton frais.
    private fun sessionAvecUnJeton(dureeS: Int): Session {
        val session = sessionStockee(dossier.newFolder())
        serveur.reponse = ReponseScriptee(200, acces("acces", dureeS))
        appel(session, T0)
        serveur.reponse = ReponseScriptee(200, acces("frais", dureeS))
        return session
    }

    // Seuil : 60 s, ou le quart de la durée s'il est plus court. Il faut en garder plus que lui.
    @Test
    fun le_jeton_se_garde_tant_qu_il_lui_reste_plus_que_son_seuil() {
        val cas = listOf(
            Triple(900, 61, "Jeton(acces) +0"),
            Triple(900, 60, "Jeton(frais) +1"),
            Triple(900, 59, "Jeton(frais) +1"),
            Triple(60, 16, "Jeton(acces) +0"),
            Triple(60, 15, "Jeton(frais) +1"),
            Triple(60, 14, "Jeton(frais) +1"),
        )

        for ((dureeS, resteS, attendu) in cas) {
            val instant = T0 + (dureeS - resteS) * 1_000L
            ecarts.checkThat("$dureeS s, reste $resteS s", appel(sessionAvecUnJeton(dureeS), instant), equalTo(attendu))
        }
    }

    @Test
    fun forcer_rafraichit_un_jeton_frais() {
        assertEquals("Jeton(frais) +1", appel(sessionAvecUnJeton(900), T0, forcer = true))
    }

    // exp, en secondes : l'horloge à la réception, plus expires_in ; arrondi vers le passé.
    @Test
    fun l_exp_du_jeton_est_l_horloge_plus_sa_duree() {
        serveur.reponse = ReponseScriptee(200, acces("acces", 900))
        maintenant = T0 + 999

        assertEquals(1_000_900L, (sessionStockee().jetonAcces(false) as ReponseJeton.Jeton).exp)
    }

    @Test
    fun l_attente_double_a_chaque_echec_et_repart_de_1_s_apres_un_succes() {
        val session = sessionStockee()
        serveur.reponse = ReponseScriptee(500)
        val vus = mutableListOf(appel(session, T0))
        vus += appel(session, T0 + 999)
        vus += appel(session, T0 + 1_000)
        vus += appel(session, T0 + 2_999)
        vus += appel(session, T0 + 3_000)
        serveur.reponse = ReponseScriptee(200, acces("acces", 900))
        vus += appel(session, T0 + 7_000)
        serveur.reponse = ReponseScriptee(500)
        vus += appel(session, T0 + 7_000, forcer = true)
        vus += appel(session, T0 + 7_999, forcer = true)
        vus += appel(session, T0 + 8_000, forcer = true)

        assertEquals(
            listOf(
                "Reseau(ErreurServeur) +1",
                "Reseau(ErreurServeur) +0",
                // Le second échec : 2 s.
                "Reseau(ErreurServeur) +1",
                "Reseau(ErreurServeur) +0",
                // Le troisième : 4 s, jusqu'à T0 + 7 s.
                "Reseau(ErreurServeur) +1",
                "Jeton(acces) +1",
                // Après le succès, 1 s de nouveau.
                "Reseau(ErreurServeur) +1",
                "Reseau(ErreurServeur) +0",
                "Reseau(ErreurServeur) +1",
            ),
            vus,
        )
    }

    // ─── Un seul rafraîchissement à la fois ───────────────────────────────────────────────────

    @Test
    fun huit_demandes_simultanees_n_envoient_qu_un_rafraichissement() {
        val session = sessionStockee()
        serveur.reponse = ReponseScriptee(200, acces("acces", 900).toByteArray(), attenteMs = 200)
        val fils = Executors.newFixedThreadPool(8)
        try {
            val depart = CountDownLatch(1)
            val demandes = List(8) { fils.submit(Callable { depart.await(); decrire(session.jetonAcces(false)) }) }
            depart.countDown()

            assertEquals(List(8) { "Jeton(acces)" }, demandes.map { it.get(10, TimeUnit.SECONDS) })
            assertEquals(1, serveur.requetes.size)
        } finally {
            fils.shutdownNow()
        }
    }

    // ─── La connexion ─────────────────────────────────────────────────────────────────────────

    @Test
    fun une_connexion_reussie_ecrit_la_session_et_rend_le_jeton_et_le_compte() {
        for ((pseudoJson, pseudo) in listOf("null" to null, "\"Alex\"" to "Alex")) {
            val dossierDuCas = dossier.newFolder()
            val session = session(dossierDuCas)
            serveur.reponse = ReponseScriptee(200, connexion(pseudo = pseudoJson))
            maintenant = T0

            val ouverte = session.ouvrir(serveur.racine, "jeton-google") as ReponseConnexion.Ouverte

            ecarts.checkThat(
                listOf(ouverte.jeton.valeur, ouverte.jeton.exp, ouverte.compteId, ouverte.pseudo, etat(dossierDuCas)),
                equalTo(listOf<Any?>("acces", 1_000_900L, "compte-1", pseudo, "session neuf, perte null")),
            )
            // Le jeton est en mémoire : pas de rafraîchissement.
            ecarts.checkThat(appel(session, T0 + 1_000), equalTo("Jeton(acces) +0"))
        }
        val google = serveur.requetes.first()
        assertEquals(listOf("POST", "/v1/auth/google", """{"id_token":"jeton-google"}""", null), listOf(google.methode, google.chemin, String(google.corps), google.enTetes.getFirst("Authorization")))
    }

    @Test
    fun une_connexion_refusee_rend_son_code_et_ne_change_rien() {
        val ferme = FauxServeur.racineFermee()
        val cas = listOf(
            Triple("401 id_token_invalide", refus(401, "id_token_invalide"), "id_token_invalide"),
            Triple("503 google_injoignable", refus(503, "google_injoignable"), "google_injoignable"),
            Triple("403 compte_banni", refus(403, "compte_banni"), "compte_banni"),
            Triple("426", refus(426, "mise_a_jour_requise"), "mise_a_jour_requise"),
            Triple("429", refus(429, "trop_de_requetes"), "trop_de_requetes"),
            Triple("500 sans corps", ReponseScriptee(500), "ErreurServeur"),
            Triple("204", ReponseScriptee(204), "ReponseInvalide"),
            Triple("access_token absent", ReponseScriptee(200, connexion(acces = null)), "ReponseInvalide"),
            Triple("access_token vide", ReponseScriptee(200, connexion(acces = "\"\"")), "ReponseInvalide"),
            Triple("access_token non textuel", ReponseScriptee(200, connexion(acces = "42")), "ReponseInvalide"),
            Triple("expires_in absent", ReponseScriptee(200, connexion(duree = null)), "ReponseInvalide"),
            Triple("expires_in nul", ReponseScriptee(200, connexion(duree = "0")), "ReponseInvalide"),
            Triple("expires_in négatif", ReponseScriptee(200, connexion(duree = "-900")), "ReponseInvalide"),
            Triple("expires_in en chaîne", ReponseScriptee(200, connexion(duree = "\"900\"")), "ReponseInvalide"),
            Triple("expires_in décimal", ReponseScriptee(200, connexion(duree = "900.5")), "ReponseInvalide"),
            Triple("refresh_token absent", ReponseScriptee(200, connexion(rafraichissement = null)), "ReponseInvalide"),
            Triple("refresh_token vide", ReponseScriptee(200, connexion(rafraichissement = "\"\"")), "ReponseInvalide"),
            Triple("account absent", ReponseScriptee(200, connexion(compte = null)), "ReponseInvalide"),
            Triple("account non objet", ReponseScriptee(200, connexion(compte = "\"compte-1\"")), "ReponseInvalide"),
            Triple("id absent", ReponseScriptee(200, connexion(id = null)), "ReponseInvalide"),
            Triple("id vide", ReponseScriptee(200, connexion(id = "\"\"")), "ReponseInvalide"),
            Triple("pseudo absent", ReponseScriptee(200, connexion(pseudo = null)), "ReponseInvalide"),
            Triple("pseudo non textuel", ReponseScriptee(200, connexion(pseudo = "42")), "ReponseInvalide"),
        )

        for ((nom, reponse, code) in cas) {
            ecarts.checkThat(nom, connexionRefusee(serveur.racine, reponse), equalTo("Echec($code) | aucune session, perte null | AucuneSession +0"))
        }
        reseau = false
        ecarts.checkThat("sans réseau", connexionRefusee(ferme, ReponseScriptee(200)), equalTo("Echec(PasDeReseau) | aucune session, perte null | AucuneSession +0"))
    }

    // Une connexion sur un dossier vide : sa réponse, le magasin relu, puis un appel du jeton.
    private fun connexionRefusee(racine: String, reponse: ReponseScriptee): String {
        val dossierDuCas = dossier.newFolder()
        val session = session(dossierDuCas)
        serveur.reponse = reponse
        val code = when (val ouverte = session.ouvrir(racine, "jeton-google")) {
            is ReponseConnexion.Echec -> "Echec(${ouverte.code})"
            is ReponseConnexion.Ouverte -> "Ouverte"
        }
        return "$code | ${etat(dossierDuCas)} | ${appel(session, T0)}"
    }

    // Une connexion réussie est un succès, comme un rafraîchissement : l'attente en cours tombe, et
    // l'espacement repart de 1 s. Deux échecs l'avaient porté à 4 s.
    @Test
    fun une_connexion_reussie_remet_l_attente_et_l_espacement_a_zero() {
        val session = sessionStockee()
        serveur.reponse = ReponseScriptee(500)
        appel(session, T0)
        appel(session, T0 + 1_000)
        serveur.reponse = ReponseScriptee(200, connexion())
        session.ouvrir(serveur.racine, "jeton-google")
        serveur.reponse = ReponseScriptee(500)

        assertEquals(
            listOf("Reseau(ErreurServeur) +1", "Reseau(ErreurServeur) +0", "Reseau(ErreurServeur) +1"),
            listOf(T0 + 1_000, T0 + 1_999, T0 + 2_000).map { appel(session, it, forcer = true) },
        )
    }

    // ─── Le fichier écrit avant la réponse ────────────────────────────────────────────────────

    @Test
    fun une_connexion_dont_le_magasin_ne_s_ecrit_pas_echoue_sans_session_en_memoire() {
        serveur.reponse = ReponseScriptee(200, connexion())
        val session = Session(Magasin(dossier.root, ECRITURE_IMPOSSIBLE), ::client, { maintenant })

        val reponse = session.ouvrir(serveur.racine, "jeton-google")

        assertEquals("stockage", (reponse as ReponseConnexion.Echec).code)
        assertEquals("AucuneSession +0", appel(session, T0))
    }

    // La session précédente reste en mémoire, jeton de rafraîchissement compris.
    @Test
    fun une_connexion_dont_le_magasin_ne_s_ecrit_pas_laisse_la_session_precedente() {
        magasin(dossier.root).ecrire(SessionStockee(serveur.racine, RAFRAICHISSEMENT))
        val session = Session(Magasin(dossier.root, ECRITURE_IMPOSSIBLE), ::client, { maintenant })
        serveur.reponse = ReponseScriptee(200, connexion())
        session.ouvrir(serveur.racine, "jeton-google")
        serveur.reponse = ReponseScriptee(200, acces("frais", 900))

        assertEquals("Jeton(frais) +1", appel(session, T0))
        assertEquals("""{"refresh_token":"$RAFRAICHISSEMENT"}""", String(serveur.requetes.last().corps))
    }

    // `:capture` tué puis relancé, sur la JVM.
    @Test
    fun une_session_neuve_rafraichit_avec_le_jeton_de_la_connexion_vers_sa_racine() {
        serveur.reponse = ReponseScriptee(200, connexion())
        session(dossier.root).ouvrir(serveur.racine, "jeton-google")
        serveur.reponse = ReponseScriptee(200, acces("frais", 900))

        assertEquals("Jeton(frais) +1", appel(session(dossier.root), T0))
        val rafraichissement = serveur.requetes.last()
        assertEquals(
            listOf("POST", "/v1/auth/refresh", """{"refresh_token":"neuf"}""", "42", null),
            listOf(rafraichissement.methode, rafraichissement.chemin, String(rafraichissement.corps), rafraichissement.enTetes.getFirst("X-Client-Build"), rafraichissement.enTetes.getFirst("Authorization")),
        )
    }

    // ─── Les sept causes de la décision 7, et le retour ───────────────────────────────────────

    /**
     * Chaque cause d'une session perdue, puis une session neuve sur le même dossier : elle rend la
     * raison sans requête. La déconnexion voulue n'en laisse aucune.
     */
    @Test
    fun chaque_cause_se_retrouve_dans_une_session_neuve() {
        val causes = listOf(
            Triple("connexion sur un autre téléphone", refusee(refus(401, "session_remplacee")), "SessionPerdue(session_remplacee) +0"),
            Triple("compte supprimé, base restaurée", refusee(refus(401, "session_inconnue")), "SessionPerdue(session_inconnue) +0"),
            Triple("90 jours sans rafraîchissement", refusee(refus(401, "session_expiree")), "SessionPerdue(session_expiree) +0"),
            Triple("session fermée par l'administration", refusee(refus(401, "session_fermee")), "SessionPerdue(session_fermee) +0"),
            Triple("compte banni", refusee(refus(403, "compte_banni")), "SessionPerdue(compte_banni) +0"),
            Triple("fichier ou clé perdus", { d: File ->
                magasin(d).ecrire(SessionStockee(serveur.racine, RAFRAICHISSEMENT))
                Session(Magasin(d, CLE_PERDUE), ::client, { maintenant })
            }, "SessionPerdue(stockage) +0"),
            Triple("déconnexion volontaire", { d: File -> sessionStockee(d).seDeconnecter() }, "AucuneSession +0"),
        )

        for ((nom, cause, attendu) in causes) {
            val dossierDeCause = dossier.newFolder()
            cause(dossierDeCause)
            serveur.reponse = ReponseScriptee(200, acces("frais", 900))
            ecarts.checkThat(nom, appel(session(dossierDeCause), T0), equalTo(attendu))
        }
    }

    // Une cause venue du serveur : le rafraîchissement d'une session stockée reçoit [reponse].
    private fun refusee(reponse: ReponseScriptee) = { dossierDeCause: File ->
        serveur.reponse = reponse
        sessionStockee(dossierDeCause).jetonAcces(false)
    }

    @Test
    fun un_magasin_illisible_a_la_creation_rend_la_session_perdue_pour_stockage() {
        magasin(dossier.root).ecrire(SessionStockee(serveur.racine, RAFRAICHISSEMENT))

        val session = Session(Magasin(dossier.root, CLE_PERDUE), ::client, { maintenant })

        assertEquals("SessionPerdue(stockage) +0", appel(session, T0))
        assertEquals("aucune session, perte stockage", etat(dossier.root))
    }

    // Une raison qu'aucune version ne donne : un fichier d'une autre version, ou abîmé.
    @Test
    fun une_perte_notee_hors_des_raisons_connues_se_rend_en_session_fermee() {
        magasin(dossier.root).perdre("raison_d_une_autre_version")

        assertEquals("SessionPerdue(session_fermee) +0", appel(session(dossier.root), T0))
    }

    @Test
    fun une_connexion_reussie_efface_la_perte() {
        magasin(dossier.root).perdre("session_remplacee")
        val session = session(dossier.root)
        serveur.reponse = ReponseScriptee(200, connexion())

        session.ouvrir(serveur.racine, "jeton-google")

        assertEquals("session neuf, perte null", etat(dossier.root))
        serveur.reponse = ReponseScriptee(200, acces("frais", 900))
        assertEquals("Jeton(frais) +1", appel(session(dossier.root), T0))
    }

    // ─── Le nonce ─────────────────────────────────────────────────────────────────────────────

    @Test
    fun le_nonce_se_lit_dans_un_succes_et_tout_le_reste_est_un_echec() {
        val ferme = FauxServeur.racineFermee()
        val cas = listOf(
            Triple("200", ReponseScriptee(200, """{"nonce":"n-1","expires_in":600}"""), "Nonce(n-1)"),
            Triple("200 sans nonce", ReponseScriptee(200, "{}"), "Echec(ReponseInvalide)"),
            Triple("200 nonce vide", ReponseScriptee(200, """{"nonce":""}"""), "Echec(ReponseInvalide)"),
            Triple("200 nonce non textuel", ReponseScriptee(200, """{"nonce":42}"""), "Echec(ReponseInvalide)"),
            Triple("204", ReponseScriptee(204), "Echec(ReponseInvalide)"),
            Triple("429", refus(429, "trop_de_requetes"), "Echec(trop_de_requetes)"),
            Triple("500 sans corps", ReponseScriptee(500), "Echec(ErreurServeur)"),
        )

        for ((nom, reponse, attendu) in cas) {
            serveur.reponse = reponse
            ecarts.checkThat(nom, nonce(session(dossier.root).demanderNonce(serveur.racine)), equalTo(attendu))
        }
        ecarts.checkThat("port fermé", nonce(session(dossier.root).demanderNonce(ferme)), equalTo("Echec(ServeurInjoignable)"))
        for (recue in serveur.requetes) {
            ecarts.checkThat(listOf(recue.methode, recue.chemin, String(recue.corps), recue.enTetes.getFirst("Authorization")), equalTo(listOf<String?>("POST", "/v1/auth/nonce", "", null)))
        }
    }

    private fun nonce(reponse: ReponseNonce) = when (reponse) {
        is ReponseNonce.Nonce -> "Nonce(${reponse.valeur})"
        is ReponseNonce.Echec -> "Echec(${reponse.code})"
    }

    // ─── La déconnexion ───────────────────────────────────────────────────────────────────────

    // Le serveur prévenu au mieux : son issue ne change rien, et la déconnexion ne lève pas.
    @Test
    fun la_deconnexion_efface_la_session_quelle_que_soit_l_issue_de_la_requete() {
        val ferme = FauxServeur.racineFermee()
        val cas = listOf(
            Triple("204", serveur.racine, ReponseScriptee(204)),
            Triple("500", serveur.racine, ReponseScriptee(500)),
            Triple("port fermé", ferme, ReponseScriptee(204)),
        )

        for ((nom, racine, reponse) in cas) {
            val dossierDuCas = dossier.newFolder()
            val session = sessionStockee(dossierDuCas, racine)
            serveur.reponse = reponse

            session.seDeconnecter()

            ecarts.checkThat(nom, "${etat(dossierDuCas)} | ${appel(session, T0)}", equalTo("aucune session, perte null | AucuneSession +0"))
        }
        val deconnexions = serveur.requetes.map { listOf(it.methode, it.chemin, String(it.corps), it.enTetes.getFirst("Authorization")) }
        assertEquals(List(2) { listOf("POST", "/v1/auth/logout", """{"refresh_token":"$RAFRAICHISSEMENT"}""", null) }, deconnexions)
    }

    // Une configuration refusée et un fil interrompu lèvent hors de ClientHttp.envoyer : la session
    // s'efface quand même, puis l'exception passe.
    @Test
    fun la_deconnexion_efface_la_session_meme_quand_la_requete_leve() {
        val pannes = listOf(UnknownServiceException("configuration refusée"), InterruptedIOException("fil interrompu"))

        for (panne in pannes) {
            val dossierDuCas = dossier.newFolder()
            magasin(dossierDuCas).ecrire(SessionStockee(serveur.racine, RAFRAICHISSEMENT))
            val enPanne = { racine: String -> ClientHttp(racine, NUMERO_DE_BUILD, { true }, ouvrirConnexion = { throw panne }) }
            val session = Session(magasin(dossierDuCas), enPanne, { maintenant })

            val levee = runCatching { session.seDeconnecter() }.exceptionOrNull()

            ecarts.checkThat(panne.javaClass.simpleName, "${levee === panne} | ${etat(dossierDuCas)}", equalTo("true | aucune session, perte null"))
        }
    }

    // Sans session, rien ne part ; une perte notée s'efface : le joueur a choisi de partir.
    @Test
    fun la_deconnexion_sans_session_n_envoie_rien_et_efface_la_perte() {
        magasin(dossier.root).perdre("session_remplacee")
        val session = session(dossier.root)

        session.seDeconnecter()

        assertEquals("aucune session, perte null | AucuneSession +0", "${etat(dossier.root)} | ${appel(session, T0)}")
        assertEquals(0, serveur.requetes.size)
    }

    // ─── La suppression du compte ─────────────────────────────────────────────────────────────

    /**
     * Une suppression, depuis une session stockée sans jeton en mémoire : le premier appel
     * rafraîchit. Le faux serveur rend [reponses] dans l'ordre, puis un 500.
     */
    private fun supprimer(vararg reponses: ReponseScriptee): String {
        val dossierDuCas = dossier.newFolder()
        val session = sessionStockee(dossierDuCas)
        val avant = serveur.requetes.size
        serveur.suivantes.clear()
        serveur.suivantes.addAll(reponses)
        serveur.reponse = ReponseScriptee(500)
        maintenant = T0
        val reponse = when (val suppression = session.supprimerCompte()) {
            ReponseSuppression.Fait -> "Fait"
            is ReponseSuppression.Echec -> "Echec(${suppression.code})"
        }
        val requetes = serveur.requetes.drop(avant).map { "${it.methode} ${it.chemin} ${it.enTetes.getFirst("Authorization")}" }
        return "$reponse | $requetes | ${etat(dossierDuCas)}"
    }

    @Test
    fun la_suppression_suit_la_table_de_ses_reponses() {
        val rafraichi = ReponseScriptee(200, acces("acces", 900))
        val frais = ReponseScriptee(200, acces("frais", 900))
        val refresh = "POST /v1/auth/refresh null"
        val cas = listOf(
            Triple("204", supprimer(rafraichi, ReponseScriptee(204)), "Fait | [$refresh, DELETE /v1/compte Bearer acces] | aucune session, perte null"),
            // Un 401 se rejoue une fois, sur un jeton forcé.
            Triple("401 puis 204", supprimer(rafraichi, refus(401, "jeton_invalide"), frais, ReponseScriptee(204)), "Fait | [$refresh, DELETE /v1/compte Bearer acces, $refresh, DELETE /v1/compte Bearer frais] | aucune session, perte null"),
            Triple("401 deux fois", supprimer(rafraichi, refus(401, "jeton_invalide"), frais, refus(401, "jeton_invalide")), "Echec(jeton_invalide) | [$refresh, DELETE /v1/compte Bearer acces, $refresh, DELETE /v1/compte Bearer frais] | $GARDEE"),
            Triple("401, puis la session perdue", supprimer(rafraichi, refus(401, "jeton_invalide"), refus(401, "session_inconnue")), "Echec(session_inconnue) | [$refresh, DELETE /v1/compte Bearer acces, $refresh] | aucune session, perte session_inconnue"),
            // Jamais session_inconnue, que l'application lirait comme un compte supprimé (issue #191, décision 3).
            Triple("401, puis un refus inconnu", supprimer(rafraichi, refus(401, "jeton_invalide"), refus(401, "refus_a_venir")), "Echec(session_fermee) | [$refresh, DELETE /v1/compte Bearer acces, $refresh] | aucune session, perte session_fermee"),
            // Un compte banni ne se supprime pas depuis l'app ; la session reste à son rafraîchissement.
            Triple("403 compte_banni", supprimer(rafraichi, refus(403, "compte_banni")), "Echec(compte_banni) | [$refresh, DELETE /v1/compte Bearer acces] | $GARDEE"),
            Triple("500", supprimer(rafraichi, ReponseScriptee(500)), "Echec(ErreurServeur) | [$refresh, DELETE /v1/compte Bearer acces] | $GARDEE"),
            // Le jeton manque : le code de la réponse du jeton.
            Triple("rafraîchissement en panne", supprimer(ReponseScriptee(500)), "Echec(ErreurServeur) | [$refresh] | $GARDEE"),
            Triple("rafraîchissement refusé", supprimer(refus(401, "session_expiree")), "Echec(session_expiree) | [$refresh] | aucune session, perte session_expiree"),
            Triple("rafraîchissement en 426", supprimer(refus(426, "mise_a_jour_requise")), "Echec(mise_a_jour_requise) | [$refresh] | $GARDEE"),
        )

        for ((nom, vu, attendu) in cas) {
            ecarts.checkThat(nom, vu, equalTo(attendu))
        }
    }

    @Test
    fun la_suppression_sans_session_echoue_sans_requete() {
        val reponse = session(dossier.root).supprimerCompte()

        assertEquals("aucune_session", (reponse as ReponseSuppression.Echec).code)
        assertEquals(0, serveur.requetes.size)
    }

    @Test
    fun apres_la_suppression_il_n_y_a_plus_de_session() {
        val session = sessionStockee()
        serveur.suivantes.addAll(listOf(ReponseScriptee(200, acces("acces", 900)), ReponseScriptee(204)))
        session.supprimerCompte()

        assertEquals("AucuneSession +0", appel(session, T0))
    }

    // ─── Le disque d'abord ────────────────────────────────────────────────────────────────────

    /**
     * Un magasin qui lève en effaçant laisse la session en mémoire : l'appel suivant rafraîchit.
     *
     * Population : les écritures du magasin dans `Session`, 5 — la perte d'une session illisible à
     * la création (le constructeur lève, et rien n'est encore en mémoire : test suivant), la
     * connexion (tests du fichier écrit avant la réponse), la perte, la déconnexion et la
     * suppression, ici. Le magasin lève parce qu'un dossier non vide a pris la place du fichier de
     * la session.
     */
    @Test
    fun une_panne_du_disque_laisse_la_session_en_memoire() {
        val cas = listOf<Triple<String, List<ReponseScriptee>, (Session) -> Any>>(
            Triple("perte", listOf(refus(401, "session_remplacee")), { it.jetonAcces(false) }),
            Triple("déconnexion", listOf(ReponseScriptee(204)), { it.seDeconnecter() }),
            Triple("suppression", listOf(ReponseScriptee(200, acces("acces", 900)), ReponseScriptee(204)), { it.supprimerCompte() }),
        )

        for ((nom, reponses, geste) in cas) {
            val dossierDuCas = dossier.newFolder()
            val session = sessionStockee(dossierDuCas)
            File(dossierDuCas, "session").run {
                delete()
                mkdir()
                File(this, "occupe").writeText("")
            }
            serveur.suivantes.clear()
            serveur.suivantes.addAll(reponses)

            val leve = runCatching { geste(session) }.exceptionOrNull()

            serveur.reponse = ReponseScriptee(200, acces("frais", 900))
            ecarts.checkThat(nom, "${leve is IOException} | ${appel(session, T0, forcer = true)}", equalTo("true | Jeton(frais) +1"))
        }
    }

    // Une panne du disque n'est pas une session perdue : la création lève, et rien ne s'efface.
    @Test
    fun un_magasin_qui_ne_se_lit_pas_fait_lever_la_creation() {
        File(dossier.newFolder("session"), "occupe").writeText("")

        assertThrows(IOException::class.java) { session(dossier.root) }
        assertNull(magasin(dossier.root).perte())
    }

    // ─── Les secrets ──────────────────────────────────────────────────────────────────────────

    @Test
    fun le_texte_des_reponses_ne_porte_aucun_secret() {
        val jeton = ReponseJeton.Jeton("secret-d-acces", 1_000_900L)
        val texte = "$jeton ${ReponseConnexion.Ouverte(jeton, "compte-1", null)} ${ReponseNonce.Nonce("secret-de-nonce")}"

        assertFalse(texte, texte.contains("secret"))
    }

    private companion object {
        const val NUMERO_DE_BUILD = 42L

        // Court, pour qu'une réponse retenue expire vite ; large devant celles du faux serveur.
        const val DELAI_DE_LECTURE_MS = 1_000

        // L'horloge au premier appel, en millisecondes depuis l'epoch : 1 000 000 s tout rond.
        const val T0 = 1_000_000_000L
        const val UN_JOUR_MS = 86_400_000L

        const val RAFRAICHISSEMENT = "rafraichissement"
        const val GARDEE = "session $RAFRAICHISSEMENT, perte null"

        fun acces(valeur: String, dureeS: Int) = """{"access_token":"$valeur","expires_in":$dureeS}"""

        fun refus(code: String) = """{"detail":{"code":"$code"}}"""

        fun refus(statut: Int, code: String) = ReponseScriptee(statut, refus(code))

        // Un objet JSON de champs en JSON brut ; un champ à null est absent.
        fun objet(vararg champs: Pair<String, String?>) =
            champs.filter { it.second != null }.joinToString(",", "{", "}") { "\"${it.first}\":${it.second}" }

        // Le corps d'une connexion réussie, chaque champ remplaçable.
        fun connexion(
            acces: String? = "\"acces\"",
            duree: String? = "900",
            rafraichissement: String? = "\"neuf\"",
            id: String? = "\"compte-1\"",
            pseudo: String? = "null",
            compte: String? = objet("id" to id, "pseudo" to pseudo),
        ) = objet("access_token" to acces, "expires_in" to duree, "refresh_token" to rafraichissement, "account" to compte)

        // Une clé qui déchiffre encore, mais ne chiffre plus : le magasin se lit et ne s'écrit pas.
        val ECRITURE_IMPOSSIBLE = object : Chiffre {
            private val factice = ChiffreFactice()
            override fun chiffrer(clair: ByteArray): ByteArray = throw ProviderException("clé inutilisable")
            override fun dechiffrer(chiffre: ByteArray) = factice.dechiffrer(chiffre)
        }

        // Une clé perdue : rien de ce qui a été chiffré ne se relit.
        val CLE_PERDUE = object : Chiffre {
            override fun chiffrer(clair: ByteArray): ByteArray = throw ProviderException("clé perdue")
            override fun dechiffrer(chiffre: ByteArray): ByteArray = throw ProviderException("clé perdue")
        }

        // Une panne : la session gardée, pas de requête avant l'échéance, une après.
        fun reseau(issue: Issue) = Vu("Reseau($issue)", GARDEE, listOf("Reseau($issue) +0", "Jeton(frais) +1"))

        // Une perte : le magasin effacé, la raison notée, plus aucune requête.
        fun perdue(raison: String) = Vu("SessionPerdue($raison)", "aucune session, perte $raison", listOf("SessionPerdue($raison) +0"))
    }
}
