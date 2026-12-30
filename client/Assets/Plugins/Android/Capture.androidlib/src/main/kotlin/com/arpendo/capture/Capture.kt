package com.arpendo.capture

import android.content.Context
import android.net.ConnectivityManager
import android.net.NetworkCapabilities
import android.os.Build
import java.util.concurrent.ExecutorService
import java.util.concurrent.Executors

/**
 * Le processus `:capture` (ADR backend-11, « Décision », points 3 et 6) : le point unique qui crée sa
 * [Session] et son [Montage], une fois par processus, et le fil où la session travaille. Le service
 * ([ServiceCapture]) et le récepteur du démarrage ([DemarrageRecu]) les partagent.
 */
internal object Capture {

    /** L'étiquette des lignes de journal de `:capture`, dans `logcat`. */
    const val JOURNAL = "ArpendoCapture"

    /**
     * Le fil de la session, pour le relais, le démarrage et la reprise : leurs demandes y passent une à
     * une, dans l'ordre. Il garde le fil principal libre, car elle bloque sur le disque, le Keystore et le
     * réseau. Les lots de positions l'appellent d'un autre fil : elle se sérialise elle-même.
     */
    val fil: ExecutorService = Executors.newSingleThreadExecutor()

    // Créée au premier appel de session(), et lue sous son verrou.
    private var session: Session? = null

    // Créé au premier appel de montage(), et lu sous son propre verrou : le fil principal ne doit pas
    // attendre la création d'une session.
    private val verrouDuMontage = Any()
    private var montage: Montage? = null

    /** Le montage de la capture, créé au premier appel, depuis tout fil. [contexte] : comme [session]. */
    fun montage(contexte: Context): Montage = synchronized(verrouDuMontage) {
        montage ?: contexte.applicationContext.let { application ->
            Montage(application, fil) { session(application) }.also { montage = it }
        }
    }

    /**
     * La session du processus, créée au premier appel : elle lit alors son magasin, dans
     * `noBackupFilesDir`, chiffré par [ChiffreKeystore]. Sa fin arrête la capture. Depuis tout fil, sauf
     * le principal : deux premiers appels simultanés n'en créent qu'une.
     *
     * @param contexte un contexte de l'application, dont seul l'`applicationContext` est gardé.
     * @throws java.io.IOException si le magasin ne se lit pas : la session n'est pas créée, et l'appel
     *   suivant réessaie.
     */
    @Synchronized
    fun session(contexte: Context): Session = session ?: creer(contexte.applicationContext).also { session = it }

    // Les clients HTTP, un par requête et par racine, portent le versionCode et lisent le réseau du
    // moment ; l'horloge est celle du système.
    private fun creer(contexte: Context): Session {
        val numeroDeBuild = numeroDeBuild(contexte)
        val connectivite = contexte.getSystemService(ConnectivityManager::class.java)
        val reseauPresent = {
            connectivite.getNetworkCapabilities(connectivite.activeNetwork)?.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET) == true
        }
        val magasin = Magasin(contexte.noBackupFilesDir, ChiffreKeystore())
        return Session(
            magasin,
            { racine -> ClientHttp(racine, numeroDeBuild, reseauPresent) },
            System::currentTimeMillis,
            surFin = { montage(contexte).regie.sessionFinie() },
        )
    }

    // Le versionCode de l'application, que porte X-Client-Build : longVersionCode dès l'API 28,
    // versionCode avant (minSdk 26).
    @Suppress("DEPRECATION")
    private fun numeroDeBuild(contexte: Context): Long {
        val info = contexte.packageManager.getPackageInfo(contexte.packageName, 0)
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) info.longVersionCode else info.versionCode.toLong()
    }
}
