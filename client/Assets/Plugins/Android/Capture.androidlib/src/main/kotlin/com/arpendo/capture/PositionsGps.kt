package com.arpendo.capture

import android.location.GnssStatus
import android.location.Location
import android.location.LocationListener
import android.location.LocationManager
import android.location.LocationRequest
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.SystemClock

/**
 * Le GPS du téléphone, `LocationManager` sur [LocationManager.GPS_PROVIDER], sans Play Services (issue
 * #228). Absent, ou l'autorisation retirée, rien ne plante : une ligne de journal porte la classe de
 * l'exception.
 *
 * Coupé dans les réglages, le GPS se tait, puis reprend seul ; et le système garde le téléphone éveillé
 * pendant chaque rappel (javadoc de `requestLocationUpdates`, sources d'`android-36`) : ils arrivent donc
 * droit sur [fil], celui du moteur, qui traite la position avant de le rendre. Aucune coordonnée ne va au
 * journal.
 *
 * @param veille tient le téléphone éveillé pendant l'attente d'une position unique, avant Android 12.
 * @param mesure compte les marges d'erreur ; `null` hors d'une build de développement.
 * @param recevoir reçoit chaque position : [Moteur.position].
 */
internal class PositionsGps(
    private val gestionnaire: LocationManager,
    private val fil: Handler,
    private val veille: Veille,
    private val mesure: MesureDesMarges?,
    private val journal: (String) -> Unit,
    private val recevoir: (Position) -> Unit,
) {
    private val periodique = Ecoute { traiter(it) }
    private val unique = Ecoute {
        cesserLUnique()
        traiter(it)
    }
    private val finDeLUnique = Runnable { cesserLUnique() }

    // Avant Android 12 : une position unique s'attend, la veille prise.
    private var uniqueBornee = false

    // Les satellites du dernier fix, pour la seule mesure.
    private var satellites = 0
    private val etatDesSatellites = object : GnssStatus.Callback() {
        override fun onSatelliteStatusChanged(etat: GnssStatus) {
            satellites = (0 until etat.satelliteCount).count(etat::usedInFix)
        }

        override fun onStopped() {
            satellites = 0
        }
    }

    /** Demande une position tous les [intervalleMs], à la place de la demande précédente ; `null` l'arrête. */
    fun regler(intervalleMs: Long?) {
        if (intervalleMs == null) gestionnaire.removeUpdates(periodique) else ecouter(periodique, intervalleMs)
    }

    /** Demande une seule position ; sans elle au bout de [UNIQUE_MS], n'attend plus, même téléphone endormi. */
    fun demander() {
        cesserLUnique()
        ecouter(unique, intervalleMs = 0)
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) bornerLUnique()
    }

    /** N'attend plus aucune position. */
    fun arreter() {
        regler(null)
        cesserLUnique()
        gestionnaire.unregisterGnssStatusCallback(etatDesSatellites)
    }

    // postDelayed ne compte pas le temps de veille : le téléphone reste éveillé jusque-là.
    private fun bornerLUnique() {
        veille.prendre()
        uniqueBornee = true
        fil.postDelayed(finDeLUnique, UNIQUE_MS)
    }

    private fun cesserLUnique() {
        gestionnaire.removeUpdates(unique)
        if (!uniqueBornee) return
        uniqueBornee = false
        fil.removeCallbacks(finDeLUnique)
        veille.rendre()
    }

    private fun ecouter(ecoute: Ecoute, intervalleMs: Long) {
        try {
            if (ecoute === unique && Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                // Le système la retire seul, sa durée comptée sur l'horloge monotone (LocationRequest,
                // sources d'android-36).
                val demande = LocationRequest.Builder(intervalleMs)
                    .setQuality(LocationRequest.QUALITY_HIGH_ACCURACY)
                    .setDurationMillis(UNIQUE_MS)
                    .setMaxUpdates(1)
                    .build()
                gestionnaire.requestLocationUpdates(LocationManager.GPS_PROVIDER, demande, { fil.post(it) }, ecoute)
            } else {
                gestionnaire.requestLocationUpdates(LocationManager.GPS_PROVIDER, intervalleMs, 0f, ecoute, fil.looper)
            }
            if (mesure != null) gestionnaire.registerGnssStatusCallback(etatDesSatellites, fil)
        } catch (e: SecurityException) {
            journal("GPS refusé : ${e.javaClass.name}")
        } catch (e: IllegalArgumentException) {
            // Le téléphone n'a pas de fournisseur « gps ».
            journal("GPS absent : ${e.javaClass.name}")
        }
    }

    private fun traiter(lieu: Location) {
        val maintenantMs = SystemClock.elapsedRealtime()
        val position = positionDuGps(
            lieu.latitude,
            lieu.longitude,
            lieu.accuracy.takeIf { lieu.hasAccuracy() },
            lieu.elapsedRealtimeNanos,
            estSimulee(lieu),
            maintenantMs,
        ) ?: return
        if (!position.simulee) mesure?.noter(position.margeM, satellites, maintenantMs)
        recevoir(position)
    }

    @Suppress("DEPRECATION")
    private fun estSimulee(lieu: Location) = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) lieu.isMock else lieu.isFromMockProvider

    /**
     * Un `LocationListener` complet : avant Android 11, l'interface n'a pas de méthode par défaut, et le
     * système en appellerait une qui manque (javadoc de `LocationListener`, sources d'`android-36`).
     */
    private class Ecoute(private val recevoir: (Location) -> Unit) : LocationListener {
        override fun onLocationChanged(lieu: Location) = recevoir(lieu)
        override fun onProviderEnabled(fournisseur: String) = Unit
        override fun onProviderDisabled(fournisseur: String) = Unit

        @Deprecated("Appelée jusqu'à Android 9")
        override fun onStatusChanged(fournisseur: String?, etat: Int, extras: Bundle?) = Unit
    }

    private companion object {
        /** Sous un toit, une position unique n'arrivera pas : le GPS ne cherche pas plus longtemps. */
        const val UNIQUE_MS = 60_000L
    }
}

/**
 * La [Position] d'un fix d'Android, ou `null` sans marge d'erreur : elle ne prouverait rien.
 *
 * @param instantNs `Location.getElapsedRealtimeNanos()`. Une date future est ramenée à [maintenantMs] :
 *   gardée, elle ferait ignorer toutes les positions suivantes ([Releveur.relever]).
 */
internal fun positionDuGps(
    latitude: Double,
    longitude: Double,
    margeM: Float?,
    instantNs: Long,
    simulee: Boolean,
    maintenantMs: Long,
): Position? = margeM?.let { Position(latitude, longitude, it, minOf(instantNs / 1_000_000, maintenantMs), simulee) }
