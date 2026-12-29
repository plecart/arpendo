package com.arpendo.capture

/**
 * L'immobilité du joueur (cadrage §9.1 ; issue #228, décision 5) : [DELAI_MS] sans s'éloigner d'une
 * ancre, la position où il s'est arrêté.
 *
 * Pas de verrou : l'appelant sérialise.
 */
internal class Immobilite {

    private var ancre: Position? = null

    /**
     * Le joueur est-il immobile à [position], la filtrée ? La première position ne l'est jamais. Au-delà
     * de [RAYON_M] il a bougé, et l'ancre le suit — sauf dans la marge d'erreur de [position] : un écart
     * plus petit qu'elle ne prouve pas un déplacement.
     */
    fun juger(position: Position): Boolean {
        val depart = ancre
        if (depart == null || distanceM(depart, position) > maxOf(RAYON_M, position.margeM)) {
            ancre = position
            return false
        }
        return position.instantMs - depart.instantMs >= DELAI_MS
    }

    /** Le capteur de mouvement a parlé : tout repart de la prochaine position. */
    fun reveiller() {
        ancre = null
    }

    private companion object {
        /** Le rayon d'où sortir pour avoir bougé (issue #228, décision 5). */
        const val RAYON_M = 25f

        /** Le temps passé dans le rayon avant l'immobilité (issue #228, décision 5). */
        const val DELAI_MS = 120_000L
    }
}
