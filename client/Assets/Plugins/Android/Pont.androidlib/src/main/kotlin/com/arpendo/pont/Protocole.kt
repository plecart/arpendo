package com.arpendo.pont

/**
 * La nature d'un message du relais entre le processus Unity et `:capture` (ADR backend-11,
 * « Décision », point 3) : une demande de [Pont], ou une réponse de `:capture`, que porte
 * `Message.what`. Les demandes et les réponses ont des [what] disjoints : 1 à 5, puis 101 à 109.
 *
 * `Capture` garde les mêmes, de son côté, sans que l'un dépende de l'autre : `contrats/pont.json`
 * les épingle des deux côtés, groupe `messages`, sous leur [nom] (`PontContratTest`).
 *
 * @property what le code de `Message.what`.
 */
internal enum class Nature(val what: Int) {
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

    /** La session perdue : [Cle.RAISON]. */
    SESSION_PERDUE(105),

    /** Pas de jeton pour l'instant, la session gardée : [Cle.ISSUE], le nom d'une issue d'échange. */
    RESEAU(106),

    /** Cette version n'est plus acceptée, la session gardée ; sans valeur. */
    MISE_A_JOUR_REQUISE(107),

    /** La déconnexion ou la suppression faite, sans valeur. */
    FAIT(108),

    /** Un échec : [Cle.CODE]. */
    ECHEC(109),
    ;

    /** Son nom dans `contrats/pont.json` : `demande_jeton_acces`, `reseau`… */
    val nom: String get() = name.lowercase()

    companion object {
        /** La nature de [what], ou `null` si aucune ne le porte. */
        fun de(what: Int): Nature? = entries.firstOrNull { it.what == what }
    }
}

/**
 * Les clés du `Bundle` d'un message du relais. `Capture` garde les mêmes : `contrats/pont.json` les
 * épingle des deux côtés, groupe `cles`.
 */
internal object Cle {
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

    /** Le nom de l'issue d'un échange : une chaîne. */
    const val ISSUE = "issue"

    /** Le code d'un échec : une chaîne. */
    const val CODE = "code"
}

/**
 * Un message du relais, hors d'Android : son `what` et les valeurs de son `Bundle`. La liaison le
 * passe de `Message` à [Courrier] et retour ([LiaisonCapture]) ; le reste se teste sur la JVM.
 *
 * Une classe simple, pas un `data class` : son texte (`toString`) ne porte pas [valeurs], où vont
 * les jetons.
 *
 * @property what le code de `Message.what` : celui d'une [Nature], ou un code inconnu reçu tel quel.
 * @property valeurs les valeurs, par clé de [Cle] : des chaînes, des `Long`, des booléens. Une valeur
 *   absente n'a pas de clé.
 */
internal class Courrier(val what: Int, val valeurs: Map<String, Any> = emptyMap()) {
    constructor(nature: Nature, valeurs: Map<String, Any> = emptyMap()) : this(nature.what, valeurs)
}

/**
 * Le nom complet de la classe du service du relais, dans `:capture`, auquel [Pont] se lie par son
 * nom : `Pont` ne dépend pas de `Capture` (ADR client-06, « Décision », point 1).
 * `contrats/pont.json` l'épingle, groupe `service`.
 */
internal const val SERVICE_CAPTURE = "com.arpendo.capture.ServiceCapture"

/**
 * Le code d'un échec interne, au même sens des deux côtés : `:capture` le rend sur une demande qu'il
 * n'a pas su traiter, [recevoir] sur une réponse qu'il ne sait pas lire. `contrats/pont.json`
 * l'épingle, groupes `codes` et `codes_pont`.
 */
internal const val INTERNE = "interne"

/**
 * Appelle sur ce rappel la réponse [reponse] de `:capture` : chaque [Nature] de réponse a son
 * rappel, de même nom, avec ses valeurs. Une réponse [Nature.NONCE], qui ne s'adresse pas au C#, ou
 * d'un `what` inconnu, rend [Rappel.echec] de code [INTERNE].
 *
 * Une valeur absente ou d'un autre type lève (`NullPointerException`, `ClassCastException`) : une
 * faute de programmation entre deux modules du même APK, que la table de codage de chacun et
 * `contrats/pont.json` gardent.
 *
 * @param adresse l'adresse du compte Google, passée à [Rappel.sessionOuverte] seulement.
 */
internal fun Rappel.recevoir(reponse: Courrier, adresse: String? = null) {
    val valeurs = reponse.valeurs
    when (Nature.de(reponse.what)) {
        Nature.SESSION_OUVERTE -> sessionOuverte(
            valeurs[Cle.JETON] as String,
            valeurs[Cle.EXP] as Long,
            valeurs[Cle.COMPTE_ID] as String,
            valeurs[Cle.PSEUDO] as String?,
            adresse,
        )
        Nature.JETON -> jeton(valeurs[Cle.VALEUR] as String, valeurs[Cle.EXP] as Long)
        Nature.AUCUNE_SESSION -> aucuneSession()
        Nature.SESSION_PERDUE -> sessionPerdue(valeurs[Cle.RAISON] as String)
        Nature.RESEAU -> reseau(valeurs[Cle.ISSUE] as String)
        Nature.MISE_A_JOUR_REQUISE -> miseAJourRequise()
        Nature.FAIT -> fait()
        Nature.ECHEC -> echec(valeurs[Cle.CODE] as String)
        else -> echec(INTERNE)
    }
}
