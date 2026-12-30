package com.arpendo.pont

/**
 * La capture vue de la façade, hors d'Android (issue #228) : ses demandes à `:capture`, dont chacune
 * prévient son [Rappel] une fois, ses événements et le premier plan. [Pont] ne fait que l'appeler sur le
 * fil principal.
 *
 * `:capture` tué puis relancé, le [Relais] ne redemande pas une capture déjà acceptée : `:capture` la
 * reprend par la partie qu'il garde, et le C# la redemande à chaque retour au premier plan.
 *
 * @param relais le relais vers `:capture`.
 * @param journal reçoit une ligne, sans aucune valeur, quand un événement illisible est ignoré.
 */
internal class DemarchesDeCapture(private val relais: Relais, private val journal: (String) -> Unit) {

    /** Abonne [rappel] aux événements, à la place du précédent. */
    fun abonner(rappel: RappelDeCapture) = relais.abonner { rappel.recevoir(it, journal) }

    /**
     * Dit à `:capture`, maintenant et à chaque liaison, si l'app est au premier plan. Au retour, l'abonnement
     * se redit d'abord : en arrière-plan, Android peut geler ce processus, et `:capture`, dont un envoi
     * échoue, le croit mort et l'oublie (supposé, à mesurer au téléphone).
     */
    fun premierPlan(oui: Boolean) {
        if (oui) relais.reabonner()
        relais.annoncer(Courrier(Nature.DEMANDE_PREMIER_PLAN, mapOf(Cle.PREMIER_PLAN to oui)))
    }

    /** Démarre la capture de [partie], ou la confirme. */
    fun demarrer(partie: String, finMs: Long, rappel: Rappel) =
        demander(Courrier(Nature.DEMANDE_CAPTURE, mapOf(Cle.PARTIE to partie, Cle.FIN to finMs)), rappel)

    /** Arrête la capture. */
    fun arreter(rappel: Rappel) = demander(Courrier(Nature.DEMANDE_ARRET), rappel)

    /** Réessaie l'envoi aussitôt. */
    fun reessayer(rappel: Rappel) = demander(Courrier(Nature.DEMANDE_REESSAI), rappel)

    /** Le joueur sait que des positions ont été perdues. */
    fun accuserPerte(rappel: Rappel) = demander(Courrier(Nature.DEMANDE_PERTE_DITE), rappel)

    private fun demander(courrier: Courrier, rappel: Rappel) = relais.demander(courrier) { rappel.recevoir(it) }
}
