package com.arpendo.capture

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent

/**
 * Le réveil que le [Moteur] a prévu ([AppareilAndroid.programmerReveil]), livré à `:capture`. Non exporté,
 * et sans filtre d'intention : seule l'alarme de l'app l'appelle. Sans capture en cours, sans effet.
 *
 * Le système ne garde le téléphone éveillé que le temps d'`onReceive` (javadoc d'`AlarmManager`, sources
 * d'`android-36`) : la [Veille] prend le relais jusqu'à la fin du travail, sur le fil du moteur.
 */
class ReveilRecu : BroadcastReceiver() {

    override fun onReceive(contexte: Context, intent: Intent) {
        val montage = Capture.montage(contexte)
        val attente = goAsync()
        montage.veille.prendre()
        montage.regie.reveiller {
            montage.veille.rendre()
            attente.finish()
        }
    }
}
