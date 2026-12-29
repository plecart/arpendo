package com.arpendo.capture

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.util.Log

/**
 * Les deux signaux où le système lance `:capture` sans Unity (ADR backend-11, « Décision », point 6 ;
 * issue #228, décision 2) : le démarrage du téléphone, `BOOT_COMPLETED`, et la mise à jour de l'app,
 * `MY_PACKAGE_REPLACED`, qui tue le service. Android permet alors de démarrer un service de premier plan
 * depuis l'arrière-plan. Non exporté : le manifeste du module le déclare, et le système le joint quand
 * même.
 *
 * L'un et l'autre reprennent la partie gardée, si elle peut repartir ([Regie.reprendre]). Le démarrage du
 * téléphone rafraîchit ensuite la session, une fois, s'il y en a une : sur le fil de la session,
 * [Capture.fil], il demande le jeton d'accès, non forcé, comme le ferait le relais. Une ligne de journal
 * dit l'issue, sans valeur secrète : `démarrage : demande_jeton_acces → jeton`, par exemple.
 *
 * La reprise passe la première : elle seule ne vaut que dans les secondes qui suivent le signal.
 * `goAsync` garde le récepteur vivant jusqu'à la fin.
 */
class DemarrageRecu : BroadcastReceiver() {

    // L'action vérifiée : un intent sans elle n'est pas l'un des signaux (lint, UnsafeProtectedBroadcastReceiver).
    override fun onReceive(contexte: Context, intent: Intent) {
        val demarrage = intent.action == Intent.ACTION_BOOT_COMPLETED
        if (!demarrage && intent.action != Intent.ACTION_MY_PACKAGE_REPLACED) return
        val attente = goAsync()
        val application = contexte.applicationContext
        val montage = Capture.montage(application)
        montage.regie.reprendre(parLeSysteme = true) {
            Capture.fil.execute {
                try {
                    if (demarrage) rafraichir(application)
                } finally {
                    montage.surLeFilPrincipal(attente::finish)
                }
            }
        }
    }

    private fun rafraichir(application: Context) {
        val demande = Courrier(Nature.DEMANDE_JETON_ACCES, mapOf(Cle.FORCER to false))
        Guichet.traiter(demande, { Capture.session(application) }) { Log.i(Capture.JOURNAL, "démarrage : $it") }
    }
}
