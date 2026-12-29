package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Test

/** Une position, son relevé, et la distance entre deux positions. */
class PositionTest {

    /**
     * Les distances de `h3.great_circle_distance` (h3-py 4.5.1, unité `m`), relevées le 29 décembre
     * 2026 : un calcul étranger au nôtre.
     */
    @Test
    fun la_distance_est_celle_de_h3_py() {
        class Cas(val nom: String, val a: Pair<Double, Double>, val b: Pair<Double, Double>, val metres: Double)

        val republique = 48.86745 to 2.3635
        listOf(
            Cas("sur place", republique, republique, 0.0),
            Cas("un millième de degré au nord", republique, 48.86845 to 2.3635, 111.195),
            Cas("un millième de degré à l'est", republique, 48.86745 to 2.3645, 73.144),
            Cas("la tour Eiffel", republique, 48.85826 to 2.2945, 5_149.836),
            Cas("de part et d'autre de l'antiméridien", 0.0 to 179.999, 0.0 to -179.999, 222.390),
            Cas("de Sydney à Marseille", -33.85678 to 151.2153, 43.2951 to 5.374, 16_891_414.378),
        ).forEach { cas ->
            val a = a(cas.a)
            val b = a(cas.b)
            assertEquals(cas.nom, cas.metres, distanceM(a, b), TOLERANCE_M)
            assertEquals("${cas.nom}, au retour", cas.metres, distanceM(b, a), TOLERANCE_M)
        }
    }

    @Test
    fun une_position_que_le_serveur_refuserait_n_est_pas_exploitable() {
        class Cas(
            val nom: String,
            val exploitable: Boolean,
            val latitude: Double = 0.0,
            val longitude: Double = 0.0,
            val margeM: Float = 10f,
        )

        listOf(
            Cas("ordinaire", true),
            Cas("marge minuscule", true, margeM = Float.MIN_VALUE),
            Cas("marge nulle", false, margeM = 0f),
            Cas("marge négative", false, margeM = -10f),
            Cas("marge NaN", false, margeM = Float.NaN),
            Cas("marge infinie", false, margeM = Float.POSITIVE_INFINITY),
            Cas("pôle Nord", true, latitude = 90.0),
            Cas("pôle Sud", true, latitude = -90.0),
            Cas("latitude trop grande", false, latitude = 90.1),
            Cas("latitude trop petite", false, latitude = -90.1),
            Cas("latitude NaN", false, latitude = Double.NaN),
            Cas("antiméridien à l'est", true, longitude = 180.0),
            Cas("antiméridien à l'ouest", true, longitude = -180.0),
            Cas("longitude trop grande", false, longitude = 180.1),
            Cas("longitude trop petite", false, longitude = -180.1),
            Cas("longitude NaN", false, longitude = Double.NaN),
        ).forEach { cas ->
            val position = Position(cas.latitude, cas.longitude, cas.margeM, instantMs = 0, simulee = false)
            assertEquals(cas.nom, cas.exploitable, position.exploitable)
        }
    }

    @Test
    fun le_texte_d_une_position_et_d_un_releve_ne_porte_ni_coordonnee_ni_tuile() {
        val position = Position(48.86745, 2.3635, 10f, instantMs = 0, simulee = false)
        val tuile = 0x8a1fb4662b17fffL
        val textes = listOf(position.toString(), Releve(position, tuile, immobile = false).toString())

        for (texte in textes) {
            for (secret in listOf("48.86745", "2.3635", tuile.toString(), tuile.toString(16))) {
                assertFalse(texte, texte.contains(secret))
            }
        }
    }

    private fun a(degres: Pair<Double, Double>) =
        Position(degres.first, degres.second, margeM = 10f, instantMs = 0, simulee = false)

    private companion object {
        /** Les distances attendues sont écrites au millimètre. */
        const val TOLERANCE_M = 0.001
    }
}
