package com.arpendo.capture

import org.json.JSONException
import org.json.JSONObject
import java.io.IOException
import java.io.InterruptedIOException
import java.net.HttpURLConnection
import java.net.SocketTimeoutException
import java.net.URL
import java.net.URLConnection
import java.net.UnknownServiceException
import java.nio.ByteBuffer
import java.nio.charset.CharacterCodingException

/**
 * L'issue d'un échange avec le serveur, une fois classé : ce que `:capture` en fait se décide sur
 * elle (ADR backend-11, « Décision », points 3, 4 et 7). Les noms sont ceux d'`IssueDEchange`, dans
 * le domaine C# : la réponse `Reseau` du relais portera l'un d'eux, que le C# relira sans table de
 * traduction. `contrats/pont.json` les épingle des deux côtés (`PontContratTest`,
 * `PontContratTests`).
 */
enum class Issue {
    /** Un 204, ou une réponse 2xx dont le corps est un objet JSON. */
    Succes,

    /** Une réponse 2xx, hors 204, dont le corps n'est pas un objet JSON : vide, illisible, d'une autre racine. */
    ReponseInvalide,

    /** 401 : jeton d'accès refusé ; sur la route de rafraîchissement, session perdue. */
    NonAuthentifie,

    /** 403, hors compte banni. */
    Interdit,

    /** 403 `compte_banni`. */
    CompteBanni,

    /** 426 : cette version n'est plus acceptée (`api/README.md`, « Contrôle de version du client »). */
    MiseAJourRequise,

    /** 429 : le serveur demande d'attendre. */
    TropDeRequetes,

    /** 5xx. */
    ErreurServeur,

    /** Tout autre statut : un 4xx sans traitement propre, un 3xx, ce que le serveur n'émet pas. */
    AutreStatut,

    /** Aucune réponse dans le délai, réseau présent. */
    DelaiDepasse,

    /** Aucune réponse, et le téléphone n'a aucun réseau. */
    PasDeReseau,

    /** Aucune réponse, réseau présent : connexion refusée, nom introuvable, échec TLS. */
    ServeurInjoignable,
}

/**
 * Une requête à l'api.
 *
 * Une classe simple, pas un `data class` : son texte (`toString`) ne doit pas porter le jeton ni le
 * corps, qu'un journal recopierait.
 *
 * @param methode la méthode HTTP : `GET`, `POST`, `PUT` ou `DELETE`.
 * @param chemin le chemin sous la racine de l'api, `/v1/auth/refresh` par exemple.
 * @param corps le corps JSON, envoyé en UTF-8 ; `null` pour une requête sans corps.
 * @param jetonAcces le jeton d'accès, envoyé en `Authorization: Bearer` ; `null` pour une route
 *   anonyme, qui ne reçoit alors aucun en-tête `Authorization`.
 * @throws IllegalArgumentException si [chemin] ne commence pas par `/`, ou si un `GET` porte un
 *   corps : `HttpURLConnection` le changerait en `POST`.
 */
class Requete(val methode: String, val chemin: String, val corps: JSONObject? = null, val jetonAcces: String? = null) {
    init {
        require(chemin.startsWith("/")) { "Le chemin d'une requête commence par /" }
        require(corps == null || methode != "GET") { "Une requête GET ne porte pas de corps" }
    }
}

/**
 * Un échange classé : l'`EchangeClasse` du domaine C#, avec son corps. Une classe simple, comme
 * [Requete] : [corps] peut porter des jetons.
 *
 * @property issue l'issue de l'échange.
 * @property corps l'objet JSON du corps d'un [Issue.Succes] ; `null` pour un 204 et toute autre issue.
 * @property raison le code du corps d'erreur, `{"detail": {"code": "…"}}` (ADR backend-09, point 4),
 *   sur toute réponse hors 2xx qui en porte un en chaîne ; `null` sinon.
 * @property delaiSecondes sur un 429, l'attente que demande `Retry-After`, en secondes ; `null`
 *   sinon, et quand l'en-tête est absent ou illisible.
 * @property dateServeurMs l'heure du serveur, en millisecondes depuis l'epoch : l'en-tête `Date` de
 *   la réponse, à la seconde, quel que soit son statut ; `null` quand il est absent ou illisible,
 *   et sur une panne.
 */
class Echange(
    val issue: Issue,
    val corps: JSONObject? = null,
    val raison: String? = null,
    val delaiSecondes: Int? = null,
    val dateServeurMs: Long? = null,
)

