package com.arpendo.capture

/** Ce que [VieDuService] demande à Android, sur l'instance de [ServiceCapture]. */
internal interface ServiceDuSysteme {

    /**
     * Demande le service, `startForegroundService` : le système répondra par [VieDuService.demarre].
     *
     * @throws RuntimeException `SecurityException` ou `IllegalStateException` si le système refuse.
     */
    fun demander()

    /**
     * Passe le service démarré au premier plan, sa notification portant [texte].
     *
     * @throws RuntimeException comme [demander].
     */
    fun passerAuPremierPlan(texte: String)

    /** Affiche [texte] dans la notification du service au premier plan ; balayée, elle revient. */
    fun afficher(texte: String)

    /** Retire la notification et arrête le service démarré. Une liaison le garde vivant. */
    fun arreter()
}

/**
 * La vie du service de premier plan, hors d'Android (issue #228) : démarré au premier texte de la
 * notification, arrêté avec la capture, repris quand le système le relance (`START_STICKY`).
 *
 * **Un service demandé passe au premier plan avant de s'arrêter** : Android tue sinon le processus
 * (javadoc de `Context.startForegroundService`, sources d'`android-36`). Il y manque sur un refus, ou
 * relancé sans rien à reprendre, ou si la reprise attend trop longtemps la session : le système peut alors
 * tuer `:capture`, où aucune capture n'est en cours.
 *
 * **Un refus se rattrape** : sans autorisation de localisation, le service ne se demande même pas ; et
 * Android peut refuser le démarrage depuis l'arrière-plan (`ForegroundServiceStartNotAllowedException`,
 * une `IllegalStateException`) ou le type `location` (`SecurityException`). [refuser] le dit, une ligne de
 * journal porte la classe de l'exception, et la partie reste gardée.
 *
 * Pas de verrou : le fil principal seul.
 *
 * @param refuser arrête la capture : [Moteur.arreter], pour [RaisonDArret.Autorisation].
 * @param reprendre tente de reprendre la partie gardée, et appelle [sansReprise] s'il n'y a rien à reprendre.
 */
internal class VieDuService(
    private val systeme: ServiceDuSysteme,
    private val localisation: () -> Localisation,
    private val refuser: () -> Unit,
    private val reprendre: () -> Unit,
    private val journal: (String) -> Unit,
) {
    private enum class Etat { Arrete, Demande, Demarre, AuPremierPlan }

    private var etat = Etat.Arrete

    // Une capture est en cours, et le dernier texte de sa notification.
    private var voulu = false
    private var texte = ""

    /** Une capture est en cours, et sa notification porte [texte]. */
    fun afficher(texte: String) {
        voulu = true
        this.texte = texte
        when (etat) {
            Etat.Arrete -> siPermis(Etat.Demande) { systeme.demander() }
            Etat.Demande -> Unit
            Etat.Demarre -> passerAuPremierPlan()
            Etat.AuPremierPlan -> systeme.afficher(texte)
        }
    }

    /**
     * Le service a démarré, `onStartCommand`. Sans demande de ce processus, le système le relance après
     * avoir tué le précédent, sans intention ou avec celle qu'il n'avait pas encore livrée (`START_STICKY`,
     * sources d'`android-36`) : il passera au premier plan avec le texte de la capture reprise.
     */
    fun demarre() {
        val demande = etat == Etat.Demande
        etat = Etat.Demarre
        when {
            voulu -> passerAuPremierPlan()
            demande -> {
                passerAuPremierPlan()
                arreter()
            }
            else -> reprendre()
        }
    }

    /** Il n'y avait rien à reprendre : le service relancé s'arrête, sauf si une capture a démarré depuis. */
    fun sansReprise() {
        if (!voulu) arreter()
    }

    /** La capture est arrêtée. Un service seulement demandé s'arrêtera à son démarrage. */
    fun arreter() {
        voulu = false
        if (etat == Etat.Arrete || etat == Etat.Demande) return
        etat = Etat.Arrete
        systeme.arreter()
    }

    /** L'instance du service est détruite : le texte suivant en redemandera une. */
    fun detruit() {
        if (etat != Etat.Demande) etat = Etat.Arrete
    }

    private fun passerAuPremierPlan() = siPermis(Etat.AuPremierPlan) { systeme.passerAuPremierPlan(texte) }

    private fun siPermis(suivant: Etat, geste: () -> Unit) {
        if (localisation() == Localisation.Refusee) return direLeRefus("localisation non autorisée")
        try {
            geste()
            etat = suivant
        } catch (e: SecurityException) {
            direLeRefus(e.javaClass.name)
        } catch (e: IllegalStateException) {
            direLeRefus(e.javaClass.name)
        }
    }

    private fun direLeRefus(motif: String) {
        journal("service refusé : $motif")
        refuser()
    }
}
