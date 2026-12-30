package com.arpendo.capture

/**
 * De la position brute d'Android au [Releve] : filtre, puis tuile et immobilité de la position
 * **filtrée**. La seule entrée de cette chaîne : la position envoyée, sa tuile et celle que reçoit
 * Unity sont ainsi la même (issue #228, décision 1). Une simulée la suit comme une autre : seul le
 * filtre la laisse passer telle quelle.
 *
 * Pas de verrou : l'appelant sérialise.
 */
internal class Releveur(private val tuiles: Tuiles) {

    private val filtre = Filtre()
    private val immobilite = Immobilite()
    private var dernierInstantMs = Long.MIN_VALUE

    /**
     * Le relevé de [brute], ou `null` si elle s'ignore, sans effet sur la suite : inexploitable
     * ([Position.exploitable]), ou d'un instant qui n'est pas postérieur à celui de la précédente — la
     * dernière position, répétée.
     */
    fun relever(brute: Position): Releve? {
        if (!brute.exploitable || brute.instantMs <= dernierInstantMs) return null
        dernierInstantMs = brute.instantMs

        val filtree = filtre.filtrer(brute)
        return Releve(filtree, tuiles.indexDe(filtree.latitude, filtree.longitude), immobilite.juger(filtree))
    }

    /** Le capteur de mouvement a parlé : le joueur n'est plus immobile. */
    fun reveiller() = immobilite.reveiller()
}
