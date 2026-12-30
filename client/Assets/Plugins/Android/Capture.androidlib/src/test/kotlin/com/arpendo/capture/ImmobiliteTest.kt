package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/** L'immobilité du joueur (cadrage §9.1 ; issue #228, décision 5). */
class ImmobiliteTest {

    private val immobilite = Immobilite()

    @Test
    fun le_joueur_est_immobile_apres_120_s_sur_place() {
        val verdicts = listOf(0L, 1_000, 119_999, 120_000, 121_000).associateWith { immobilite.juger(fabriquee(it)) }

        assertEquals(mapOf(0L to false, 1_000L to false, 119_999L to false, 120_000L to true, 121_000L to true), verdicts)
    }

    @Test
    fun seul_un_ecart_au_dela_du_rayon_et_de_la_marge_reveille() {
        class Cas(val ecartM: Double, val margeM: Float, val immobile: Boolean)

        listOf(
            Cas(24.9, 10f, immobile = true),
            Cas(25.1, 10f, immobile = false),
            Cas(25.1, 25f, immobile = false),
            Cas(30.0, 40f, immobile = true),
            Cas(39.9, 40f, immobile = true),
            Cas(40.1, 40f, immobile = false),
            Cas(50.0, 40f, immobile = false),
        ).forEach { cas ->
            val immobilite = endormie()
            val nom = "${cas.ecartM} m d'écart, ${cas.margeM} m de marge"

            assertEquals(nom, cas.immobile, immobilite.juger(fabriquee(121_000, nordM = cas.ecartM, margeM = cas.margeM)))
        }
    }

    @Test
    fun une_derive_lente_finit_par_sortir_du_rayon() {
        // 20 m par minute : jamais plus de 20 m d'une position à la suivante, 40 m en 2 min.
        val verdicts = (0..5).map { immobilite.juger(fabriquee(it * 60_000L, estM = 20.0 * it)) }

        assertEquals(List(6) { false }, verdicts)
    }

    @Test
    fun sorti_du_rayon_le_joueur_se_rendort_120_s_plus_tard_la_ou_il_est() {
        val immobilite = endormie()

        val verdicts = listOf(130_000L, 249_999, 250_000).map { immobilite.juger(fabriquee(it, nordM = 60.0)) }

        assertEquals(listOf(false, false, true), verdicts)
    }

    @Test
    fun le_capteur_de_mouvement_remet_tout_a_zero() {
        val immobilite = endormie()

        immobilite.reveiller()

        val verdicts = listOf(121_000L, 240_999, 241_000).map { immobilite.juger(fabriquee(it)) }
        assertEquals(listOf(false, false, true), verdicts)
    }

    @Test
    fun un_reveil_avant_toute_position_est_sans_effet() {
        immobilite.reveiller()

        assertFalse(immobilite.juger(fabriquee(instantMs = 500_000)))
    }

    /** Une immobilité où le joueur dort depuis 120 s, ancré à l'origine des positions fabriquées. */
    private fun endormie() = Immobilite().apply {
        juger(fabriquee(instantMs = 0))
        assertTrue(juger(fabriquee(instantMs = 120_000)))
    }
}
