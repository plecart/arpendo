package com.arpendo.pont

import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.content.ServiceConnection
import android.os.Bundle
import android.os.Handler
import android.os.IBinder
import android.os.Looper
import android.os.Message
import android.os.Messenger
import android.os.RemoteException

/**
 * La liaison d'un [Relais] au service du relais, dans `:capture` (ADR backend-11, « Décision »,
 * points 3 et 6) : le client `Messenger`, seule partie du relais qui touche Android.
 *
 * Elle se lie à sa création, par le nom du service, [SERVICE_CAPTURE], en `BIND_AUTO_CREATE`, depuis
 * le contexte de l'application : la liaison dure autant que le processus Unity. Quand `:capture` meurt,
 * le système appelle `onServiceDisconnected`, garde la liaison, puis rappelle `onServiceConnected` au
 * prochain démarrage du service (javadoc de `ServiceConnection`, sources d'`android-36`) : le relais
 * renvoie alors l'abonnement, l'annonce et les demandes restées sans réponse. Ces rappels du système,
 * et les courriers de `:capture`, arrivent sur le fil principal, où le relais doit être appelé.
 *
 * ponytail: `onBindingDied` n'est pas traité — la javadoc le donne pour une mise à jour de
 * l'application qui héberge le service, ici la même, qu'une mise à jour tue avec lui ; une reliaison
 * le jour où il se voit.
 *
 * @param contexte un contexte de l'application.
 * @param relais le relais, appelé sur le fil principal.
 * @throws IllegalStateException si le service manque à l'application : `Capture.androidlib` n'est pas
 *   dans la build.
 */
internal class LiaisonCapture(contexte: Context, private val relais: Relais) : ServiceConnection {

    // Les réponses et les événements de :capture, sur le fil principal : le Message est lu avant son recyclage.
    private val reponses = Messenger(
        Handler(Looper.getMainLooper()) { message ->
            relais.recevoir(message.arg1, Courrier(message.what, valeurs(message.data)))
            true
        },
    )

    init {
        val service = Intent().setClassName(contexte.packageName, SERVICE_CAPTURE)
        check(contexte.applicationContext.bindService(service, this, Context.BIND_AUTO_CREATE)) { "$SERVICE_CAPTURE introuvable" }
    }

    override fun onServiceConnected(nom: ComponentName, binder: IBinder) {
        val service = Messenger(binder)
        relais.relier { id, courrier -> envoyer(service, id, courrier) }
    }

    override fun onServiceDisconnected(nom: ComponentName) = relais.delier()

    private fun envoyer(service: Messenger, id: Int, courrier: Courrier) {
        val message = Message.obtain(null, courrier.what, id, 0).apply {
            data = bundle(courrier.valeurs)
            replyTo = reponses
        }
        try {
            service.send(message)
        } catch (e: RemoteException) {
            // :capture vient de mourir : la demande reste en attente, et repart à la reconnexion.
        }
    }
}

// Le Bundle de valeurs du relais : chaînes, Long, Double et booléens ; toute autre valeur lève
// IllegalArgumentException. ServiceCapture, dans Capture, dont Pont ne dépend pas, a le même, et la
// même lecture, valeurs().
private fun bundle(valeurs: Map<String, Any>): Bundle = Bundle().apply {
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

// Les valeurs d'un Bundle du relais, une valeur null retirée. BaseBundle.get, déprécié depuis l'API 33
// pour les lectures typées, est la seule lecture qui ne demande pas le type de chaque clé.
@Suppress("DEPRECATION")
private fun valeurs(bundle: Bundle): Map<String, Any> =
    bundle.keySet().mapNotNull { cle -> bundle.get(cle)?.let { cle to it } }.toMap()
