package com.arpendo.capture

import com.sun.net.httpserver.Headers
import com.sun.net.httpserver.HttpServer
import java.io.Closeable
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.ServerSocket
import java.util.concurrent.ConcurrentLinkedQueue
import java.util.concurrent.CopyOnWriteArrayList
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit

/** Une requête que le faux serveur a reçue. */
class RequeteRecue(val methode: String, val chemin: String, val enTetes: Headers, val corps: ByteArray)

/**
 * Une réponse que le faux serveur rendra.
 *
 * @param statut le statut HTTP.
 * @param corps les octets du corps ; vide, la réponse n'en a pas.
 * @param enTetes les en-têtes de la réponse.
 * @param retenue vrai pour ne jamais répondre, jusqu'à la fermeture du serveur : un délai expiré.
 * @param avant ce que le serveur fait, la requête reçue, avant de répondre : attendre un verrou,
 *   par exemple. Il sert une requête à la fois.
 */
class ReponseScriptee(
    val statut: Int,
    val corps: ByteArray = ByteArray(0),
    val enTetes: Map<String, String> = emptyMap(),
    val retenue: Boolean = false,
    val avant: () -> Unit = {},
) {
    constructor(statut: Int, corps: String, enTetes: Map<String, String> = emptyMap()) :
        this(statut, corps.toByteArray(Charsets.UTF_8), enTetes)
}

/**
 * Un serveur HTTP de test, celui du JDK, sur la boucle locale et un port libre : il enregistre
 * chaque requête et rend [reponse], qu'on lui scripte.
 */
class FauxServeur : Closeable {

    private val serveur = HttpServer.create(InetSocketAddress(InetAddress.getByName(HOTE), 0), 0)
    private val fermeture = CountDownLatch(1)

    private val recues = CopyOnWriteArrayList<RequeteRecue>()

    /** Les requêtes reçues, dans leur ordre d'arrivée. */
    val requetes: List<RequeteRecue> get() = recues

    /** Les réponses à rendre d'abord, une par requête, dans l'ordre ; puis [reponse]. */
    val suivantes = ConcurrentLinkedQueue<ReponseScriptee>()

    /** La réponse à toute requête, quel que soit son chemin, une fois [suivantes] épuisées. */
    @Volatile
    var reponse = ReponseScriptee(200, "{}")

    /** La racine du serveur, `http://127.0.0.1:<port>`, sans `/` final. */
    val racine: String get() = "http://$HOTE:${serveur.address.port}"

    init {
        serveur.createContext("/") { echange ->
            echange.use {
                recues += RequeteRecue(it.requestMethod, it.requestURI.path, it.requestHeaders, it.requestBody.readBytes())
                val scriptee = suivantes.poll() ?: reponse
                if (scriptee.retenue) {
                    fermeture.await(ATTENTE_MAXIMALE_S, TimeUnit.SECONDS)
                    return@createContext
                }
                scriptee.avant()
                scriptee.enTetes.forEach { (nom, valeur) -> it.responseHeaders.add(nom, valeur) }
                // -1 : pas de corps, sous Content-length: 0 (sans en-tête pour un 204).
                it.sendResponseHeaders(scriptee.statut, if (scriptee.corps.isEmpty()) -1 else scriptee.corps.size.toLong())
                it.responseBody.write(scriptee.corps)
            }
        }
        serveur.start()
    }

    /** Libère une réponse retenue, puis arrête le serveur. */
    override fun close() {
        fermeture.countDown()
        serveur.stop(0)
    }

    companion object {
        private const val HOTE = "127.0.0.1"

        // Une réponse retenue n'attend pas plus : un test oublié ne bloque pas la suite.
        private const val ATTENTE_MAXIMALE_S = 10L

        /** Une racine où rien n'écoute, sur un port libre à l'instant : la connexion est refusée. */
        fun racineFermee() = "http://$HOTE:" + ServerSocket(0, 0, InetAddress.getByName(HOTE)).use { it.localPort }
    }
}
