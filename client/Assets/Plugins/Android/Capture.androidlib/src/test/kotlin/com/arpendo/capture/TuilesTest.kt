package com.arpendo.capture

import com.uber.h3core.H3Core
import org.junit.Assert.assertEquals
import org.junit.Test

/**
 * Les tuiles sur la JVM de test, où h3-java charge sa bibliothèque native depuis son jar
 * (`H3Core.newInstance()`). Le chargement d'Android, [Tuiles.surAndroid], est éprouvé par le test
 * instrumenté.
 */
class TuilesTest {

    @Test
    fun chaque_position_publique_tombe_sur_la_tuile_de_h3_py() {
        assertEquals(tuilesSelonH3Py(), tuilesSelon(Tuiles(H3Core.newInstance())))
    }
}
