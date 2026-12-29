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
import android.util.Log

/**
 * Le service du relais (ADR backend-11, « Décision », point 3) : `Pont`, dans le processus Unity, s'y
 * lie par son nom, que `contrats/pont.json` épingle (groupe `service`), et lui parle par `Messenger`.
 * Il tourne dans `:capture`, non exporté : le manifeste du module le déclare.
 *
 * Le protocole :
 * - `Message.what` porte la [Nature] de la demande ou de la réponse ;
 * - `Message.arg1`, l'identifiant de la demande, renvoyé tel quel dans sa réponse ;
 * - son `Bundle`, les valeurs, aux clés de [Cle] ;
 * - la réponse part par `Message.replyTo`.
 *
 * Le `Handler` du `Messenger` tourne sur le fil principal et confie chaque demande au fil de la
 * session, [Capture.fil] : le [Guichet] la traite et en écrit la ligne de journal, sans valeur
 * secrète. Toute demande reçoit une réponse, `echec(interne)` au pire.
 */
class ServiceCapture : Service() {

    private val messager = Messenger(Handler(Looper.getMainLooper(), ::recevoir))

    override fun onBind(intent: Intent): IBinder = messager.binder

    // Le Message est recyclé au retour du Handler : ce que la réponse demande en est copié d'abord.
    private fun recevoir(message: Message): Boolean {
        val demande = Courrier(message.what, valeurs(message.data))
        val id = message.arg1
        val demandeur = message.replyTo
        val application = applicationContext
        Capture.fil.execute {
            val reponse = Guichet.traiter(demande, { Capture.session(application) }) { Log.i(Capture.JOURNAL, it) }
            try {
                demandeur?.send(message(reponse, id))
            } catch (e: RemoteException) {
                // Le processus Unity est mort : la réponse n'a plus personne à qui aller.
            }
        }
        return true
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
