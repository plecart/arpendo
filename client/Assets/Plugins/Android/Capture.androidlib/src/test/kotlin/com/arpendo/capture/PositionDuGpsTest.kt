package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

/** La traduction d'une position d'Android. */
class PositionDuGpsTest {

    private fun position(margeM: Float? = 12.5f, instantNs: Long = 5_000_999_999, simulee: Boolean = false) =
        positionDuGps(48.8584, 2.2945, margeM, instantNs, simulee, maintenantMs = 6_000)

    @Test
    fun elle_garde_ses_coordonnees_sa_marge_et_son_drapeau_et_date_en_millisecondes() {
        for (simulee in listOf(false, true)) {
            assertEquals(listOf(48.8584, 2.2945, 12.5f, 5_000L, simulee), position(simulee = simulee)?.valeurs())
        }
    }

    @Test
    fun sans_marge_d_erreur_elle_s_ignore() = assertNull(position(margeM = null))

    @Test
    fun datee_dans_le_futur_elle_est_ramenee_a_maintenant() = assertEquals(6_000L, position(instantNs = 9_000_000_000)?.instantMs)
}
