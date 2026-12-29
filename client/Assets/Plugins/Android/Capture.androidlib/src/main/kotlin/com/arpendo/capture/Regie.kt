package com.arpendo.capture

import java.util.concurrent.Executor

/**
 * La régie de `:capture`, hors d'Android (issue #228) : le seul [Moteur] du processus et tout ce qui
 * l'appelle, chacun sur son fil. [filSession] et [filDesEnvois] peuvent bloquer sur le réseau ;
 * [filDuMoteur] ne les attend jamais.
 *
 * **Le moteur se construit à son premier usage, et une fois** : h3-java charge alors sa bibliothèque
 * native. Qu'elle manque se dit, au journal par la classe de l'erreur et à Unity par un `echec(interne)` ;
 * la session, elle, continue, et la demande suivante réessaie.
 *
 * Les méthodes s'appellent de tout fil et rendent la main aussitôt.
 *
 * @param session la session du processus, demandée à chaque usage : sa création peut lever.
 * @param magasin celui que tient aussi le moteur, sur le même fil.
 * @param heureMs l'heure murale du téléphone, en millisecondes depuis l'epoch.
 * @param construire construit le moteur, qui parle à l'[Ecouteur] donné.
 */
internal class Regie(
    private val filSession: Executor,
    private val filDuMoteur: Executor,
    private val filDesEnvois: Executor,
    private val session: () -> Session,
    private val magasin: MagasinDePartie,
    private val localisation: () -> Localisation,
    private val heureMs: () -> Long,
    private val journal: (String) -> Unit,
    private val construire: (Ecouteur) -> Moteur,
) {
    private val abonnement = Abonnement()
    private val accueil = Accueil(filSession, { Guichet.traiter(it, session, journal) }, filDuMoteur, ::traiter)

    // Le moteur et son guichet, créés ensemble ; sur le fil du moteur.
    private var moteur: Moteur? = null
    private var guichet: GuichetDeCapture? = null

    /** Une demande d'Unity ([Accueil.recevoir]). */
    fun recevoir(id: Int, demande: Courrier, demandeur: Demandeur) = accueil.recevoir(id, demande, demandeur)

    /** Le processus Unity n'est plus lié ([GuichetDeCapture.delier]). */
    fun delier() = filDuMoteur.execute { guichet?.delier() }

    /** La session a pris fin : la capture s'arrête, et la partie gardée s'efface, moteur construit ou non. */
    fun sessionFinie() = filDuMoteur.execute { oublierLaPartie(RaisonDArret.Session) }

    /** Le service n'a pas pu passer au premier plan : la capture s'arrête, la partie reste gardée. */
    fun serviceRefuse() = filDuMoteur.execute { moteur?.arreter(RaisonDArret.Autorisation) }

    /** Le réveil prévu a sonné ([Moteur.reveiller]) ; [ensuite] est appelé **toujours**, sur le fil du moteur. */
    fun reveiller(ensuite: () -> Unit) = filDuMoteur.execute {
        moteur?.reveiller()
        ensuite()
    }

    /** Le réseau est revenu ([Moteur.reessayer]). */
    fun reseauRevenu() = filDuMoteur.execute {
        moteur?.let {
            leverLAttente()
            it.reessayer()
        }
    }

    /**
     * Reprend la partie gardée, si elle peut repartir ([PartieGardee.peutRepartir]). Déjà en cours, elle
     * continue ; finie, elle s'efface.
     *
     * @param parLeSysteme vrai sans Unity : démarrage du téléphone, mise à jour de l'app, relance du service.
     * @param ensuite appelé **toujours**, sur le fil du moteur : vrai si le moteur a pris la partie.
     */
    fun reprendre(parLeSysteme: Boolean, ensuite: (Boolean) -> Unit = {}) = filSession.execute {
        val sessionPresente = sessionPresente()
        filDuMoteur.execute { ensuite(repartir(sessionPresente, parLeSysteme)) }
    }

    private fun sessionPresente() = try {
        session().presente()
    } catch (e: Exception) {
        journal("reprise : session illisible, ${e.javaClass.name}")
        false
    }

    private fun repartir(sessionPresente: Boolean, parLeSysteme: Boolean): Boolean {
        val partie = magasin.lire() ?: return false
        val localisation = localisation()
        val heureMs = moteur?.heureMs ?: heureMs()
        val repart = partie.peutRepartir(heureMs, sessionPresente, localisation, parLeSysteme)
        journal("reprise : ${if (repart) "oui" else "non"}, session $sessionPresente, localisation $localisation")
        if (partie.finie(heureMs)) oublierLaPartie(RaisonDArret.Fin)
        if (!repart) return false
        val moteur = moteur() ?: return false
        moteur.demarrer(partie.id, partie.finMs)
        return true
    }

    // Arrête la capture et efface la partie gardée, sans construire le moteur pour cela.
    private fun oublierLaPartie(raison: RaisonDArret) {
        val moteur = moteur
        if (moteur == null) magasin.effacer() else moteur.arreter(raison)
    }

    private fun traiter(demande: Courrier, demandeur: Demandeur): Courrier {
        if (moteur() == null) return Guichet.echec(Guichet.INTERNE)
        val reponse = checkNotNull(guichet).traiter(demande, demandeur)
        // « Pendant l'utilisation » seulement, :capture relancé n'a pas pu reprendre : l'app visible le permet.
        if (Nature.de(demande.what) == Nature.DEMANDE_PREMIER_PLAN && demande.valeurs[Cle.PREMIER_PLAN] == true) {
            reprendre(parLeSysteme = false)
        }
        return reponse
    }

    private fun moteur(): Moteur? = moteur ?: try {
        construire(abonnement).also {
            guichet = GuichetDeCapture(it, abonnement, ::leverLAttente, journal)
            moteur = it
        }
    } catch (e: LinkageError) {
        journal("moteur indisponible : ${e.javaClass.name}")
        null
    }

    // Sur le fil des envois : le lot que le moteur envoie ensuite passe derrière.
    private fun leverLAttente() = filDesEnvois.execute {
        try {
            session().reessayer()
        } catch (e: Exception) {
            journal("attente non levée : ${e.javaClass.name}")
        }
    }
}
