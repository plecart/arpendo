package com.arpendo.pont

import org.hamcrest.CoreMatchers.equalTo
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector

/** Chaque réponse de `:capture`, reçue en appel d'un [Rappel]. */
class ReceptionTest {

    /** Un rappel qui note chacun de ses appels, en texte. */
    private class RappelNote : Rappel {
        val appels = mutableListOf<String>()
        override fun sessionOuverte(jeton: String, exp: Long, compteId: String, pseudo: String?, adresse: String?) {
            appels += "sessionOuverte($jeton, $exp, $compteId, $pseudo, $adresse)"
        }
        override fun annule() {
            appels += "annule()"
        }
        override fun echec(code: String) {
            appels += "echec($code)"
        }
        override fun jeton(valeur: String, exp: Long) {
            appels += "jeton($valeur, $exp)"
        }
        override fun aucuneSession() {
            appels += "aucuneSession()"
        }
        override fun sessionPerdue(raison: String) {
            appels += "sessionPerdue($raison)"
        }
        override fun reseau(issue: String) {
            appels += "reseau($issue)"
        }
        override fun miseAJourRequise() {
            appels += "miseAJourRequise()"
        }
        override fun fait() {
            appels += "fait()"
        }
    }

    @get:Rule
    val ecarts = ErrorCollector()

    // Une réponse, l'adresse de Google qui l'accompagne, et l'appel attendu.
    private val table = listOf(
        Triple(Courrier(102, mapOf("jeton" to "acces", "exp" to 1_000_900L, "compte_id" to "c-1", "pseudo" to "Lou")), "lou@example.org", "sessionOuverte(acces, 1000900, c-1, Lou, lou@example.org)"),
        Triple(Courrier(102, mapOf("jeton" to "acces", "exp" to 1_000_900L, "compte_id" to "c-1")), "lou@example.org", "sessionOuverte(acces, 1000900, c-1, null, lou@example.org)"),
        Triple(Courrier(103, mapOf("valeur" to "acces", "exp" to 1_000_900L)), null, "jeton(acces, 1000900)"),
        Triple(Courrier(104), null, "aucuneSession()"),
        Triple(Courrier(105, mapOf("raison" to "session_remplacee")), null, "sessionPerdue(session_remplacee)"),
        Triple(Courrier(106, mapOf("issue" to "PasDeReseau")), null, "reseau(PasDeReseau)"),
        Triple(Courrier(107), null, "miseAJourRequise()"),
        Triple(Courrier(108), null, "fait()"),
        Triple(Courrier(109, mapOf("code" to "stockage")), null, "echec(stockage)"),
        Triple(Courrier(101, mapOf("valeur" to "nonce")), null, "echec(interne)"),
        Triple(Courrier(42), null, "echec(interne)"),
    )

    @Test
    fun chaque_reponse_appelle_son_rappel() {
        table.forEach { (reponse, adresse, attendu) ->
            val rappel = RappelNote()
            rappel.recevoir(reponse, adresse)
            ecarts.checkThat(attendu, rappel.appels, equalTo(listOf(attendu)))
        }
    }

    @Test
    fun la_table_couvre_chaque_reponse_du_relais() {
        val reponses = Nature.entries.filterNot { it.name.startsWith("DEMANDE_") }.map { it.what }.toSet()

        assertEquals(reponses, table.map { it.first.what }.filter { it in reponses }.toSet())
    }
}