/**
 * Le client HTTP de `:capture`, pour les routes `/v1/auth/…`, `/v1/compte` et les lots de positions
 * (ADR backend-11, « Décision », points 1 et 3 ; ADR client-06, point 1). `HttpURLConnection` et
 * `org.json` de la plateforme, sans dépendance.
 *
 * Chaque requête porte `X-Client-Build` (`api/README.md`, « Contrôle de version du client ») et
 * `Accept: application/json`. Les redirections ne sont pas suivies : un 3xx est un
 * [Issue.AutreStatut].
 *
 * Le classement suit `ClassificationDesEchanges`, dans le domaine C# : un 204, que rendent la
 * déconnexion et `DELETE /v1/compte`, est un [Issue.Succes] sans corps. Le client ne réessaie rien : l'espacement des reprises
 * ([Espacement]) est à l'appelant. Il ne journalise rien, et ne lève pour aucune panne réseau.
 *
 * Le corps se décode en UTF-8 strict, puis se lit par `org.json`. Celui d'Android tolère un texte
 * après l'objet, des clés sans guillemets, des chaînes entre apostrophes (`JSONTokener`, sources
 * d'`android-36`) ; il est récursif, et un corps imbriqué au-delà de la pile y lève
 * `StackOverflowError`, que la lecture rattrape : le corps est alors illisible. Les tests tournent
 * sur celui de Maven, 20261213 : mêmes tolérances, mais la profondeur y est bornée, et un corps trop
 * imbriqué y lève `JSONException` (mesuré le 16 décembre 2026). Ils s'en tiennent aux corps que les
 * deux lisent de même ; la `StackOverflowError` n'y est que lue.
 * ponytail: ces tolérances classent en succès un corps presque JSON, que l'api n'émet pas ; une
 * lecture stricte s'écrira ici le jour où un tel corps passe.
 *
 * Pas de verrou : chaque appel ouvre sa connexion, et l'appelant décide de la concurrence.
 *
 * @param racine la racine de l'api, en `http://` ou `https://`. Un `/` final est retiré :
 *   `https://api.example/` vaut `https://api.example`.
 * @param numeroDeBuild le `versionCode` de l'application, porté par `X-Client-Build`.
 * @param reseauPresent vrai si le téléphone a un réseau ; lu seulement quand l'échange échoue sans
 *   réponse, au moment de l'échec.
 * @param delaiConnexionMs le délai d'établissement de la connexion, par adresse.
 * @param delaiLectureMs le délai de chaque lecture de la réponse.
 * @param ouvrirConnexion ouvre la connexion d'une adresse : `URL.openConnection()`, que les tests
 *   remplacent pour lire les délais posés ou lever une panne donnée.
 * @throws IllegalArgumentException si [racine] n'est ni en `http://` ni en `https://`.
 */
