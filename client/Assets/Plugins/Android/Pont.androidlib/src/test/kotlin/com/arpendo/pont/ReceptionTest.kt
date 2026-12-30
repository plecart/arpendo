package com.arpendo.pont

import org.hamcrest.CoreMatchers.equalTo
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector

/** Chaque réponse de `:capture`, reçue en appel d'un [Rappel]. */
class ReceptionTest {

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
        Triple(Courrier(205), null, "echec(interne)"),
    )

    @Test
    fun chaque_reponse_appelle_son_rappel() {
        table.forEach { (reponse, adresse, attendu) ->
            val rappel = RappelNote()
            rappel.recevoir(reponse, adresse)
            ecarts.checkThat(attendu, rappel.appels, equalTo(listOf(attendu)))
        }
    }

    /**
     * Une réponse mal formée rend un seul `echec(interne)`, sans lever : [recevoir] tourne sur le fil
     * principal d'Android, où une exception tuerait le processus Unity sans que le C# reçoive rien.
     *
     * Le cliquet : les valeurs que [recevoir] lit d'une réponse, recensées depuis les natures de
     * réponse et leurs clés ([Nature]) — 4 pour `session_ouverte` (`jeton`, `exp`, `compte_id`,
     * `pseudo`), 2 pour `jeton` (`valeur`, `exp`), 1 pour `session_perdue`, `reseau` et `echec` :
     * 9 lectures, 9 levaient. Un cas par lecture, la valeur absente ou d'un autre type ; `pseudo`,
     * facultatif, d'un autre type seulement.
     */
    @Test
    fun une_reponse_mal_formee_rend_un_seul_echec_interne() {
        val malFormees = mapOf(
            "jeton absent" to Courrier(102, mapOf("exp" to 1L, "compte_id" to "c-1")),
            "exp en Int" to Courrier(102, mapOf("jeton" to "acces", "exp" to 1, "compte_id" to "c-1")),
            "compte_id absent" to Courrier(102, mapOf("jeton" to "acces", "exp" to 1L)),
            "pseudo en Long" to Courrier(102, mapOf("jeton" to "acces", "exp" to 1L, "compte_id" to "c-1", "pseudo" to 7L)),
            "valeur du jeton en booléen" to Courrier(103, mapOf("valeur" to true, "exp" to 1L)),
            "exp du jeton absent" to Courrier(103, mapOf("valeur" to "acces")),
            "raison absente" to Courrier(105),
            "issue en Long" to Courrier(106, mapOf("issue" to 3L)),
            "code absent" to Courrier(109),
        )

        malFormees.forEach { (cas, reponse) ->
            val rappel = RappelNote()
            rappel.recevoir(reponse, "lou@example.org")
            ecarts.checkThat(cas, rappel.appels, equalTo(listOf("echec(interne)")))
        }
    }

    @Test
    fun la_table_couvre_chaque_reponse_du_relais() {
        val reponses = Nature.entries.map { it.what }.filter { it in 101..200 }.toSet()

        assertEquals(reponses, table.map { it.first.what }.filter { it in reponses }.toSet())
    }
}
