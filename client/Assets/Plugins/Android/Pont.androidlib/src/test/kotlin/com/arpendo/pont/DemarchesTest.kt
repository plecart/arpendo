package com.arpendo.pont

import org.hamcrest.CoreMatchers.equalTo
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector

/**
 * Les enchaînements de la façade, hors d'Android : `:capture` joué par un [Relais] lié à des réponses
 * écrites, Credential Manager par une [ConnexionGoogle] factice. Un seul journal note, dans l'ordre,
 * les demandes parties vers `:capture`, les gestes de Google et les appels du rappel.
 *
 * Le cliquet : les enchaînements recensés depuis les méthodes de la façade (`contrats/pont.json`,
 * groupe `methodes`), qui passent par le relais — quatre pour la session, le constructeur et
 * `numeroDeBuild` n'y passant pas ; la capture a le sien, `DemarchesDeCaptureTest` —, et leurs chemins :
 * 3 pour la connexion (nonce refusé, feuille sans jeton, succès), 1 pour le jeton, 2 pour la déconnexion
 * et 2 pour la suppression (`fait` ou non). 8 chemins, 8 sans test avant ce fichier ; chacun a son cas
 * ci-dessous.
 */
class DemarchesTest {

    @get:Rule
    val ecarts = ErrorCollector()

    private val journal = mutableListOf<String>()
    private val rappel = RappelNote(journal)
    private val google = GoogleFactice()
    private val relais = Relais()
    private val demarches = Demarches(relais, google)

    // La réponse de :capture à chaque demande ; une demande sans réponse écrite reste en attente.
    private val reponses = mutableMapOf<Nature, Courrier>()

    init {
        relais.relier { id, demande ->
            val nature = Nature.de(demande.what)!!
            journal += "${nature.nom}${demande.valeurs.toSortedMap()}"
            reponses[nature]?.let { relais.recevoir(id, it) }
        }
    }

    /**
     * Credential Manager : la feuille rend [compte] — le jeton de Google et l'adresse —, ou se ferme
     * s'il est nul. L'effacement, lui, ne finit qu'à [finirEffacement], comme le vrai, qui répond plus
     * tard : un `fait()` noté avant `effacé` n'aurait pas attendu sa fin.
     */
    private inner class GoogleFactice : ConnexionGoogle {
        var compte: Pair<String, String?>? = "id-google" to "lou@example.org"
        private var effacement: (() -> Unit)? = null

        override fun obtenir(clientWeb: String, nonce: String, rappel: Rappel, suite: (idToken: String, adresse: String?) -> Unit) {
            journal += "obtenir($clientWeb, $nonce)"
            val compte = compte
            if (compte == null) rappel.annule() else suite(compte.first, compte.second)
        }

        override fun effacer(fini: () -> Unit) {
            journal += "effacer"
            effacement = fini
        }

        fun finirEffacement() {
            val fini = effacement ?: return
            effacement = null
            journal += "effacé"
            fini()
        }
    }

    // La connexion, et le journal qu'elle a écrit.
    private fun seConnecter(): List<String> {
        demarches.seConnecter(CLIENT_WEB, RACINE, rappel)
        return journal.toList()
    }

    // ─── La connexion ────────────────────────────────────────────────────────────────────────

    // Un échec, un nonce sans valeur, et une autre réponse qui porte une valeur : le jeton d'accès ne
    // part pas en nonce vers Credential Manager.
    @Test
    fun un_nonce_refuse_rend_sa_reponse_sans_credential_manager() {
        val refus = mapOf(
            Courrier(Nature.ECHEC, mapOf(Cle.CODE to "PasDeReseau")) to "echec(PasDeReseau)",
            Courrier(Nature.NONCE) to "echec(interne)",
            Courrier(Nature.JETON, mapOf(Cle.VALEUR to "acces", Cle.EXP to 1_000_900L)) to "jeton(acces, 1000900)",
        )

        refus.forEach { (reponse, attendu) ->
            journal.clear()
            reponses[Nature.DEMANDE_NONCE] = reponse
            ecarts.checkThat(attendu, seConnecter(), equalTo(listOf("demande_nonce{racine=$RACINE}", attendu)))
        }
    }

