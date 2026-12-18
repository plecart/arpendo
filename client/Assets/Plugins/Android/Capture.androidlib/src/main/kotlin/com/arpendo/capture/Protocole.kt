package com.arpendo.capture

/**
 * La nature d'un message du relais entre le processus Unity et `:capture` (ADR backend-11,
 * « Décision », point 3) : une demande de `Pont`, ou une réponse de `:capture`, que porte
 * `Message.what`. Les demandes et les réponses ont des [what] disjoints : 1 à 5, puis 101 à 109.
 *
 * `Pont` garde les mêmes, de son côté : `contrats/pont.json` les épingle des deux côtés, groupe
 * `messages`, sous leur [nom] (`PontContratTest`).
 *
 * @property what le code de `Message.what`.
 */
enum class Nature(val what: Int) {
    /** Un nonce pour Credential Manager : [Cle.RACINE]. */
    DEMANDE_NONCE(1),

    /** La connexion par le jeton de Google : [Cle.RACINE], [Cle.ID_TOKEN]. */
    DEMANDE_CONNEXION(2),

    /** Le jeton d'accès : [Cle.FORCER]. */
    DEMANDE_JETON_ACCES(3),

    /** La déconnexion, sans valeur. */
    DEMANDE_DECONNEXION(4),

    /** La suppression du compte, sans valeur. */
    DEMANDE_SUPPRESSION(5),

    /** Le nonce : [Cle.VALEUR]. */
    NONCE(101),

    /** La session ouverte : [Cle.JETON], [Cle.EXP], [Cle.COMPTE_ID], et [Cle.PSEUDO] s'il en a un. */
    SESSION_OUVERTE(102),

    /** Le jeton d'accès : [Cle.VALEUR], [Cle.EXP]. */
    JETON(103),

    /** Ni session ni perte notée, sans valeur. */
    AUCUNE_SESSION(104),

    /** La session perdue : [Cle.RAISON], l'une de [Session.RAISONS_DE_PERTE]. */
    SESSION_PERDUE(105),

    /** Pas de jeton pour l'instant, la session gardée : [Cle.ISSUE], un nom d'[Issue]. */
    RESEAU(106),

    /** Cette version n'est plus acceptée, la session gardée ; sans valeur. */
    MISE_A_JOUR_REQUISE(107),

    /** La déconnexion ou la suppression faite, sans valeur. */
    FAIT(108),

    /** Un échec : [Cle.CODE] (KDoc de [Session], « Le code d'un échec » ; [Guichet.INTERNE]). */
    ECHEC(109),
    ;

    /** Son nom dans `contrats/pont.json` et dans le journal : `demande_jeton_acces`, `reseau`… */
    val nom: String get() = name.lowercase()

    companion object {
        /** La nature de [what], ou `null` si aucune ne le porte. */
        fun de(what: Int): Nature? = entries.firstOrNull { it.what == what }
    }
}

/**
 * Les clés du `Bundle` d'un message du relais. `Pont` garde les mêmes : `contrats/pont.json` les
 * épingle des deux côtés, groupe `cles`.
 */
object Cle {
    /** La racine de l'api, en `http://` ou `https://` : une chaîne. */
    const val RACINE = "racine"

    /** Le jeton d'identité de Google : une chaîne. */
    const val ID_TOKEN = "id_token"

    /** Rafraîchir même un jeton frais : un booléen. */
    const val FORCER = "forcer"

    /** La valeur d'un nonce ou d'un jeton d'accès : une chaîne. */
    const val VALEUR = "valeur"

    /** Le jeton d'accès d'une session ouverte : une chaîne. */
    const val JETON = "jeton"

    /** L'échéance d'un jeton d'accès, en secondes depuis l'epoch : un `Long`. */
    const val EXP = "exp"

    /** L'identifiant du compte : une chaîne. */
    const val COMPTE_ID = "compte_id"

    /** Le pseudo du compte : une chaîne, absente tant que le joueur n'en a pas choisi. */
    const val PSEUDO = "pseudo"

    /** La raison d'une session perdue : une chaîne. */
    const val RAISON = "raison"

    /** Le nom de l'[Issue] d'un échange : une chaîne. */
    const val ISSUE = "issue"

    /** Le code d'un échec : une chaîne. */
    const val CODE = "code"
}

/**
 * Un message du relais, hors d'Android : son `what` et les valeurs de son `Bundle`. Le service le
 * passe de `Message` à [Courrier] et retour (`ServiceCapture`) ; le reste se teste sur la JVM.
 *
 * Une classe simple, pas un `data class` : son texte (`toString`) ne porte pas [valeurs], où vont
 * les jetons.
 *
 * @property what le code de `Message.what` : celui d'une [Nature], ou un code inconnu reçu tel quel.
 * @property valeurs les valeurs, par clé de [Cle] : des chaînes, des `Long`, des booléens. Une valeur
 *   absente n'a pas de clé.
 */
class Courrier(val what: Int, val valeurs: Map<String, Any> = emptyMap()) {
    constructor(nature: Nature, valeurs: Map<String, Any> = emptyMap()) : this(nature.what, valeurs)
}
