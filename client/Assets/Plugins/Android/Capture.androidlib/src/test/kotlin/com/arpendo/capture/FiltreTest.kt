package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.util.Random
import kotlin.math.abs
import kotlin.math.sqrt

/** Le filtre de Kalman des positions (cadrage §13.2 ; issue #228, décision 1). */
class FiltreTest {

    private val filtre = Filtre()

    @Test
    fun la_premiere_position_sort_telle_quelle() {
        val brute = fabriquee(instantMs = 0)

        assertEquals(brute.valeurs(), filtre.filtrer(brute).valeurs())
    }

    @Test
    fun a_25_km_h_le_retard_reste_sous_15_m() {
        class Cap(val nom: String, val nord: Double, val est: Double)

        listOf(
            Cap("nord", 1.0, 0.0),
            Cap("sud", -1.0, 0.0),
            Cap("est", 0.0, 1.0),
            Cap("ouest", 0.0, -1.0),
            Cap("nord-est", sqrt(0.5), sqrt(0.5)),
        ).forEach { cap ->
            val filtre = Filtre()
            for (seconde in 0..120) {
                val parcouru = VITESSE_DU_PLAFOND_MPS * seconde
                val brute = fabriquee(seconde * 1_000L, parcouru * cap.nord, parcouru * cap.est)
                val retard = distanceM(brute, filtre.filtrer(brute))
                assertTrue("cap ${cap.nom}, à $seconde s : $retard m", retard < 15)
            }
        }
    }

    @Test
    fun le_bruit_d_un_joueur_fixe_est_reduit_d_un_tiers_au_moins() {
        val hasard = Random(228)
        val fixe = fabriquee(instantMs = 0)
        var bruitBrut = 0.0
        var bruitFiltre = 0.0
        for (seconde in 0..600) {
            val brute = fabriquee(seconde * 1_000L, nordM = 10 * hasard.nextGaussian(), estM = 10 * hasard.nextGaussian())
            bruitBrut += carre(distanceM(fixe, brute))
            bruitFiltre += carre(distanceM(fixe, filtre.filtrer(brute)))
        }

        val rapport = sqrt(bruitFiltre / bruitBrut)
        assertTrue("rapport des écarts quadratiques : $rapport", rapport < 2.0 / 3)
    }

    @Test
    fun une_position_precise_pese_plus_qu_une_imprecise() {
        val restes = listOf(3f, 10f, 30f, 100f).map { marge ->
            val filtre = Filtre()
            filtre.filtrer(fabriquee(instantMs = 0))
            val brute = fabriquee(instantMs = 1_000, nordM = 50.0, margeM = marge)
            distanceM(brute, filtre.filtrer(brute))
        }

        assertEquals("plus la marge est grande, plus le filtre reste en arrière", restes.sorted(), restes)
        assertEquals("chaque marge pèse à sa mesure", restes.size, restes.toSet().size)
    }

    @Test
    fun le_filtre_ne_repart_de_la_position_brute_qu_apres_plus_de_30_s_de_trou() {
        filtre.filtrer(fabriquee(instantMs = 0))
        val a30s = fabriquee(instantMs = 30_000, nordM = 100.0)
        assertNotEquals("30 s juste : filtrée", a30s.valeurs(), filtre.filtrer(a30s).valeurs())

        val apres = fabriquee(instantMs = 60_001, nordM = 200.0)
        assertEquals("30 s dépassées : brute", apres.valeurs(), filtre.filtrer(apres).valeurs())
    }

    @Test
    fun apres_un_trou_le_filtre_repart_de_zero() {
        val neuf = Filtre()
        for (seconde in 0L..10) filtre.filtrer(fabriquee(seconde * 1_000, estM = 500.0))

        for (seconde in 41L..50) {
            val brute = fabriquee(seconde * 1_000, nordM = seconde.toDouble())
            assertEquals("à $seconde s", neuf.filtrer(brute).valeurs(), filtre.filtrer(brute).valeurs())
        }
    }

    @Test
    fun une_simulee_sort_telle_quelle_et_ne_change_rien_a_la_suite() {
        val temoin = Filtre()
        // Dès la première, et bien après : une simulée ne crée pas l'état et ne rouvre pas un trou.
        for (seconde in listOf(0L, 1, 2, 3, 40, 41, 80)) {
            val simulee = fabriquee(seconde * 1_000, nordM = 5_000.0, margeM = 1f, simulee = true)
            assertEquals("simulée à $seconde s", simulee.valeurs(), filtre.filtrer(simulee).valeurs())

            val vraie = fabriquee(seconde * 1_000 + 500, nordM = 3.0 * seconde)
            assertEquals("vraie à $seconde s", temoin.filtrer(vraie).valeurs(), filtre.filtrer(vraie).valeurs())
        }
    }

    @Test
    fun la_marge_l_instant_et_la_nature_restent_ceux_d_android() {
        listOf(12.5f, 4f, 60f, 8.25f).forEachIndexed { rang, marge ->
            val filtree = filtre.filtrer(fabriquee(rang * 1_000L, nordM = 7.0 * rang, margeM = marge))

            assertEquals(listOf(marge, rang * 1_000L, false), listOf(filtree.margeM, filtree.instantMs, filtree.simulee))
        }
    }

    @Test
    fun l_antimeridien_se_traverse_sans_detour() {
        for (sens in listOf(1, -1)) {
            val filtre = Filtre()
            for (seconde in 0..20) {
                // Dix mètres environ par seconde, de part et d'autre de 180°.
                val longitude = Math.IEEEremainder(180 + sens * (seconde - 10) * 0.0001, 360.0)
                val brute = Position(0.0, longitude, 10f, seconde * 1_000L, simulee = false)
                val filtree = filtre.filtrer(brute)

                assertTrue("à $seconde s : ${distanceM(brute, filtree)} m", distanceM(brute, filtree) < 20)
                assertTrue("à $seconde s : longitude hors bornes", abs(filtree.longitude) <= 180)
            }
        }
    }

    private fun carre(x: Double) = x * x
}
