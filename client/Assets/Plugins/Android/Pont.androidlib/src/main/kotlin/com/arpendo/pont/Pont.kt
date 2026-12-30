package com.arpendo.pont

import android.app.Activity
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.util.Log
import java.util.concurrent.Executor

/**
 * La façade que le C# appelle par `AndroidJavaObject` (ADR backend-11, « Décision », points 1 à 3) :
 * la connexion Google, le jeton d'accès, la déconnexion, la suppression du compte et la capture, par le
 * relais vers `:capture`. Chaque réponse revient par un [Rappel], et chaque événement de la capture par
 * un [RappelDeCapture], que le C# implémente par `AndroidJavaProxy`. `contrats/pont.json` épingle le nom
 * des classes, et les signatures du constructeur, des méthodes publiques et des rappels (groupes
 * `classes`, `methodes`, `rappels`, `rappels_de_capture`) : le C# les appelle par leur nom et leurs
 * arguments.
 *
 * Mince : elle construit le relais, sa liaison et la connexion Google, puis passe chaque appel, sur le
 * fil principal d'Android, aux [Demarches] et aux [DemarchesDeCapture], qui portent les enchaînements et
 * se testent sur la JVM. Les méthodes rendent la main aussitôt, depuis le fil d'Unity ou un autre ; les
 * rappels arrivent sur le fil principal, et le C# les ramène sur le sien.
 *
 * Le jeton de Google ne quitte jamais Kotlin : il va de Credential Manager à `:capture` par un seul
 * message, et le C# ne le voit jamais (point 1). Le jeton de rafraîchissement n'atteint jamais ce
 * processus.
 *
 * @param activite l'activité d'Unity, visible : elle porte la feuille de Credential Manager, et son
 *   cycle de vie dit à `:capture` si l'app est au premier plan. La liaison à `:capture` se fait dès la
 *   création, depuis le contexte de l'application.
 * @throws IllegalStateException si le service de `:capture` manque à l'application.
 */
class Pont(private val activite: Activity) {

    private val principal = Handler(Looper.getMainLooper())
    private val relais = Relais()
    private val demarches = Demarches(relais, ConnexionCredentialManager(activite, Executor { principal.post(it) }))
    private val capture = DemarchesDeCapture(relais) { Log.w(JOURNAL, it) }

    init {
        // Avant de suivre l'activité, visible ici : son premier arrêt remplacera cette annonce.
        capture.premierPlan(true)
        activite.application.registerActivityLifecycleCallbacks(SuiviDuPremierPlan(activite, capture::premierPlan))
        LiaisonCapture(activite, relais)
    }

    /**
     * La connexion (point 1) : [Demarches.seConnecter].
     *
     * @param clientWeb l'identifiant du client OAuth Web de l'api, que Credential Manager demande.
     * @param racine la racine de l'api, en `http://` ou `https://`.
     * @param rappel prévenu une fois : [Rappel.sessionOuverte], avec l'adresse du compte Google ;
     *   [Rappel.annule] si le joueur ferme la feuille ; [Rappel.echec] sinon, du code de `:capture` ou
     *   de [ConnexionGoogle].
     */
    fun seConnecter(clientWeb: String, racine: String, rappel: Rappel) = auFilPrincipal { demarches.seConnecter(clientWeb, racine, rappel) }

    /**
     * Le jeton d'accès (point 3).
     *
     * @param forcer vrai pour rafraîchir même un jeton frais : après le 401 d'une route à jeton.
     * @param rappel prévenu une fois : [Rappel.jeton], [Rappel.aucuneSession], [Rappel.sessionPerdue],
     *   [Rappel.reseau], [Rappel.miseAJourRequise] ou [Rappel.echec].
     */
    fun jetonAcces(forcer: Boolean, rappel: Rappel) = auFilPrincipal { demarches.jetonAcces(forcer, rappel) }

    /**
     * La déconnexion (point 3) : `:capture` ferme la session, puis l'état de Credential Manager est
     * effacé.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec] si `:capture` n'a pas su
     *   l'écrire.
     */
    fun seDeconnecter(rappel: Rappel) = auFilPrincipal { demarches.seDeconnecter(rappel) }

    /**
     * La suppression du compte (point 3 ; ADR backend-10) : `:capture` la demande à l'api, puis, sur
     * un succès, l'état de Credential Manager est effacé.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec] du code de `:capture`.
     */
    fun supprimerCompte(rappel: Rappel) = auFilPrincipal { demarches.supprimerCompte(rappel) }

    /**
     * Reçoit les événements de la capture, sans fin, à la place du précédent abonné. **À faire avant de
     * démarrer la capture** : ce qui se passe sans abonné est perdu, sauf l'état du réseau et la perte à
     * dire, redits à chaque abonnement, à chaque liaison et à chaque retour au premier plan.
     */
    fun abonnerCapture(rappel: RappelDeCapture) = auFilPrincipal { capture.abonner(rappel) }

    /**
     * Démarre la capture d'une partie. Déjà en cours, l'appel n'en change que la fin.
     *
     * @param partie l'identifiant de la partie.
     * @param finMs sa fin, `ends_at`, en millisecondes depuis l'epoch.
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec]. Une autorisation manquante, une
     *   partie déjà finie donnent [Rappel.fait], puis [RappelDeCapture.captureArretee].
     */
    fun demarrerCapture(partie: String, finMs: Long, rappel: Rappel) = auFilPrincipal { capture.demarrer(partie, finMs, rappel) }

