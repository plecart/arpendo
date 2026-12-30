package com.arpendo.capture

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.os.Build

/**
 * La notification permanente de la capture (UX §10.1) : le canal `capture`, « Capture en cours », sans
 * son ni vibration ; le titre « Arpendo », le texte du moteur ([texteDeCapture]) et un tap qui ramène
 * l'app. Android la cache par défaut sur l'écran verrouillé, comme toute notification silencieuse ; un
 * joueur qui l'y affiche la lit en entier : elle ne porte aucune position.
 */
internal class AfficheDeCapture(private val contexte: Context) {

    private val notifications = contexte.getSystemService(NotificationManager::class.java)

    init {
        // Un canal déjà créé garde les réglages du joueur (javadoc de createNotificationChannel).
        notifications.createNotificationChannel(NotificationChannel(CANAL, "Capture en cours", NotificationManager.IMPORTANCE_LOW))
    }

    /** La notification qui porte [texte]. */
    fun notification(texte: String): Notification = Notification.Builder(contexte, CANAL)
        .setSmallIcon(R.drawable.ic_capture)
        .setContentTitle("Arpendo")
        .setContentText(texte)
        .setContentIntent(ouvrirLApp())
        .setOngoing(true)
        .setShowWhen(false)
        .setOnlyAlertOnce(true)
        .setVisibility(Notification.VISIBILITY_PUBLIC)
        .apply {
            // Sans quoi le système peut différer l'affichage (javadoc de la méthode).
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) setForegroundServiceBehavior(Notification.FOREGROUND_SERVICE_IMMEDIATE)
        }
        .build()

    /** Affiche [texte], à la place du précédent ; balayée, la notification revient. */
    fun afficher(texte: String) = notifications.notify(ID, notification(texte))

    // L'intention du lanceur : elle ramène la tâche de l'app telle qu'elle est, sans recréer sa pile (javadoc
    // d'Intent.FLAG_ACTIVITY_NEW_TASK, qu'elle porte).
    private fun ouvrirLApp(): PendingIntent? = contexte.packageManager.getLaunchIntentForPackage(contexte.packageName)?.let {
        PendingIntent.getActivity(contexte, 0, it, PendingIntent.FLAG_IMMUTABLE)
    }

    companion object {
        const val CANAL = "capture"

        /** L'identifiant de la notification, la seule de l'app. */
        const val ID = 1
    }
}
