package com.arpendo.capture

/**
 * La nature d'un message du relais entre le processus Unity et `:capture` (ADR backend-11,
 * « Décision », point 3) : une demande de `Pont`, sa réponse, ou un événement que `:capture`
 * envoie sans demande à son abonné. Chacune a sa plage de `Message.what` : 1 à 11, 101 à 109, 201 à
 * 206.
 *
 * `Pont` garde les mêmes, de son côté : `contrats/pont.json` les épingle des deux côtés, groupe
 * `messages`, sous leur [nom] (`PontContratTest`).
 *
 * @property what le code de `Message.what`.
 * @property duMoteur la demande va au [Moteur], par le [GuichetDeCapture] ; sinon à la [Session], par
 *   le [Guichet].
 */
enum class Nature(val what: Int, val duMoteur: Boolean = false) {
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

    /** Démarrer la capture d'une partie, ou corriger sa fin : [Cle.PARTIE], [Cle.FIN]. */
    DEMANDE_CAPTURE(6, duMoteur = true),

    /** Arrêter la capture et oublier la partie, sans valeur. */
    DEMANDE_ARRET(7, duMoteur = true),

    /** Réessayer l'envoi sans attendre, sans valeur. */
    DEMANDE_REESSAI(8, duMoteur = true),

    /** Le joueur sait que des positions ont été perdues, sans valeur. */
    DEMANDE_PERTE_DITE(9, duMoteur = true),

    /** Recevoir les événements de la capture, sans valeur. Le dernier abonné remplace le précédent. */
    DEMANDE_ABONNEMENT(10, duMoteur = true),

    /** L'app passe au premier plan, ou le quitte : [Cle.PREMIER_PLAN]. */
    DEMANDE_PREMIER_PLAN(11, duMoteur = true),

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

    /** La demande faite, quand elle n'attend pas d'autre réponse ; sans valeur. */
    FAIT(108),

    /** Un échec : [Cle.CODE] (KDoc de [Session], « Le code d'un échec » ; [Guichet.INTERNE]). */
    ECHEC(109),

    /**
     * Un relevé : [Cle.INSTANT], [Cle.LATITUDE], [Cle.LONGITUDE], [Cle.MARGE], [Cle.TUILE],
     * [Cle.IMMOBILE], [Cle.SIMULEE].
     */
    POSITION(201),

    /** Un lot appliqué : [Cle.INSTANT], celui de son dernier point, et [Cle.REPONSE]. */
    LOT(202),

    /** Un lot abandonné : [Cle.INSTANT], celui de son dernier point. */
    LOT_ABANDONNE(203),

    /** L'état du réseau : [Cle.ETAT], et [Cle.ISSUE] s'il n'est pas stable. */
    ETAT_RESEAU(204),

    /** Des positions ont été perdues, sans valeur ; redit tant que [DEMANDE_PERTE_DITE] ne l'accuse pas. */
    PERTE(205),

    /** La capture s'est arrêtée d'elle-même : [Cle.RAISON], un nom de [RaisonDArret]. */
    CAPTURE_ARRETEE(206),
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

    /** La raison d'une session perdue, ou d'une capture arrêtée : une chaîne. */
    const val RAISON = "raison"

    /** Le nom de l'[Issue] d'un échange : une chaîne. */
    const val ISSUE = "issue"

    /** Le code d'un échec : une chaîne. */
    const val CODE = "code"

    /** L'identifiant d'une partie : une chaîne. */
    const val PARTIE = "partie"

    /** La fin d'une partie, `ends_at`, en millisecondes depuis l'epoch : un `Long`. */
    const val FIN = "fin"

    /** L'app est-elle au premier plan ? Un booléen. */
    const val PREMIER_PLAN = "premier_plan"

    /** Un instant de l'horloge monotone (`elapsedRealtime`), en millisecondes : un `Long`. */
    const val INSTANT = "instant"

    /** La latitude, en degrés WGS84 : un `Double`. */
    const val LATITUDE = "latitude"

    /** La longitude, en degrés WGS84 : un `Double`. */
    const val LONGITUDE = "longitude"

    /** La marge d'erreur, en mètres : un `Double`. */
    const val MARGE = "marge"

    /** L'index H3 d'une tuile, en hexadécimal sans préfixe, comme l'api l'écrit : une chaîne. */
    const val TUILE = "tuile"

    /** Le joueur n'a pas bougé : un booléen. */
    const val IMMOBILE = "immobile"

    /** La position est simulée : un booléen. */
    const val SIMULEE = "simulee"

    /** Le corps JSON de la réponse de l'api à un lot : une chaîne. */
    const val REPONSE = "reponse"

    /** Le nom d'un [EtatReseau] : une chaîne. */
    const val ETAT = "etat"
}

/** L'identifiant, en `Message.arg1`, d'un événement, qui ne répond à aucune demande. Les demandes partent de 1. */
internal const val SANS_DEMANDE = 0

/**
 * Un message du relais, hors d'Android : son `what` et les valeurs de son `Bundle`. Le service le
 * passe de `Message` à [Courrier] et retour (`ServiceCapture`) ; le reste se teste sur la JVM.
 *
 * Une classe simple, pas un `data class` : son texte (`toString`) ne porte pas [valeurs], où vont
 * les jetons et les positions.
 *
 * @property what le code de `Message.what` : celui d'une [Nature], ou un code inconnu reçu tel quel.
 * @property valeurs les valeurs, par clé de [Cle] : des chaînes, des `Long`, des `Double`, des booléens.
 *   Une valeur absente n'a pas de clé.
 */
class Courrier(val what: Int, val valeurs: Map<String, Any> = emptyMap()) {
    constructor(nature: Nature, valeurs: Map<String, Any> = emptyMap()) : this(nature.what, valeurs)
}