    /**
     * Arrête la capture et oublie la partie, même si aucune n'est en cours ; sans
     * [RappelDeCapture.captureArretee].
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec].
     */
    fun arreterCapture(rappel: Rappel) = auFilPrincipal { capture.arreter(rappel) }

    /**
     * « Réessayer » : les positions en attente partent aussitôt, sauf si le serveur a demandé un délai.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec]. L'issue de l'envoi revient par
     *   [RappelDeCapture.etatReseau].
     */
    fun reessayerCapture(rappel: Rappel) = auFilPrincipal { capture.reessayer(rappel) }

    /**
     * Le joueur a vu le message de [RappelDeCapture.perte] : il ne reviendra plus.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec].
     */
    fun accuserPerte(rappel: Rappel) = auFilPrincipal { capture.accuserPerte(rappel) }

    /**
     * Le `versionCode` de l'application, que le C# porte en `X-Client-Build` sur ses propres
     * requêtes, comme `:capture` sur les siennes : `longVersionCode` dès l'API 28, `versionCode`
     * avant (minSdk 26).
     */
    @Suppress("DEPRECATION")
    fun numeroDeBuild(): Long {
        val info = activite.packageManager.getPackageInfo(activite.packageName, 0)
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) info.longVersionCode else info.versionCode.toLong()
    }

    private fun auFilPrincipal(travail: () -> Unit) {
        principal.post(travail)
    }

    private companion object {
        // L'étiquette des lignes de journal de Pont, dans logcat.
        const val JOURNAL = "ArpendoPont"
    }
}

/**
 * Les réponses de [Pont] au C#, qui l'implémente par `AndroidJavaProxy`. Chaque demande en reçoit
 * une seule, sur le fil principal d'Android.
 */
interface Rappel {
    /**
     * La session ouverte.
     *
     * @param jeton le jeton d'accès, à garder en mémoire seulement (ADR backend-11, point 2).
     * @param exp son échéance, en secondes depuis l'epoch.
     * @param compteId l'identifiant du compte.
     * @param pseudo son pseudo, `null` tant que le joueur n'en a pas choisi.
     * @param adresse l'adresse du compte Google, pour les Paramètres ; jamais envoyée à l'api.
     */
    fun sessionOuverte(jeton: String, exp: Long, compteId: String, pseudo: String?, adresse: String?)

    /** Le joueur a fermé la feuille de Credential Manager. */
    fun annule()

    /**
     * Un échec : un code du serveur, un nom d'issue d'échange, ou l'un des groupes `codes` et
     * `codes_pont` de `contrats/pont.json`.
     */
    fun echec(code: String)

    /** Le jeton d'accès et son échéance, en secondes depuis l'epoch. */
    fun jeton(valeur: String, exp: Long)

    /** Ni session ni perte notée : le joueur ne s'est jamais connecté, ou s'est déconnecté. */
    fun aucuneSession()

    /** La session perdue ; [raison] est l'une du groupe `raisons` de `contrats/pont.json`. */
    fun sessionPerdue(raison: String)

    /** Pas de jeton pour l'instant, la session gardée ; [issue] est l'une du groupe `issues`. */
    fun reseau(issue: String)

    /** Cette version n'est plus acceptée ; la session est gardée. */
    fun miseAJourRequise()

    /** La demande est faite : la déconnexion, la suppression du compte, ou une demande de la capture. */
    fun fait()
}

/**
 * Les événements de la capture (issue #228), que le C# reçoit par `AndroidJavaProxy`, sur le fil
 * principal d'Android. Un instant est en millisecondes sur l'horloge monotone du téléphone : il ne sert
 * qu'à rapprocher une position du lot qui la couvre.
 */
interface RappelDeCapture {
    /**
     * Une position du joueur, au premier plan comme en arrière-plan. Jamais au journal.
     *
     * @param margeM sa marge d'erreur, en mètres.
     * @param tuile l'index H3 de sa tuile, en hexadécimal, comme l'api l'écrit.
     * @param immobile le joueur n'a pas bougé : la position ne part pas au serveur et ne capture rien,
     *   sauf quand le réseau est coupé, où elle sert d'essai et peut capturer.
     */
    fun position(instantMs: Long, latitude: Double, longitude: Double, margeM: Double, tuile: String, immobile: Boolean, simulee: Boolean)

    /**
     * Le serveur a appliqué un lot, qui couvre les positions jusqu'à [dernierInstantMs] compris.
     *
     * @param reponse le corps JSON de `POST /v1/positions` (`api/README.md`, « Territoire »).
     */
    fun lotApplique(dernierInstantMs: Long, reponse: String)

    /** Le serveur a refusé un lot : aucune position jusqu'à [dernierInstantMs] compris n'a compté. */
    fun lotAbandonne(dernierInstantMs: Long)

    /**
     * L'état du réseau, au démarrage de la capture, à chaque changement, à chaque liaison et à chaque
     * retour au premier plan.
     *
     * @param etat l'un du groupe `etats_reseau` de `contrats/pont.json`.
     * @param issue ce qui l'explique, l'une du groupe `issues` ; `null` s'il est stable.
     */
    fun etatReseau(etat: String, issue: String?)

    /**
     * Des positions ont été perdues. Redit à chaque liaison et à chaque retour au premier plan, jusqu'à
     * [Pont.accuserPerte].
     */
    fun perte()

    /** La capture s'est arrêtée d'elle-même ; [raison] est l'une du groupe `raisons_arret`. */
    fun captureArretee(raison: String)
}
