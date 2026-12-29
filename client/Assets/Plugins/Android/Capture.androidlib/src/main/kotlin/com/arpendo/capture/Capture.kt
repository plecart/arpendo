package com.arpendo.capture

import android.content.Context
import android.net.ConnectivityManager
import android.net.NetworkCapabilities
import android.os.Build
import java.util.concurrent.ExecutorService
import java.util.concurrent.Executors

/**
 * Le processus `:capture` (ADR backend-11, « Décision », points 3 et 6) : le point unique qui crée sa
 * [Session], une fois par processus, et le fil où le relais travaille. Le service du relais
 * ([ServiceCapture]) et le récepteur du démarrage ([DemarrageRecu]) partagent l'une et l'autre.
 */
internal object Capture {

    /** L'étiquette des lignes de journal de `:capture`, dans `logcat`. */
    const val JOURNAL = "ArpendoCapture"

    /**
     * Le fil de la session, pour le relais et le démarrage : leurs demandes y passent une à une, dans
     * l'ordre. Il garde le fil principal libre, car elle bloque sur le disque, le Keystore et le
     * réseau. D'autres fils peuvent l'appeler : elle se sérialise elle-même.
     */
    val fil: ExecutorService = Executors.newSingleThreadExecutor()

    // Créée au premier appel de session(), et lue sous son verrou.
    private var session: Session? = null

    /**
     * La session du processus, créée au premier appel : elle lit alors son magasin, dans
     * `noBackupFilesDir`, chiffré par [ChiffreKeystore]. Depuis tout fil, sauf le principal : deux
     * premiers appels simultanés n'en créent qu'une.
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
        return Session(magasin, { racine -> ClientHttp(racine, numeroDeBuild, reseauPresent) }, System::currentTimeMillis)
    }

    // Le versionCode de l'application, que porte X-Client-Build : longVersionCode dès l'API 28,
    // versionCode avant (minSdk 26).
    @Suppress("DEPRECATION")
    private fun numeroDeBuild(contexte: Context): Long {
        val info = contexte.packageManager.getPackageInfo(contexte.packageName, 0)
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) info.longVersionCode else info.versionCode.toLong()
    }
}