class ClientHttp(
    racine: String,
    private val numeroDeBuild: Long,
    private val reseauPresent: () -> Boolean,
    private val delaiConnexionMs: Int = DELAI_PAR_DEFAUT_MS,
    private val delaiLectureMs: Int = DELAI_PAR_DEFAUT_MS,
    private val ouvrirConnexion: (URL) -> URLConnection = URL::openConnection,
) {
    private val racine = racine.trimEnd('/')

    init {
        require(racine.startsWith("http://") || racine.startsWith("https://")) { "La racine de l'api n'est ni en http:// ni en https://" }
    }

    /**
     * Envoie la requête et classe l'échange. Bloquant : jamais sur le fil principal.
     *
     * @param requete la requête, envoyée telle quelle, sans nouvelle tentative.
     * @return l'échange classé. Une panne de transport — une `IOException` : connexion
     *   impossible, délai dépassé, lecture interrompue — est une issue, jamais une exception. Le
     *   refus du HTTP en clair par la politique réseau d'Android en est une : une `IOException`
     *   ordinaire, sans type propre (`HttpHandler`, sources d'`android-36`).
     * @throws java.net.UnknownServiceException une configuration refusée — aucun protocole commun
     *   avec le serveur : la reprendre ne la changerait pas.
     * @throws java.io.InterruptedIOException hors `SocketTimeoutException` : le fil appelant a été
     *   interrompu, l'échange est abandonné.
     */
    fun envoyer(requete: Requete): Echange {
        val connexion = ouvrir(requete)
        return try {
            requete.corps?.let { corps -> connexion.outputStream.use { it.write(corps.toString().toByteArray(Charsets.UTF_8)) } }
            reponse(connexion)
        } catch (e: IOException) {
            panne(e)
        } finally {
            connexion.disconnect()
        }
    }

    // La connexion prête à partir, sans réseau encore : une erreur ici, de programmation, lève.
    private fun ouvrir(requete: Requete): HttpURLConnection =
        (ouvrirConnexion(URL(racine + requete.chemin)) as HttpURLConnection).apply {
            requestMethod = requete.methode
            instanceFollowRedirects = false
            connectTimeout = delaiConnexionMs
            readTimeout = delaiLectureMs
            setRequestProperty("X-Client-Build", numeroDeBuild.toString())
            setRequestProperty("Accept", "application/json")
            requete.jetonAcces?.let { setRequestProperty("Authorization", "Bearer $it") }
            if (requete.corps != null) {
                doOutput = true
                setRequestProperty("Content-Type", "application/json; charset=utf-8")
            }
        }

    // La réponse lue : son corps d'un 4xx ou d'un 5xx sur errorStream, où inputStream lève ;
    // errorStream est nul sans corps.
    private fun reponse(connexion: HttpURLConnection): Echange {
        val statut = connexion.responseCode
        val flux = if (statut >= 400) connexion.errorStream else connexion.inputStream
        val objet = flux?.use { it.readBytes() }?.let(::objetJson)
        return classer(statut, connexion.getHeaderField("Retry-After"), objet, dateServeurMs(connexion))
    }

    // Une configuration refusée et un fil interrompu lèvent : les reprendre n'y changerait rien.
    // Sinon, sans réseau, toute panne laisse hors ligne ; avec, le délai dépassé se distingue du
    // reste.
    private fun panne(e: IOException): Echange {
        if (e is UnknownServiceException || (e is InterruptedIOException && e !is SocketTimeoutException)) throw e
        return Echange(
            when {
                !reseauPresent() -> Issue.PasDeReseau
                e is SocketTimeoutException -> Issue.DelaiDepasse
                else -> Issue.ServeurInjoignable
            },
        )
    }

    private companion object {
        // Le délai d'une tentative est de 10 s (spec UX §2.1) : 5 pour la connexion, 5 pour la
        // lecture. ponytail: HttpURLConnection n'a pas de délai d'échange entier — la résolution du
        // nom, une seconde adresse, une réponse lue en plusieurs fois l'allongent ; un minuteur
        // qui appelle disconnect() le jour où une attente mesurée dépasse les 10 s.
        const val DELAI_PAR_DEFAUT_MS = 5_000

        // Le seul code qui change l'issue : sous un 403, il distingue la session perdue d'un refus
        // ordinaire (ADR backend-11, point 4).
        const val CODE_COMPTE_BANNI = "compte_banni"

        // Une réponse classée, de son statut, de son en-tête Retry-After, de l'objet JSON de son corps
        // (null s'il n'en a pas) et de son heure.
        fun classer(statut: Int, retryAfter: String?, objet: JSONObject?, dateServeurMs: Long?): Echange {
            val succes = statut in 200..299
            val raison = if (succes) null else objet?.optJSONObject("detail")?.opt("code") as? String
            val issue = when (statut) {
                204 -> Issue.Succes
                in 200..299 -> if (objet == null) Issue.ReponseInvalide else Issue.Succes
                401 -> Issue.NonAuthentifie
                403 -> if (raison == CODE_COMPTE_BANNI) Issue.CompteBanni else Issue.Interdit
                426 -> Issue.MiseAJourRequise
                429 -> Issue.TropDeRequetes
                in 500..599 -> Issue.ErreurServeur
                else -> Issue.AutreStatut
            }
            val delai = if (issue == Issue.TropDeRequetes) secondes(retryAfter) else null
            return Echange(issue, objet.takeIf { succes }, raison, delai, dateServeurMs)
        }

        // L'en-tête Date. getHeaderFieldDate rend sa valeur par défaut quand il est absent ou
        // illisible (HttpURLConnection, sources d'android-36 et du JDK 17) : 0, l'epoch, qu'aucune
        // horloge de serveur ne rend.
        fun dateServeurMs(connexion: HttpURLConnection): Long? = connexion.getHeaderFieldDate("Date", 0).takeIf { it > 0 }

        // `delay-seconds` : des chiffres ASCII seuls (RFC 9110, §10.2.3), la seule forme qu'émet
        // l'api ; toIntOrNull seul admettrait un signe.
        fun secondes(valeur: String?): Int? = valeur?.takeIf { it.all { chiffre -> chiffre in '0'..'9' } }?.toIntOrNull()

        // L'objet JSON du corps, ou null : octets UTF-8 invalides, texte illisible, autre racine.
        fun objetJson(octets: ByteArray): JSONObject? = try {
            JSONObject(Charsets.UTF_8.newDecoder().decode(ByteBuffer.wrap(octets)).toString())
        } catch (e: CharacterCodingException) {
            null
        } catch (e: JSONException) {
            null
        } catch (e: StackOverflowError) {
            // L'org.json d'Android, récursif, sur un corps trop imbriqué. Lu seulement : celui de
            // Maven, sous les tests JVM, borne la profondeur et lève JSONException.
            null
        }
    }
}
