package com.arpendo.capture

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.util.Log

/**
 * Le démarrage du téléphone, `BOOT_COMPLETED` (ADR backend-11, « Décision », point 6) : le système
 * lance `:capture`, qui lit son magasin et, s'il porte une session, la rafraîchit une fois, sans
 * Unity. Non exporté : le manifeste du module le déclare, et le système le joint quand même.
 *
 * Sur le fil de la session, [Capture.fil], il demande le jeton d'accès, non forcé, comme le ferait
 * le relais : sans jeton en mémoire au démarrage, la session rafraîchit si elle existe. Une ligne de
 * journal dit l'issue, sans valeur secrète : `démarrage : demande_jeton_acces → jeton`, par exemple.
 * La logique est dans [Session] et [Guichet] ; `goAsync` garde le récepteur vivant jusqu'à la fin.
 */
class DemarrageRecu : BroadcastReceiver() {

    // L'action vérifiée : un intent sans elle n'est pas le démarrage (lint, UnsafeProtectedBroadcastReceiver).
    override fun onReceive(contexte: Context, intent: Intent) {
        if (intent.action != Intent.ACTION_BOOT_COMPLETED) return
        val attente = goAsync()
        val application = contexte.applicationContext
        Capture.fil.execute {
            try {
                val demande = Courrier(Nature.DEMANDE_JETON_ACCES, mapOf(Cle.FORCER to false))
                Guichet.traiter(demande, { Capture.session(application) }) { Log.i(Capture.JOURNAL, "démarrage : $it") }
            } finally {
                attente.finish()
            }
        }
    }
}
