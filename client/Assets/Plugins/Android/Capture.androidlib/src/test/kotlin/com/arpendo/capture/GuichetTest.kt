package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.io.IOException

/**
 * Le guichet de la session, hors d'Android : chaque réponse de [Session] codée en courrier, et la ligne
 * de journal qui la résume.
 */
class GuichetTest {

    /**
     * Une réponse de [Session], ce que le guichet en fait, et la ligne de journal de la demande
     * [demande] qui l'a obtenue.
     */
    private class Ligne(val reponse: Courrier, val what: Int, val valeurs: Map<String, Any>, val demande: Nature, val journal: String)

    @get:Rule
    val ecarts = ErrorCollector()

    @get:Rule
    val dossier = TemporaryFolder()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    private val journal = mutableListOf<String>()

    private val session by lazy {
        Session(Magasin(dossier.root, ChiffreFactice()), { racine -> ClientHttp(racine, NUMERO_DE_BUILD, { true }) }, { T0 })
    }

    private val jeton = ReponseJeton.Jeton("jeton-secret", 1_000_900L)

    private val table = listOf(
        Ligne(Guichet.coder(ReponseNonce.Nonce("nonce-secret")), 101, mapOf("valeur" to "nonce-secret"), Nature.DEMANDE_NONCE, "demande_nonce → nonce"),
        Ligne(Guichet.coder(ReponseNonce.Echec("PasDeReseau")), 109, mapOf("code" to "PasDeReseau"), Nature.DEMANDE_NONCE, "demande_nonce → echec(PasDeReseau)"),
        Ligne(
            Guichet.coder(ReponseConnexion.Ouverte(jeton, "compte-secret", "pseudo-secret")),
            102,
            mapOf("jeton" to "jeton-secret", "exp" to 1_000_900L, "compte_id" to "compte-secret", "pseudo" to "pseudo-secret"),
            Nature.DEMANDE_CONNEXION,
            "demande_connexion → session_ouverte",
        ),
        Ligne(
            Guichet.coder(ReponseConnexion.Ouverte(jeton, "compte-secret", null)),
            102,
            mapOf("jeton" to "jeton-secret", "exp" to 1_000_900L, "compte_id" to "compte-secret"),
            Nature.DEMANDE_CONNEXION,
            "demande_connexion → session_ouverte",
        ),
        Ligne(Guichet.coder(ReponseConnexion.Echec("id_token_invalide")), 109, mapOf("code" to "id_token_invalide"), Nature.DEMANDE_CONNEXION, "demande_connexion → echec(id_token_invalide)"),
        Ligne(Guichet.coder(jeton), 103, mapOf("valeur" to "jeton-secret", "exp" to 1_000_900L), Nature.DEMANDE_JETON_ACCES, "demande_jeton_acces → jeton"),
        Ligne(Guichet.coder(ReponseJeton.AucuneSession), 104, emptyMap(), Nature.DEMANDE_JETON_ACCES, "demande_jeton_acces → aucune_session"),
        Ligne(Guichet.coder(ReponseJeton.SessionPerdue("compte_banni")), 105, mapOf("raison" to "compte_banni"), Nature.DEMANDE_JETON_ACCES, "demande_jeton_acces → session_perdue(compte_banni)"),
        Ligne(Guichet.coder(ReponseJeton.Reseau(Issue.PasDeReseau)), 106, mapOf("issue" to "PasDeReseau"), Nature.DEMANDE_JETON_ACCES, "demande_jeton_acces → reseau(PasDeReseau)"),
        Ligne(Guichet.coder(ReponseJeton.MiseAJourRequise), 107, emptyMap(), Nature.DEMANDE_JETON_ACCES, "demande_jeton_acces → mise_a_jour_requise"),
        Ligne(Guichet.coder(ReponseSuppression.Fait), 108, emptyMap(), Nature.DEMANDE_SUPPRESSION, "demande_suppression → fait"),
        Ligne(Guichet.coder(ReponseSuppression.Echec("aucune_session")), 109, mapOf("code" to "aucune_session"), Nature.DEMANDE_SUPPRESSION, "demande_suppression → echec(aucune_session)"),
    )

    // La demande traitée par la session du test : sa réponse, en texte, et le chemin de chaque requête
    // que le faux serveur a reçue pour elle.
    private fun traiter(demande: Courrier): String {
        val avant = serveur.requetes.size
        val reponse = Guichet.traiter(demande, { session }, journal::add)
        val requetes = serveur.requetes.drop(avant).map { "${it.methode} ${it.chemin}" }
        return "${Nature.de(reponse.what)} ${reponse.valeurs.toSortedMap()} $requetes"
    }

    private fun connecter() {
        serveur.reponse = ReponseScriptee(200, CONNEXION)
        traiter(Courrier(Nature.DEMANDE_CONNEXION, mapOf("racine" to serveur.racine, "id_token" to "google")))
    }

    // ─── Le codage des réponses et le journal ────────────────────────────────────────────────

