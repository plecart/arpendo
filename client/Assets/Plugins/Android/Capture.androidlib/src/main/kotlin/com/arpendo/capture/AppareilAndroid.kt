package com.arpendo.capture

import android.app.AlarmManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.hardware.Sensor
import android.hardware.SensorManager
import android.hardware.TriggerEvent
import android.hardware.TriggerEventListener
import android.os.Handler
import android.os.PowerManager
import android.os.SystemClock

/**
 * Le téléphone, pour le [Moteur] : une classe mince, qui ne décide rien (ADR client-06, « Décision »,
 * point 3). Tout ce qui revient au moteur passe par [fil], le sien.
 *
 * Ce que dit Android, lu dans les sources d'`android-36` :
 * - `Handler.postDelayed` compte en `uptimeMillis` : le temps passé en veille retarde un rappel ;
 * - `AlarmManager.setAndAllowWhileIdle` sonne même en veille profonde (Doze), sans autorisation, mais
 *   espacé et approximatif : jamais avant l'heure, dans l'heure qui suit hors économie de batterie (guide
 *   « Schedule alarms »). Une alarme exacte attendrait la fin de Doze, ou demanderait une autorisation ;
 * - le capteur de mouvement significatif réveille le téléphone, ne sert qu'une fois, refuse d'être armé
 *   deux fois et parle sur le fil principal.
 *
 * @param gps le GPS, qui rend ses positions au moteur.
 * @param envois l'envoi des lots.
 * @param afficherLeTexte affiche la notification ([VieDuService.afficher]).
 * @param arreterLeService arrête le service ([VieDuService.arreter]).
 */
internal class AppareilAndroid(
    contexte: Context,
    private val fil: Handler,
    private val veille: Veille,
    private val gps: PositionsGps,
    private val envois: Envois,
    private val afficherLeTexte: (String) -> Unit,
    private val arreterLeService: () -> Unit,
    private val moteur: () -> Moteur,
) : Appareil {
    private val alarmes = contexte.getSystemService(AlarmManager::class.java)
    private val capteurs = contexte.getSystemService(SensorManager::class.java)
    private val capteurDeMouvement: Sensor? = capteurs.getDefaultSensor(Sensor.TYPE_SIGNIFICANT_MOTION)

    private val rappel = Runnable { moteur().reveiller() }
    private val reveil = PendingIntent.getBroadcast(contexte, 0, Intent(contexte, ReveilRecu::class.java), PendingIntent.FLAG_IMMUTABLE)

    // Le système n'attend pas le fil du moteur : le téléphone reste éveillé jusqu'à lui.
    private val mouvement = object : TriggerEventListener() {
        override fun onTrigger(evenement: TriggerEvent) {
            veille.prendre()
            fil.post {
                moteur().mouvement()
                veille.rendre()
            }
        }
    }

    override val maintenantMs: Long get() = SystemClock.elapsedRealtime()

    override val heureMs: Long get() = System.currentTimeMillis()

    override fun reglerGps(intervalleMs: Long?) = gps.regler(intervalleMs)

    override fun demanderPosition() = gps.demander()

    // Désarmé d'abord : requestTriggerSensor rend faux quand il est déjà armé.
    override fun armerMouvement(): Boolean {
        val capteur = capteurDeMouvement ?: return false
        capteurs.cancelTriggerSensor(mouvement, capteur)
        return capteurs.requestTriggerSensor(mouvement, capteur)
    }

    override fun programmerRappel(instantMs: Long) {
        fil.removeCallbacks(rappel)
        fil.postDelayed(rappel, instantMs - maintenantMs)
    }

    // Une même intention ne porte qu'une alarme : la nouvelle remplace la précédente (javadoc d'AlarmManager.set).
    override fun programmerReveil(instantMs: Long) =
        alarmes.setAndAllowWhileIdle(AlarmManager.ELAPSED_REALTIME_WAKEUP, instantMs, reveil)

    override fun envoyer(lot: Lot) = envois.envoyer(lot)

    override fun afficher(texte: String) = afficherLeTexte(texte)

    override fun arreter() {
        gps.arreter()
        capteurDeMouvement?.let { capteurs.cancelTriggerSensor(mouvement, it) }
        fil.removeCallbacks(rappel)
        alarmes.cancel(reveil)
        arreterLeService()
    }
}

/** La [Veille] d'Android : un verrou partiel, que chaque prise borne à [BORNE_MS]. */
internal class VeilleAndroid(contexte: Context) : Veille {

    private val verrou = contexte.getSystemService(PowerManager::class.java)
        .newWakeLock(PowerManager.PARTIAL_WAKE_LOCK, "arpendo:capture")

    override fun prendre() = verrou.acquire(BORNE_MS)

    override fun rendre() = verrou.release()

    private companion object {
        /**
         * Large : un envoi fait au plus trois échanges — le lot, le jeton, le lot rejoué —, de 10 s environ,
         * et une position unique s'attend 60 s ([PositionsGps]).
         */
        const val BORNE_MS = 90_000L
    }
}
