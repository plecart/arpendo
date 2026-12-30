package com.arpendo.capture

import android.Manifest
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.pm.ApplicationInfo
import android.content.pm.PackageManager
import android.content.pm.ServiceInfo
import android.location.LocationManager
import android.net.ConnectivityManager
import android.net.Network
import android.os.Build
import android.os.Handler
import android.os.HandlerThread
import android.os.Looper
import android.os.SystemClock
import android.util.Log
import java.util.concurrent.Executor
import java.util.concurrent.Executors

/**
 * Le montage de la capture dans Android : la [Regie], la [VieDuService] et l'[AppareilAndroid] posés sur
 * leurs fils. Un par processus, que tient [Capture] ; il ne décide rien.
 *
 * Quatre fils : le principal, où vit le service ; celui de la session, [Capture.fil] ; celui des envois ;
 * et celui du moteur, un `Looper`, où le système livre aussi les positions et le réseau.
 *
 * @param contexte le contexte de l'application.
 */
internal class Montage(contexte: Context, filSession: Executor, private val session: () -> Session) {

    private val journal: (String) -> Unit = { Log.i(Capture.JOURNAL, it) }

    private val principal = Handler(Looper.getMainLooper())
    private val filDuMoteur = Handler(HandlerThread("capture-moteur").apply { start() }.looper)
    private val filDesEnvois = Executors.newSingleThreadExecutor()

    private val magasin = MagasinDePartie(contexte.noBackupFilesDir, journal)

    /** Ce qui garde le téléphone éveillé pendant un envoi, un réveil ou, avant Android 12, une position unique. */
    val veille: Veille = VeilleAndroid(contexte)

    /** Le service du système, que [ServiceCapture] occupe tant qu'il vit. */
    val service = ServiceAndroid(contexte)

    /** La vie du service, sur le fil principal. */
    val vie: VieDuService = VieDuService(
        service,
        { localisation(contexte) },
        refuser = { regie.serviceRefuse() },
        reprendre = { regie.reprendre(parLeSysteme = true) { repartie -> if (!repartie) surLeFilPrincipal(vie::sansReprise) } },
        journal,
    )

    val regie: Regie = Regie(
        filSession,
        { filDuMoteur.post(it) },
        filDesEnvois,
        session,
        magasin,
        { localisation(contexte) },
        System::currentTimeMillis,
        journal,
    ) { ecouteur -> construireLeMoteur(contexte, ecouteur) }

    /** Fait [geste] sur le fil principal, derrière ce que la régie y a déjà demandé au service. */
    fun surLeFilPrincipal(geste: () -> Unit) {
        principal.post(geste)
    }

    // h3-java d'abord : s'il manque, rien d'autre n'est à défaire.
    private fun construireLeMoteur(contexte: Context, ecouteur: Ecouteur): Moteur {
        val tuiles = Tuiles.surAndroid()
        lateinit var moteur: Moteur
        val gps = PositionsGps(
            contexte.getSystemService(LocationManager::class.java),
            filDuMoteur,
            veille,
            if (estDeDeveloppement(contexte)) MesureDesMarges(journal) else null,
            journal,
        ) { moteur.position(it) }
        val envois = Envois(
            filDesEnvois, { filDuMoteur.post(it) }, session, SystemClock::elapsedRealtime, System::currentTimeMillis, veille, journal,
        ) { lot, reponse -> moteur.recevoir(lot, reponse) }
        val appareil = AppareilAndroid(
            contexte,
            filDuMoteur,
            veille,
            gps,
            envois,
            { texte -> surLeFilPrincipal { vie.afficher(texte) } },
            { surLeFilPrincipal(vie::arreter) },
        ) { moteur }
        moteur = Moteur(appareil, ecouteur, tuiles, magasin, journal)
        suivreLeReseau(contexte)
        return moteur
    }

    // Un réseau déjà présent peut se dire dès l'inscription (non vérifié) : sans capture en cours, sans effet.
    private fun suivreLeReseau(contexte: Context) {
        val suivi = object : ConnectivityManager.NetworkCallback() {
            override fun onAvailable(reseau: Network) = regie.reseauRevenu()
        }
        contexte.getSystemService(ConnectivityManager::class.java).registerDefaultNetworkCallback(suivi, filDuMoteur)
    }

    private fun estDeDeveloppement(contexte: Context) = contexte.applicationInfo.flags and ApplicationInfo.FLAG_DEBUGGABLE != 0
}

/**
 * L'autorisation de localisation, lue à l'instant. La position approximative seule ne suffit pas :
 * exacte à 3 km² près (guide « Request location permissions »), elle dépasse de loin le seuil du serveur
 * (#226, décision 4). Avant Android 10, la localisation en arrière-plan n'est pas une autorisation à part
 * (`api-versions.xml` du SDK).
 */
internal fun localisation(contexte: Context): Localisation {
    fun accordee(autorisation: String) = contexte.checkSelfPermission(autorisation) == PackageManager.PERMISSION_GRANTED
    return when {
        !accordee(Manifest.permission.ACCESS_FINE_LOCATION) -> Localisation.Refusee
        Build.VERSION.SDK_INT < Build.VERSION_CODES.Q || accordee(Manifest.permission.ACCESS_BACKGROUND_LOCATION) -> Localisation.Toujours
        else -> Localisation.PendantLUtilisation
    }
}

/** Le [ServiceDuSysteme] d'Android, sur l'instance vivante de [ServiceCapture]. Sur le fil principal. */
internal class ServiceAndroid(private val contexte: Context) : ServiceDuSysteme {

    private val affiche = AfficheDeCapture(contexte)

    /** Le service démarré ; `null` quand il n'y en a pas. */
    var service: Service? = null

    override fun demander() {
        contexte.startForegroundService(Intent(contexte, ServiceCapture::class.java))
    }

    override fun passerAuPremierPlan(texte: String) {
        val service = service ?: return
        val notification = affiche.notification(texte)
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            service.startForeground(AfficheDeCapture.ID, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_LOCATION)
        } else {
            service.startForeground(AfficheDeCapture.ID, notification)
        }
    }

    override fun afficher(texte: String) = affiche.afficher(texte)

    override fun arreter() {
        service?.run {
            stopForeground(Service.STOP_FOREGROUND_REMOVE)
            stopSelf()
        }
    }
}
