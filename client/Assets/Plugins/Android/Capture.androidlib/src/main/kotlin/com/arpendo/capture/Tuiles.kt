package com.arpendo.capture

import com.uber.h3core.H3Core

/**
 * Les tuiles du jeu : les hexagones H3 de résolution [RESOLUTION] (cadrage §4.1), calculés par
 * h3-java.
 *
 * @param h3 h3-java, sa bibliothèque native chargée : [surAndroid] dans l'application ;
 *   `H3Core.newInstance()` sur la JVM de test, qui la charge depuis le jar.
 */
class Tuiles(private val h3: H3Core) {

    /** L'index H3 de la tuile qui contient la position, donnée en degrés WGS84. */
    fun indexDe(latitude: Double, longitude: Double): Long = h3.latLngToCell(latitude, longitude, RESOLUTION)

    companion object {
        /** La résolution H3 des tuiles : environ 130 m de large (cadrage §4.1). */
        const val RESOLUTION = 10

        /**
         * Les tuiles dans l'application : h3-java charge sa bibliothèque par
         * `System.loadLibrary("h3-java")`, dans les jniLibs arm64-v8a où le `build.gradle` du module
         * l'a extraite de son jar. `H3Core.newInstance()` échoue sur le téléphone : il la cherche
         * dans le jar, dont l'empaquetage d'Android écarte les `.so` (essai 3).
         *
         * @throws UnsatisfiedLinkError la bibliothèque manque à l'APK, ou l'appareil n'est pas en
         *   arm64-v8a.
         */
        fun surAndroid(): Tuiles = Tuiles(H3Core.newSystemInstance())
    }
}
