package com.arpendo.capture

/**
 * Ce que le [Moteur] dit à Unity, codé en événements du relais vers un seul abonné, le dernier. Sans
 * abonné, tout se jette : [Moteur.redire] redit l'état du réseau et la perte à celui qui s'abonne. Un
 * abonné mort est oublié.
 *
 * Il n'écrit rien au journal : un événement porte une position. Pas de verrou : le fil du moteur seul.
 */
internal class Abonnement : Ecouteur {

    private var abonne: Demandeur? = null

    /** Envoie désormais les événements à [abonne], à la place du précédent. */
    fun abonner(abonne: Demandeur) {
        this.abonne = abonne
    }

    /** Plus d'abonné. */
    fun oublier() {
        abonne = null
    }

    override fun position(releve: Releve) = with(releve.position) {
        dire(
            Nature.POSITION,
            mapOf(
                Cle.INSTANT to instantMs,
                Cle.LATITUDE to latitude,
                Cle.LONGITUDE to longitude,
                Cle.MARGE to margeM.toDouble(),
                // Comme h3-py l'écrit : un index H3 est positif, son bit de poids fort est nul.
                Cle.TUILE to releve.tuile.toString(16),
                Cle.IMMOBILE to releve.immobile,
                Cle.SIMULEE to simulee,
            ),
        )
    }

    override fun lotApplique(lot: Suite.LotApplique) =
        dire(Nature.LOT, mapOf(Cle.INSTANT to lot.dernierInstantMs, Cle.REPONSE to lot.corps.toString()))

    override fun lotAbandonne(lot: Suite.LotAbandonne) = dire(Nature.LOT_ABANDONNE, mapOf(Cle.INSTANT to lot.dernierInstantMs))

    override fun etatReseau(etat: EtatReseau, issue: Issue?) =
        dire(Nature.ETAT_RESEAU, listOfNotNull(Cle.ETAT to etat.name, issue?.let { Cle.ISSUE to it.name }).toMap())

    override fun perte() = dire(Nature.PERTE)

    override fun captureArretee(raison: RaisonDArret) = dire(Nature.CAPTURE_ARRETEE, mapOf(Cle.RAISON to raison.name))

    private fun dire(nature: Nature, valeurs: Map<String, Any> = emptyMap()) {
        if (abonne?.envoyer(SANS_DEMANDE, Courrier(nature, valeurs)) == false) oublier()
    }
}
