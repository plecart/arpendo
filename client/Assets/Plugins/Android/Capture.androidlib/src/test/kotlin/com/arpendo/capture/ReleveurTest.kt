package com.arpendo.capture

import com.uber.h3core.H3Core
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/** De la position brute au relevé : filtre, tuile et immobilité, en une seule entrée. */
class ReleveurTest {

    private val tuiles = Tuiles(H3Core.newInstance())
    private val releveur = Releveur(tuiles)

    @Test
    fun la_tuile_d_un_releve_est_celle_de_sa_position_filtree() {
        var tuilesQueLaBruteAuraitChangees = 0
        val filtre = Filtre()
        for (seconde in 0..120) {
            val brute = fabriquee(seconde * 1_000L, nordM = VITESSE_DU_PLAFOND_MPS * seconde)
            val releve = relever(brute)

            assertEquals("à $seconde s", filtre.filtrer(brute).valeurs(), releve.position.valeurs())
            assertEquals("à $seconde s", tuileDe(releve.position), releve.tuile)
            if (tuileDe(brute) != releve.tuile) tuilesQueLaBruteAuraitChangees++
        }
        assertTrue("le parcours ne sépare pas la brute de la filtrée", tuilesQueLaBruteAuraitChangees > 0)
    }

    @Test
    fun la_tuile_d_un_releve_est_celle_de_h3_py() {
        for (simulee in listOf(false, true)) {
            val releves = POSITIONS_PUBLIQUES.associate {
                it.nom to Releveur(tuiles).relever(fabriquee(instantMs = 0, simulee = simulee, origine = it))!!.tuile.toString(16)
            }

            assertEquals("simulée : $simulee", tuilesSelonH3Py(), releves)
        }
    }

    @Test
    fun une_position_dont_l_instant_n_est_pas_posterieur_s_ignore() {
        relever(fabriquee(instantMs = 1_000))

        assertNull("la même, répétée", releveur.relever(fabriquee(instantMs = 1_000)))
        assertNull("une plus ancienne", releveur.relever(fabriquee(instantMs = 999)))
        relever(fabriquee(instantMs = 1_001))
    }

    @Test
    fun une_position_inexploitable_s_ignore_et_ne_change_rien_a_la_suite() {
        val temoin = Releveur(tuiles)
        listOf(Float.NaN, 0f, -10f, Float.POSITIVE_INFINITY).forEachIndexed { rang, marge ->
            val instantMs = rang * 1_000L
            // Un instant loin devant : il ne doit pas faire ignorer les suivantes.
            assertNull("marge $marge", releveur.relever(fabriquee(instantMs + 600_000, margeM = marge)))

            val saine = fabriquee(instantMs, nordM = 5.0 * rang)
            assertEquals(temoin.relever(saine)!!.position.valeurs(), relever(saine).position.valeurs())
        }
    }

    @Test
    fun l_immobilite_juge_la_position_filtree() {
        for (seconde in 0..130) relever(fabriquee(seconde * 1_000L, margeM = 20f))

        val saut = fabriquee(instantMs = 131_000, nordM = 40.0, margeM = 20f)
        assertTrue("la brute sort du rayon", distanceM(fabriquee(instantMs = 0), saut) > 25)
        assertTrue("la filtrée y reste", relever(saut).immobile)
    }

    @Test
    fun le_reveil_leve_l_immobilite_sans_toucher_au_filtre() {
        val temoin = Releveur(tuiles)
        for (seconde in 0..120) {
            val brute = fabriquee(seconde * 1_000L)
            temoin.relever(brute)
            assertEquals("à $seconde s", seconde == 120, relever(brute).immobile)
        }

        releveur.reveiller()

        val suivante = fabriquee(instantMs = 121_000, nordM = 20.0)
        val releve = relever(suivante)
        assertEquals(false, releve.immobile)
        assertNotEquals(suivante.valeurs(), releve.position.valeurs())
        assertEquals(temoin.relever(suivante)!!.position.valeurs(), releve.position.valeurs())
    }

    private fun relever(brute: Position): Releve = releveur.relever(brute)!!

    private fun tuileDe(position: Position) = tuiles.indexDe(position.latitude, position.longitude)
}
