package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test

/** La cadence du GPS (cadrage §9.1 ; issue #228, décision 4). */
class CadenceTest {

    @Test
    fun en_arriere_plan_l_intervalle_est_le_plus_petit_palier_qui_tienne_les_50_m() {
        val attendus = listOf(
            null to 30_000L,
            Double.NaN to 30_000L,
            0.0 to 30_000L,
            1.4 to 30_000L,
            2.49 to 30_000L,
            2.5 to 20_000L,
            4.99 to 20_000L,
            5.0 to 10_000L,
            VITESSE_DU_PLAFOND_MPS to 10_000L,
            9.99 to 10_000L,
            10.0 to 5_000L,
            80.0 to 5_000L,
            Double.POSITIVE_INFINITY to 5_000L,
        )

        assertEquals(attendus, attendus.map { (vitesse, _) -> vitesse to Cadence.intervalleMs(premierPlan = false, vitesse) })
    }

    @Test
    fun au_premier_plan_l_intervalle_est_d_une_seconde_a_toute_vitesse() {
        for (vitesse in listOf(null, 0.0, 1.4, VITESSE_DU_PLAFOND_MPS, 80.0)) {
            assertEquals("$vitesse m/s", 1_000L, Cadence.intervalleMs(premierPlan = true, vitesse))
        }
    }

    @Test
    fun la_vitesse_est_le_deplacement_net_par_seconde() {
        val depart = fabriquee(instantMs = 5_000)

        assertEquals(3.0, vitesseMps(depart, fabriquee(instantMs = 25_000, nordM = 60.0)), 0.001)
        assertEquals(0.0, vitesseMps(depart, fabriquee(instantMs = 25_000)), 0.0)
    }
}