    @Test
    fun chaque_reponse_de_la_session_a_son_what_et_ses_valeurs() {
        table.forEach { ligne ->
            ecarts.checkThat(ligne.journal, ligne.reponse.what, equalTo(ligne.what))
            ecarts.checkThat(ligne.journal, ligne.reponse.valeurs, equalTo(ligne.valeurs))
        }
    }

    @Test
    fun la_table_couvre_chaque_reponse_du_relais() {
        val reponses = Nature.entries.map { it.what }.filter { it in 101..200 }.toSet()

        assertEquals(reponses, table.map { it.what }.toSet())
    }

    @Test
    fun le_journal_nomme_la_demande_et_la_reponse_sans_aucun_jeton() {
        table.forEach { ligne ->
            ecarts.checkThat(Guichet.resumer(Courrier(ligne.demande), ligne.reponse), equalTo(ligne.journal))
        }
    }

    // ─── Le traitement d'une demande, par la session du test ─────────────────────────────────

    @Test
    fun la_demande_d_un_nonce_porte_sa_racine_a_la_session() {
        serveur.reponse = ReponseScriptee(200, """{"nonce":"n-1"}""")

        assertEquals("NONCE {valeur=n-1} [POST /v1/auth/nonce]", traiter(Courrier(Nature.DEMANDE_NONCE, mapOf("racine" to serveur.racine))))
    }

    @Test
    fun la_demande_de_connexion_porte_le_jeton_de_google_a_la_session() {
        serveur.reponse = ReponseScriptee(200, CONNEXION)

        val reponse = traiter(Courrier(Nature.DEMANDE_CONNEXION, mapOf("racine" to serveur.racine, "id_token" to "google-1")))

        assertEquals("SESSION_OUVERTE {compte_id=compte-1, exp=1000900, jeton=acces} [POST /v1/auth/google]", reponse)
        assertEquals("""{"id_token":"google-1"}""", String(serveur.requetes.last().corps, Charsets.UTF_8))
    }

    @Test
    fun la_demande_du_jeton_porte_forcer_a_la_session() {
        connecter()
        serveur.reponse = ReponseScriptee(200, """{"access_token":"frais","expires_in":900}""")

        val vus = listOf(false, true).map { traiter(Courrier(Nature.DEMANDE_JETON_ACCES, mapOf("forcer" to it))) }

        assertEquals(listOf("JETON {exp=1000900, valeur=acces} []", "JETON {exp=1000900, valeur=frais} [POST /v1/auth/refresh]"), vus)
    }

    @Test
    fun la_demande_de_deconnexion_rend_fait() {
        connecter()
        serveur.reponse = ReponseScriptee(204)

        assertEquals("FAIT {} [POST /v1/auth/logout]", traiter(Courrier(Nature.DEMANDE_DECONNEXION)))
    }

    @Test
    fun la_demande_de_suppression_rend_la_reponse_de_la_session() {
        connecter()
        serveur.reponse = ReponseScriptee(204)

        assertEquals("FAIT {} [DELETE /v1/compte]", traiter(Courrier(Nature.DEMANDE_SUPPRESSION)))
    }

    @Test
    fun une_exception_de_la_session_rend_un_echec_interne_et_journalise_sa_classe_sans_son_message() {
        val reponse = Guichet.traiter(Courrier(Nature.DEMANDE_JETON_ACCES, mapOf("forcer" to false)), { throw IOException("jeton-secret") }, journal::add)

        assertEquals("ECHEC {code=interne}", "${Nature.de(reponse.what)} ${reponse.valeurs}")
        assertEquals(listOf("demande_jeton_acces → echec(interne) : java.io.IOException"), journal)
    }

    @Test
    fun une_demande_mal_formee_ou_inconnue_rend_un_echec_interne_sans_requete() {
        val demandes = mapOf(
            "racine absente" to Courrier(Nature.DEMANDE_NONCE),
            "id_token absent" to Courrier(Nature.DEMANDE_CONNEXION, mapOf("racine" to serveur.racine)),
            "forcer non booléen" to Courrier(Nature.DEMANDE_JETON_ACCES, mapOf("forcer" to "true")),
            "what d'une réponse" to Courrier(Nature.JETON),
            "what d'un événement" to Courrier(Nature.PERTE),
            "demande du moteur" to Courrier(Nature.DEMANDE_ARRET),
            "what inconnu" to Courrier(42),
        )

        demandes.forEach { (cas, demande) -> ecarts.checkThat(cas, traiter(demande), equalTo("ECHEC {code=interne} []")) }
    }

    private companion object {
        const val NUMERO_DE_BUILD = 42L

        // L'horloge de la session, en millisecondes : 1 000 000 s tout rond.
        const val T0 = 1_000_000_000L

        const val CONNEXION =
            """{"access_token":"acces","expires_in":900,"refresh_token":"r","account":{"id":"compte-1","pseudo":null}}"""
    }
}
