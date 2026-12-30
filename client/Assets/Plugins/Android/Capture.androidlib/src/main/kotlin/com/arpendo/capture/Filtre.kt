package com.arpendo.capture

import kotlin.math.pow

/**
 * Le filtre de Kalman des positions, contre la dérive du GPS en ville (cadrage §13.2 ; issue #228,
 * décision 1) : une marche aléatoire, dont la variance, commune à la latitude et à la longitude, se
 * pondère par la marge d'erreur de chaque position.
 *
 * Les positions vraies lui arrivent [Position.exploitable] et dans l'ordre de leurs instants :
 * [Releveur] écarte les autres. Pas de verrou : l'appelant sérialise.
 */
internal class Filtre {

    private var estimee: Position? = null
    private var varianceM2 = 0.0

    /**
     * La position lissée ; sa marge, son instant et sa nature restent ceux de [position]. La première, et
     * celle qui suit un trou de plus de [TROU_MAX_MS], sortent telles quelles et font repartir le filtre.
     * Une simulée sort telle quelle, sans rien changer à la suite.
     */
    fun filtrer(position: Position): Position {
        if (position.simulee) return position

        val precedente = estimee?.takeIf { position.instantMs - it.instantMs <= TROU_MAX_MS }
        val varianceMesureeM2 = position.margeM.toDouble().pow(2)
        val sortie = if (precedente == null) {
            varianceM2 = varianceMesureeM2
            position
        } else {
            val ecouleS = (position.instantMs - precedente.instantMs) / 1_000.0
            val variancePrediteM2 = varianceM2 + DERIVE_MPS.pow(2) * ecouleS
            val gain = variancePrediteM2 / (variancePrediteM2 + varianceMesureeM2)
            varianceM2 = (1 - gain) * variancePrediteM2
            rapprocher(precedente, position, gain)
        }
        estimee = sortie
        return sortie
    }

    /** [position], ses coordonnées prises à la fraction [gain] du chemin depuis [precedente]. */
    private fun rapprocher(precedente: Position, position: Position, gain: Double) = Position(
        latitude = precedente.latitude + gain * (position.latitude - precedente.latitude),
        longitude = longitudeNormale(
            precedente.longitude + gain * longitudeNormale(position.longitude - precedente.longitude),
        ),
        margeM = position.margeM,
        instantMs = position.instantMs,
        simulee = position.simulee,
    )

    /** Une longitude, ou un écart de longitudes, ramené entre −180° et 180° : l'antiméridien se traverse. */
    private fun longitudeNormale(degres: Double) = Math.IEEEremainder(degres, 360.0)

    private companion object {
        /**
         * Ce que le joueur a pu bouger en une seconde, en écart type. À 25 km/h, une position par seconde
         * et 10 m de marge, le retard se stabilise vers 11 m, sous les 15 m de l'issue #228 ; plus bas, le
         * filtre lisse davantage et traîne davantage.
         */
        const val DERIVE_MPS = 5.0

        /** Le trou au-delà duquel la dernière estimation ne dit plus rien (issue #228, décision 1). */
        const val TROU_MAX_MS = 30_000L
    }
}
