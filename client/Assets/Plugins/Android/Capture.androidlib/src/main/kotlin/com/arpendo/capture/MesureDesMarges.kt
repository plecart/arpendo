package com.arpendo.capture

/**
 * La mesure de la marche (issue #228, décision 14) : les positions reçues par tranche de marge d'erreur,
 * vrais fixes satellites et positions hybrides — Wi-Fi et réseau, sans satellite (cadrage §13.2) — à part.
 * Les compteurs partent de la création et vont au [journal], une ligne par minute au plus, sans
 * coordonnée ni tuile. Pour une build de développement seulement : l'appelant y veille.
 *
 * Pas de verrou : l'appelant sérialise.
 */
internal class MesureDesMarges(private val journal: (String) -> Unit) {

    private val fixes = IntArray(BORNES_M.size + 1)
    private val hybrides = IntArray(BORNES_M.size + 1)
    private var ligneMs: Long? = null

    /**
     * Compte une position.
     *
     * @param satellites le nombre de satellites utilisés par le dernier fix.
     * @param maintenantMs l'instant présent, sur l'horloge monotone.
     */
    fun noter(margeM: Float, satellites: Int, maintenantMs: Long) {
        val tranche = BORNES_M.indexOfFirst { margeM <= it }.takeIf { it >= 0 } ?: BORNES_M.size
        (if (satellites > 0) fixes else hybrides)[tranche]++

        val derniereMs = ligneMs ?: maintenantMs.also { ligneMs = it }
        if (maintenantMs - derniereMs < LIGNE_MS) return
        ligneMs = maintenantMs
        journal("marges : satellites ${decrire(fixes)} · hybrides ${decrire(hybrides)}")
    }

    private fun decrire(comptes: IntArray) =
        comptes.withIndex().joinToString(" ") { (i, n) -> if (i < BORNES_M.size) "≤${BORNES_M[i]}:$n" else ">${BORNES_M.last()}:$n" }

    private companion object {
        /** Les bornes des tranches, comprises, en mètres ; 30 m est le seuil du serveur (#226, décision 4). */
        val BORNES_M = listOf(10, 20, 30, 50, 100)
        const val LIGNE_MS = 60_000L
    }
}
