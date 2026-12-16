package com.arpendo.capture

/**
 * L'espacement des reprises après un échec réseau ou un 5xx (story 73 ; ADR backend-11,
 * « Décision », point 4) : 1 s, doublé à chaque échec, plafonné à 30 s, sans aléa.
 *
 * Pas de verrou : l'appelant sérialise ses tentatives.
 */
class Espacement {

    private var prochain = PREMIER_MS

    /**
     * Le délai avant la prochaine tentative, en millisecondes : 1 000, 2 000, 4 000, 8 000,
     * 16 000, puis 30 000 à chaque appel suivant. Chaque appel compte un échec.
     */
    fun suivant(): Long {
        val delai = prochain
        prochain = minOf(prochain * 2, PLAFOND_MS)
        return delai
    }

    /** Remet l'espacement à son premier délai, 1 s : à appeler au premier succès. */
    fun reinitialiser() {
        prochain = PREMIER_MS
    }

    private companion object {
        const val PREMIER_MS = 1_000L
        const val PLAFOND_MS = 30_000L
    }
}
