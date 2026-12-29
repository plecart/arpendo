package com.arpendo.capture

/**
 * Le GPS adaptatif (cadrage §9.1 ; issue #228, décisions 4 et 5) : la [Cadence] tant que le joueur
 * bouge, l'arrêt quand il est immobile en arrière-plan. Il naît éveillé.
 *
 * **En arrière-plan, il s'endort** quand le joueur est immobile, ou sans position depuis [SILENCE_MS] :
 * sous un toit, le GPS chercherait en vain. Le GPS s'arrête alors et le capteur de mouvement le
 * réveillera ; sans capteur, il garde une position toutes les [VEILLE_SANS_CAPTEUR_MS]. Un relevé hors
 * du rayon d'immobilité et le premier plan le réveillent aussi.
 *
 * Pas de verrou : l'appelant sérialise.
 *
 * @param premierPlan l'app est-elle au premier plan ?
 */
internal class PiloteGps(private val appareil: Appareil, private var premierPlan: Boolean) {

    /** Le GPS est-il en veille ? À jour du dernier [regler]. */
    var dort = false
        private set

    /** L'instant à partir duquel [regler] l'endort faute de position ; `null` au premier plan ou déjà endormi. */
    val silenceMs: Long? get() = if (premierPlan || dort) null else actifMs + SILENCE_MS

    // Le dernier signe d'activité : une position, un mouvement ou un changement de plan.
    private var actifMs = appareil.maintenantMs
    private var immobile = false
    private var derniere: Position? = null
    private var vitesseMps: Double? = null

    // L'intervalle demandé au GPS ; null quand il est arrêté.
    private var intervalleMs: Long? = null

    /** Un relevé est arrivé. */
    fun noter(releve: Releve) {
        actifMs = appareil.maintenantMs
        immobile = releve.immobile
        vitesseMps = derniere?.let { vitesseMps(it, releve.position) }
        derniere = releve.position
    }

    /** Le capteur de mouvement a parlé. */
    fun bouger() {
        actifMs = appareil.maintenantMs
        immobile = false
    }

    /** L'app passe au premier plan ou à l'arrière-plan. */
    fun changerDePlan(premierPlan: Boolean) {
        this.premierPlan = premierPlan
        actifMs = appareil.maintenantMs
    }

    /** Accorde le GPS et le capteur à la situation, sans rien redemander qui ne change. */
    fun regler() {
        val dormait = dort
        dort = !premierPlan && (immobile || appareil.maintenantMs - actifMs >= SILENCE_MS)
        val voulu = when {
            !dort -> Cadence.intervalleMs(premierPlan, vitesseMps)
            dormait -> intervalleMs
            appareil.armerMouvement() -> null
            else -> VEILLE_SANS_CAPTEUR_MS
        }
        if (voulu != intervalleMs) appareil.reglerGps(voulu)
        intervalleMs = voulu
    }

    private companion object {
        /** Sans position depuis ce temps, le GPS s'arrête : le délai de l'immobilité. */
        const val SILENCE_MS = 120_000L

        /** Sans capteur de mouvement, une position toutes les 2 min (issue #228, décision 5). */
        const val VEILLE_SANS_CAPTEUR_MS = 120_000L
    }
}
