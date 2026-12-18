package com.arpendo.pont

/**
 * Le relais vers `:capture`, hors d'Android (ADR backend-11, « Décision », points 3 et 6) : chaque
 * demande reçoit un identifiant, `Message.arg1`, et attend sa réponse, qui revient avec lui à son
 * rappel, quel que soit l'ordre des réponses. [LiaisonCapture] le lie au service et lui passe les
 * réponses.
 *
 * Une demande attend jusqu'à sa réponse : faite avant la liaison, elle part dès la liaison ; restée
 * sans réponse quand `:capture` meurt, elle repart sous son identifiant à la liaison suivante. Une
 * réponse d'identifiant inconnu, ou déjà servi, est ignorée.
 *
 * ponytail: une demande renvoyée peut avoir été faite par le `:capture` mort avant sa réponse — une
 * connexion refaite présente alors un nonce déjà consommé, que l'api refuse (ADR backend-08, « Décision », point 3, contrôle 7),
 * et l'appelant reprend ; un identifiant de demande gardé par `:capture` le jour où un double se
 * mesure.
 *
 * Pas de verrou : il s'appelle sur un seul fil, le fil principal d'Android.
 */
internal class Relais {

    private class EnAttente(val courrier: Courrier, val rappel: (Courrier) -> Unit)

    private var prochainId = 1

    // Les demandes sans réponse, par identifiant, dans l'ordre où elles ont été faites.
    private val enAttente = LinkedHashMap<Int, EnAttente>()

    // L'envoi vers :capture tant qu'il est lié ; null sinon.
    private var envoyer: ((id: Int, courrier: Courrier) -> Unit)? = null

    /**
     * Fait une demande : elle part tout de suite si le relais est lié, à la liaison sinon.
     *
     * @param courrier la demande.
     * @param rappel appelé une fois, sur sa réponse.
     */
    fun demander(courrier: Courrier, rappel: (Courrier) -> Unit) {
        val id = prochainId++
        enAttente[id] = EnAttente(courrier, rappel)
        envoyer?.invoke(id, courrier)
    }

    /**
     * Lie le relais à `:capture` : chaque demande en attente part aussitôt, dans l'ordre où elle a
     * été faite, sous son identifiant.
     *
     * @param envoyer l'envoi d'une demande et de son identifiant ; il peut échouer sans rien dire, la
     *   demande restant en attente jusqu'à la liaison suivante.
     */
    fun relier(envoyer: (id: Int, courrier: Courrier) -> Unit) {
        this.envoyer = envoyer
        // Sur une copie : un envoi qui répondrait aussitôt retirerait sa demande pendant le parcours.
        enAttente.toMap().forEach { (id, demande) -> envoyer(id, demande.courrier) }
    }

    /** Délie le relais : `:capture` est mort. Les demandes sans réponse attendent la liaison suivante. */
    fun delier() {
        envoyer = null
    }

    /**
     * Passe une réponse à son rappel, et retire sa demande de l'attente.
     *
     * @param id l'identifiant que porte la réponse ; inconnu ou déjà servi, la réponse est ignorée.
     */
    fun recevoir(id: Int, reponse: Courrier) {
        enAttente.remove(id)?.rappel?.invoke(reponse)
    }
}
