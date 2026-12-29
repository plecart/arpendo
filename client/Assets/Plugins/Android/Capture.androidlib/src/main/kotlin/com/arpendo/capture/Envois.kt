package com.arpendo.capture

import java.util.concurrent.Executor

/** Ce qui garde le téléphone éveillé, le temps d'un geste ; borné, il se rend seul si on l'oublie. */
internal interface Veille {
    fun prendre()
    fun rendre()
}

/**
 * L'envoi des lots par la [Session], hors d'Android (issue #228) : l'échange bloque [filDesEnvois], jamais
 * celui du moteur, et sa réponse revient sur [filDuMoteur]. Le téléphone reste éveillé de l'un à l'autre.
 *
 * @param session la session du processus, demandée à chaque envoi : sa création peut lever.
 * @param maintenantMs l'horloge monotone, et [heureMs] l'heure murale : elles datent le lot à chaque
 *   tentative ([Lot.corps]).
 * @param journal reçoit la classe d'une exception, jamais son message.
 * @param recevoir reçoit **toujours** la réponse de chaque lot : [Moteur.recevoir].
 */
internal class Envois(
    private val filDesEnvois: Executor,
    private val filDuMoteur: Executor,
    private val session: () -> Session,
    private val maintenantMs: () -> Long,
    private val heureMs: () -> Long,
    private val veille: Veille,
    private val journal: (String) -> Unit,
    private val recevoir: (Lot, ReponseAuthentifiee) -> Unit,
) {
    /** Envoie [lot], et rend la main aussitôt. */
    fun envoyer(lot: Lot) {
        veille.prendre()
        filDesEnvois.execute {
            val reponse = echanger(lot)
            filDuMoteur.execute {
                recevoir(lot, reponse)
                veille.rendre()
            }
        }
    }

    // Une panne du disque ou une configuration refusée vaut un serveur injoignable : le lot se réessaie.
    private fun echanger(lot: Lot): ReponseAuthentifiee = try {
        session().envoyer("POST", "/v1/positions") { lot.corps(maintenantMs(), heureMs()) }
    } catch (e: Exception) {
        journal("lot non envoyé : ${e.javaClass.name}")
        ReponseAuthentifiee.Recue(Echange(Issue.ServeurInjoignable))
    }
}
