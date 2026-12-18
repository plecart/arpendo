package com.arpendo.pont

import android.app.Activity
import android.os.Build
import android.os.Handler
import android.os.Looper
import java.util.concurrent.Executor

/**
 * La façade que le C# appelle par `AndroidJavaObject` (ADR backend-11, « Décision », points 1 à 3) :
 * la connexion Google, le jeton d'accès, la déconnexion et la suppression du compte, par le relais
 * vers `:capture`. Chaque réponse revient par un [Rappel], que le C# implémente par
 * `AndroidJavaProxy`. `contrats/pont.json` épingle les noms de la classe, de ses méthodes publiques
 * et des rappels (groupes `classes`, `methodes`, `rappels`) : le C# les appelle en chaînes.
 *
 * Les méthodes rendent la main aussitôt, depuis le fil d'Unity ou un autre : le travail passe sur le
 * fil principal d'Android, où les rappels arrivent ; le C# les ramène sur le sien.
 *
 * Le jeton de Google ne quitte jamais Kotlin : il va de Credential Manager à `:capture` par un seul
 * message, et le C# ne le voit jamais (point 1). Le jeton de rafraîchissement n'atteint jamais ce
 * processus.
 *
 * @param activite l'activité d'Unity : elle porte la feuille de Credential Manager. La liaison à
 *   `:capture` se fait dès la création, depuis le contexte de l'application.
 * @throws IllegalStateException si le service de `:capture` manque à l'application.
 */
class Pont(private val activite: Activity) {

    private val principal = Handler(Looper.getMainLooper())
    private val relais = Relais()
    private val google = ConnexionGoogle(activite, Executor { principal.post(it) })

    init {
        LiaisonCapture(activite, relais)
    }

    /**
     * La connexion (point 1) : un nonce de `:capture`, Credential Manager sous ce nonce, puis la
     * connexion de `:capture` par le jeton de Google.
     *
     * @param clientWeb l'identifiant du client OAuth Web de l'api, que Credential Manager demande.
     * @param racine la racine de l'api, en `http://` ou `https://`.
     * @param rappel prévenu une fois : [Rappel.sessionOuverte], avec l'adresse du compte Google ;
     *   [Rappel.annule] si le joueur ferme la feuille ; [Rappel.echec] sinon, du code de `:capture` ou
     *   de [ConnexionGoogle].
     */
    fun seConnecter(clientWeb: String, racine: String, rappel: Rappel) {
        auFilPrincipal {
            relais.demander(Courrier(Nature.DEMANDE_NONCE, mapOf(Cle.RACINE to racine))) { reponse ->
                val nonce = reponse.valeurs[Cle.VALEUR] as? String
                if (reponse.what != Nature.NONCE.what || nonce == null) return@demander rappel.recevoir(reponse)
                google.obtenir(clientWeb, nonce, rappel) { idToken, adresse ->
                    val connexion = Courrier(Nature.DEMANDE_CONNEXION, mapOf(Cle.RACINE to racine, Cle.ID_TOKEN to idToken))
                    relais.demander(connexion) { rappel.recevoir(it, adresse) }
                }
            }
        }
    }

    /**
     * Le jeton d'accès (point 3).
     *
     * @param forcer vrai pour rafraîchir même un jeton frais : après le 401 d'une route à jeton.
     * @param rappel prévenu une fois : [Rappel.jeton], [Rappel.aucuneSession], [Rappel.sessionPerdue],
     *   [Rappel.reseau], [Rappel.miseAJourRequise] ou [Rappel.echec].
     */
    fun jetonAcces(forcer: Boolean, rappel: Rappel) {
        auFilPrincipal {
            relais.demander(Courrier(Nature.DEMANDE_JETON_ACCES, mapOf(Cle.FORCER to forcer))) { rappel.recevoir(it) }
        }
    }

    /**
     * La déconnexion (point 3) : `:capture` ferme la session, puis l'état de Credential Manager est
     * effacé.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec] si `:capture` n'a pas su
     *   l'écrire.
     */
    fun seDeconnecter(rappel: Rappel) = puisOublierGoogle(Nature.DEMANDE_DECONNEXION, rappel)

    /**
     * La suppression du compte (point 3 ; ADR backend-10) : `:capture` la demande à l'api, puis, sur
     * un succès, l'état de Credential Manager est effacé.
     *
     * @param rappel prévenu une fois : [Rappel.fait], ou [Rappel.echec] du code de `:capture`.
     */
    fun supprimerCompte(rappel: Rappel) = puisOublierGoogle(Nature.DEMANDE_SUPPRESSION, rappel)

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

    // Une demande sans valeur dont le succès efface l'état de Credential Manager avant fait().
    private fun puisOublierGoogle(demande: Nature, rappel: Rappel) {
        auFilPrincipal {
            relais.demander(Courrier(demande)) { reponse ->
                if (reponse.what == Nature.FAIT.what) google.effacer(rappel::fait) else rappel.recevoir(reponse)
            }
        }
    }

    private fun auFilPrincipal(travail: () -> Unit) {
        principal.post(travail)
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

    /** La déconnexion ou la suppression du compte, faite. */
    fun fait()
}
