package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test

class MesureDesMargesTest {

    private val journal = mutableListOf<String>()
    private val mesure = MesureDesMarges(journal::add)

    @Test
    fun chaque_marge_entre_dans_sa_tranche_sa_borne_comprise_satellites_et_hybrides_a_part() {
        // 30 m, le seuil du serveur, compte encore ; au-delà, non.
        listOf(3f, 10f, 10.1f, 20f, 30f, 30.1f, 50f, 99f, 100f, 2_000f).forEach { mesure.noter(it, satellites = 5, maintenantMs = 0) }
        listOf(29f, 31f).forEach { mesure.noter(it, satellites = 0, maintenantMs = 0) }

        mesure.noter(1f, satellites = 1, maintenantMs = 60_000)

        assertEquals(listOf("marges : satellites ≤10:3 ≤20:2 ≤30:1 ≤50:2 ≤100:2 >100:1 · hybrides ≤10:0 ≤20:0 ≤30:1 ≤50:1 ≤100:0 >100:0"), journal)
    }

    @Test
    fun une_ligne_par_minute_au_plus_et_aucune_sans_position() {
        for (seconde in 0..150L) mesure.noter(12f, satellites = 0, maintenantMs = 7_000 + seconde * 1_000)

        assertEquals(listOf(61, 121), journal.map { it.substringAfter("hybrides").substringAfter("≤20:").substringBefore(" ").toInt() })
    }
}
