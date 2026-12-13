package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test

/**
 * Les tuiles sur l'appareil, par le chemin de production : h3-java chargé par
 * [Tuiles.surAndroid], depuis la bibliothèque que l'extraction a posée dans les jniLibs : en
 * arm64-v8a seulement.
 */
class TuilesAppareilTest {

    @Test
    fun chaque_position_publique_tombe_sur_la_tuile_de_h3_py() {
        assertEquals(tuilesSelonH3Py(), tuilesSelon(Tuiles.surAndroid()))
    }
}
