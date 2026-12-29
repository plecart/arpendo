package com.arpendo.capture

/** La cadence du GPS adaptatif (cadrage §9.1 ; issue #228, décision 4). */
internal object Cadence {

    /** Au premier plan, une position par seconde. */
    private const val PREMIER_PLAN_MS = 1_000L

    /** En arrière-plan, un point tous les 50 m au plus. */
    private const val PAS_M = 50.0

    /**
     * Les intervalles d'arrière-plan : des paliers, pour ne pas redemander le GPS à chaque position. À
     * 30 s pour tous, un cycliste sauterait des tuiles.
     */
    private val PALIERS_MS = listOf(5_000L, 10_000L, 20_000L, 30_000L)

    /**
     * L'intervalle à demander au GPS, en millisecondes : en arrière-plan, le plus petit palier où
     * [vitesseMps] parcourt [PAS_M], ou le dernier — à l'arrêt, au pas, ou vitesse inconnue (`null`).
     */
    fun intervalleMs(premierPlan: Boolean, vitesseMps: Double?): Long = when {
        premierPlan -> PREMIER_PLAN_MS
        vitesseMps == null -> PALIERS_MS.last()
        else -> PALIERS_MS.firstOrNull { vitesseMps * it / 1_000 >= PAS_M } ?: PALIERS_MS.last()
    }
}

/** La vitesse du déplacement net de [depart] à [arrivee], son instant postérieur, en mètres par seconde. */
internal fun vitesseMps(depart: Position, arrivee: Position): Double =
    distanceM(depart, arrivee) / ((arrivee.instantMs - depart.instantMs) / 1_000.0)
