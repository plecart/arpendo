package com.arpendo.capture

import android.app.Service
import android.content.Intent
import android.os.Bundle
import android.os.Handler
import android.os.IBinder
import android.os.Looper
import android.os.Message
import android.os.Messenger
import android.os.RemoteException

/**
 * Le service de `:capture` (ADR backend-11, « Décision », points 3 et 6), non exporté : le manifeste du
 * module le déclare. Il a deux rôles.
 *
 * **Le relais**, tant qu'il est lié : `Pont`, dans le processus Unity, s'y lie par son nom, que
 * `contrats/pont.json` épingle (groupe `service`), et lui parle par `Messenger`. Le protocole :
 * - `Message.what` porte la [Nature] de la demande, de la réponse ou de l'événement ;
 * - `Message.arg1`, l'identifiant de la demande, renvoyé tel quel dans sa réponse ; [SANS_DEMANDE] pour
 *   un événement ;
 * - son `Bundle`, les valeurs, aux clés de [Cle] ;
 * - la réponse et les événements partent par `Message.replyTo`.
 *
 * Le `Handler` du `Messenger` tourne sur le fil principal et confie chaque demande à la [Regie], qui en
 * écrit la ligne de journal, sans valeur secrète. Toute demande reçoit une réponse, `echec(interne)` au
 * pire.
 *
 * **Le service de premier plan** de type `location`, tant qu'une capture est en cours (cadrage §9.1) : il
 * survit à l'app balayée, et le système le relance s'il le tue (`START_STICKY`). [VieDuService] décide ;
 * ce service lui passe la main.
 */
class ServiceCapture : Service() {

    private val montage by lazy { Capture.montage(applicationContext) }
    private val messager = Messenger(Handler(Looper.getMainLooper(), ::recevoir))

    override fun onBind(intent: Intent): IBinder = messager.binder

    // Vrai, pour être prévenu de chaque fin de liaison et pas de la première seule : le service au premier
    // plan y survit, et l'app rouverte puis refermée doit encore quitter le premier plan du moteur.
    override fun onUnbind(intent: Intent): Boolean {
        montage.regie.delier()
        return true
    }

    // Sans intention, le système relance un service qu'il a tué.
    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        montage.service.service = this
        montage.vie.demarre(relance = intent == null)
        return START_STICKY
    }

    override fun onDestroy() {
        montage.service.service = null
        montage.vie.detruit()
    }

    // Le Message est recyclé au retour du Handler : ce que la réponse demande en est copié d'abord.
    private fun recevoir(message: Message): Boolean {
        val reponses: Messenger? = message.replyTo
        montage.regie.recevoir(message.arg1, Courrier(message.what, valeurs(message.data))) { id, courrier -> reponses.envoyer(id, courrier) }
        return true
    }
}

// Faux sans destinataire, ou si le processus Unity est mort.
private fun Messenger?.envoyer(id: Int, courrier: Courrier): Boolean {
    if (this == null) return false
    return try {
        send(message(courrier, id))
        true
    } catch (e: RemoteException) {
        false
    }
}

/**
 * Le `Message` d'un courrier du relais.
 *
 * @param id l'identifiant de la demande, ou [SANS_DEMANDE], en `arg1`.
 * @throws IllegalArgumentException si une valeur n'est ni une chaîne, ni un `Long`, ni un `Double`,
 *   ni un booléen.
 */
internal fun message(courrier: Courrier, id: Int): Message = Message.obtain(null, courrier.what, id, 0).apply { data = bundle(courrier.valeurs) }

/**
 * Le `Bundle` de valeurs du relais. `Pont`, qui ne dépend pas de ce module, a le même, et la même
 * lecture, [valeurs] (`LiaisonCapture`).
 *
 * @throws IllegalArgumentException si une valeur n'est ni une chaîne, ni un `Long`, ni un `Double`,
 *   ni un booléen.
 */
internal fun bundle(valeurs: Map<String, Any>): Bundle = Bundle().apply {
    valeurs.forEach { (cle, valeur) ->
        when (valeur) {
            is String -> putString(cle, valeur)
            is Long -> putLong(cle, valeur)
            is Double -> putDouble(cle, valeur)
            is Boolean -> putBoolean(cle, valeur)
            else -> throw IllegalArgumentException("$cle : ni chaîne, ni Long, ni Double, ni booléen (${valeur.javaClass.name})")
        }
    }
}

/**
 * Les valeurs d'un `Bundle` du relais, une valeur `null` retirée. `BaseBundle.get`, déprécié depuis
 * l'API 33 pour les lectures typées, est la seule lecture qui ne demande pas le type de chaque clé.
 */
@Suppress("DEPRECATION")
internal fun valeurs(bundle: Bundle): Map<String, Any> =
    bundle.keySet().mapNotNull { cle -> bundle.get(cle)?.let { cle to it } }.toMap()
