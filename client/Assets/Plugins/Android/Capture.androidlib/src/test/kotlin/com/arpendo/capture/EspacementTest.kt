package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test

/** L'espacement des reprises : 1 s, doublé à chaque échec, plafonné à 30 s (story 73). */
class EspacementTest {

    @Test
    fun les_delais_doublent_de_1_s_jusqu_au_plafond_de_30_s() {
        val espacement = Espacement()

        assertEquals(
            listOf(1_000L, 2_000L, 4_000L, 8_000L, 16_000L, 30_000L, 30_000L, 30_000L),
            List(8) { espacement.suivant() },
        )
    }

    @Test
    fun la_remise_a_zero_repart_de_1_s() {
        val espacement = Espacement()
        repeat(7) { espacement.suivant() }

        espacement.reinitialiser()

        assertEquals(listOf(1_000L, 2_000L), List(2) { espacement.suivant() })
    }
}