    @Test
    fun une_feuille_fermee_rend_annule_sans_connexion() {
        reponses[Nature.DEMANDE_NONCE] = NONCE
        google.compte = null

        assertEquals(listOf("demande_nonce{racine=$RACINE}", "obtenir($CLIENT_WEB, n-1)", "annule()"), seConnecter())
    }

    @Test
    fun un_compte_google_envoie_la_connexion_et_rend_la_session_avec_son_adresse() {
        reponses[Nature.DEMANDE_NONCE] = NONCE
        reponses[Nature.DEMANDE_CONNEXION] = Courrier(
            Nature.SESSION_OUVERTE,
            mapOf(Cle.JETON to "acces", Cle.EXP to 1_000_900L, Cle.COMPTE_ID to "c-1", Cle.PSEUDO to "Lou"),
        )

        assertEquals(
            listOf(
                "demande_nonce{racine=$RACINE}",
                "obtenir($CLIENT_WEB, n-1)",
                "demande_connexion{id_token=id-google, racine=$RACINE}",
                "sessionOuverte(acces, 1000900, c-1, Lou, lou@example.org)",
            ),
            seConnecter(),
        )
    }

    // ─── Le jeton ────────────────────────────────────────────────────────────────────────────

    @Test
    fun le_jeton_porte_forcer_a_capture_et_rend_sa_reponse() {
        reponses[Nature.DEMANDE_JETON_ACCES] = Courrier(Nature.JETON, mapOf(Cle.VALEUR to "acces", Cle.EXP to 1_000_900L))

        listOf(false, true).forEach { demarches.jetonAcces(it, rappel) }

        assertEquals(
            listOf("demande_jeton_acces{forcer=false}", "jeton(acces, 1000900)", "demande_jeton_acces{forcer=true}", "jeton(acces, 1000900)"),
            journal,
        )
    }

    // ─── La déconnexion et la suppression ────────────────────────────────────────────────────

    @Test
    fun la_deconnexion_et_la_suppression_effacent_google_sur_fait_seulement_puis_rappellent_fait() {
        val appels = mapOf<Nature, (Rappel) -> Unit>(
            Nature.DEMANDE_DECONNEXION to demarches::seDeconnecter,
            Nature.DEMANDE_SUPPRESSION to demarches::supprimerCompte,
        )
        val cas = listOf(
            Triple(Nature.DEMANDE_DECONNEXION, Courrier(Nature.FAIT), listOf("demande_deconnexion{}", "effacer", "effacé", "fait()")),
            Triple(Nature.DEMANDE_DECONNEXION, echec("interne"), listOf("demande_deconnexion{}", "echec(interne)")),
            Triple(Nature.DEMANDE_SUPPRESSION, Courrier(Nature.FAIT), listOf("demande_suppression{}", "effacer", "effacé", "fait()")),
            Triple(Nature.DEMANDE_SUPPRESSION, echec("aucune_session"), listOf("demande_suppression{}", "echec(aucune_session)")),
        )

        cas.forEach { (demande, reponse, attendu) ->
            journal.clear()
            reponses[demande] = reponse
            appels.getValue(demande)(rappel)
            google.finirEffacement()
            ecarts.checkThat("${demande.nom} → ${Nature.de(reponse.what)?.nom}", journal.toList(), equalTo(attendu))
        }
    }

    private fun echec(code: String) = Courrier(Nature.ECHEC, mapOf(Cle.CODE to code))

    private companion object {
        const val CLIENT_WEB = "client-web"
        const val RACINE = "https://api.example.org"
        val NONCE = Courrier(Nature.NONCE, mapOf(Cle.VALEUR to "n-1"))
    }
}
