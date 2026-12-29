package com.arpendo.capture

import java.util.concurrent.Executor

/**
 * L'autre bout du relais, le processus Unity : la réponse à sa demande part par lui, et les événements
 * de la capture s'il s'abonne.
 */
internal fun interface Demandeur {

    /**
     * Envoie [courrier] sans attendre, ni lever.
     *
     * @param id l'identifiant de la demande à laquelle il répond ; [SANS_DEMANDE] pour un événement.
     * @return faux si le processus Unity est mort.
     */
    fun envoyer(id: Int, courrier: Courrier): Boolean
}

/**
 * L'accueil du relais, hors d'Android : chaque demande passe sur le fil de son guichet, qui y répond.
 * Celles du moteur ([Nature.duMoteur]) n'attendent donc jamais la session, que le réseau bloque. Toute
 * autre demande, d'un `what` inconnu compris, va au guichet de la session.
 *
 * @param filSession le fil de la session, [Capture.fil] dans l'application.
 * @param session répond à une demande de la session : [Guichet.traiter].
 * @param filDuMoteur le seul fil qui appelle le [Moteur].
 * @param capture répond à une demande du moteur : [GuichetDeCapture.traiter].
 */
internal class Accueil(
    private val filSession: Executor,
    private val session: (Courrier) -> Courrier,
    private val filDuMoteur: Executor,
    private val capture: (Courrier, Demandeur) -> Courrier,
) {
    /** Fait traiter [demande], d'identifiant [id], et rend la main aussitôt. */
    fun recevoir(id: Int, demande: Courrier, demandeur: Demandeur) {
        if (Nature.de(demande.what)?.duMoteur == true) {
            filDuMoteur.execute { demandeur.envoyer(id, capture(demande, demandeur)) }
        } else {
            filSession.execute { demandeur.envoyer(id, session(demande)) }
        }
    }
}
