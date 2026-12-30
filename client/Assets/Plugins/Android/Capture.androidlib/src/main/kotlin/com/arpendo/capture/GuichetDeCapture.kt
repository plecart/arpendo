package com.arpendo.capture

/**
 * Le guichet de la capture, hors d'Android (issue #228) : une demande de `Pont`, décodée en appel du
 * [Moteur]. **Sur le fil du moteur**, comme lui. Il répond [Nature.FAIT] dès que le moteur a pris la
 * demande : ce qui s'ensuit — une autorisation manquante, une partie déjà finie — revient en événement,
 * par l'[abonnement].
 *
 * @param abonnement l'[Ecouteur] de [moteur].
 * @param leverLAttente fait appeler [Session.reessayer] sur le fil des envois, et rend la main sans
 *   l'attendre : la session peut être bloquée sur le réseau. Le lot que le moteur envoie ensuite passe
 *   derrière lui.
 * @param journal l'écriture d'une ligne de journal, à la règle de [Guichet.traiter] :
 *   `demande_capture → fait`, jamais l'identifiant de la partie.
 */
internal class GuichetDeCapture(
    private val moteur: Moteur,
    private val abonnement: Abonnement,
    private val leverLAttente: () -> Unit,
    private val journal: (String) -> Unit,
) {
    /**
     * Traite [demande].
     *
     * @param demandeur celui qui la fait : [Nature.DEMANDE_ABONNEMENT] l'abonne, puis lui redit l'état du
     *   réseau et la perte à dire.
     * @return [Nature.FAIT], ou [Nature.ECHEC] de code [Guichet.INTERNE] : ne lève pas.
     */
    fun traiter(demande: Courrier, demandeur: Demandeur): Courrier = Guichet.repondreToujours(demande, journal) {
        val valeurs = demande.valeurs
        when (Nature.de(demande.what)) {
            Nature.DEMANDE_CAPTURE -> moteur.demarrer(valeurs[Cle.PARTIE] as String, valeurs[Cle.FIN] as Long)
            Nature.DEMANDE_ARRET -> moteur.arreter()
            Nature.DEMANDE_REESSAI -> {
                leverLAttente()
                moteur.reessayer()
            }
            Nature.DEMANDE_PERTE_DITE -> moteur.accuserPerte()
            Nature.DEMANDE_ABONNEMENT -> {
                abonnement.abonner(demandeur)
                moteur.redire()
            }
            Nature.DEMANDE_PREMIER_PLAN -> moteur.premierPlan(valeurs[Cle.PREMIER_PLAN] as Boolean)
            else -> throw IllegalArgumentException("Aucune demande du moteur ne porte le what ${demande.what}")
        }
        Courrier(Nature.FAIT)
    }

    /** Le processus Unity n'est plus lié : plus d'abonné, et l'app n'est plus au premier plan. */
    fun delier() {
        abonnement.oublier()
        moteur.premierPlan(false)
    }
}
