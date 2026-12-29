package com.arpendo.pont

/**
 * La nature d'un message du relais entre le processus Unity et `:capture` (ADR backend-11,
 * « Décision », point 3) : une demande de [Pont], sa réponse, ou un événement que `:capture`
 * envoie sans demande à son abonné. Chacune a sa plage de `Message.what` : 1 à 11, 101 à 109, 201 à
 * 206.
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

    /** Démarrer la capture d'une partie, ou corriger sa fin : [Cle.PARTIE], [Cle.FIN]. */
    DEMANDE_CAPTURE(6),

    /** Arrêter la capture et oublier la partie, sans valeur. */
    DEMANDE_ARRET(7),

    /** Réessayer l'envoi sans attendre, sans valeur. */
    DEMANDE_REESSAI(8),

    /** Le joueur sait que des positions ont été perdues, sans valeur. */
    DEMANDE_PERTE_DITE(9),

    /** Recevoir les événements de la capture, sans valeur. Le dernier abonné remplace le précédent. */
    DEMANDE_ABONNEMENT(10),

    /** L'app passe au premier plan, ou le quitte : [Cle.PREMIER_PLAN]. */
    DEMANDE_PREMIER_PLAN(11),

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

    /** La demande faite, quand elle n'attend pas d'autre réponse ; sans valeur. */
    FAIT(108),

    /** Un échec : [Cle.CODE]. */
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

    /** La capture s'est arrêtée d'elle-même : [Cle.RAISON], un nom du groupe `raisons_arret`. */
    CAPTURE_ARRETEE(206),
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

    /** La raison d'une session perdue, ou d'une capture arrêtée : une chaîne. */
    const val RAISON = "raison"

    /** Le nom de l'issue d'un échange : une chaîne. */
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

    /** Le nom de l'état du réseau, l'un du groupe `etats_reseau` : une chaîne. */
    const val ETAT = "etat"
}

/** L'identifiant, en `Message.arg1`, d'un événement, qui ne répond à aucune demande. Les demandes partent de 1. */
internal const val SANS_DEMANDE = 0

/**
 * Un message du relais, hors d'Android : son `what` et les valeurs de son `Bundle`. La liaison le
 * passe de `Message` à [Courrier] et retour ([LiaisonCapture]) ; le reste se teste sur la JVM.
 *
 * Une classe simple, pas un `data class` : son texte (`toString`) ne porte pas [valeurs], où vont
 * les jetons et les positions.
 *
 * @property what le code de `Message.what` : celui d'une [Nature], ou un code inconnu reçu tel quel.
 * @property valeurs les valeurs, par clé de [Cle] : des chaînes, des `Long`, des `Double`, des booléens.
 *   Une valeur absente n'a pas de clé.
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
 * rappel, de même nom, avec ses valeurs. Une réponse [Nature.NONCE], qui ne s'adresse pas au C#,
 * d'un `what` inconnu, ou mal formée — une valeur absente ou d'un autre type que celui de sa [Cle] —,
 * rend [Rappel.echec] de code [INTERNE], comme `:capture` pour une demande mal formée.
 *
 * Ne lève pour aucune réponse : il tourne sur le fil principal d'Android, où une exception tuerait le
 * processus Unity, et le C# ne recevrait jamais de réponse. Les valeurs sont toutes lues avant
 * l'appel du rappel, dont les exceptions ne sont pas rattrapées.
 *
 * @param adresse l'adresse du compte Google, passée à [Rappel.sessionOuverte] seulement.
 */
internal fun Rappel.recevoir(reponse: Courrier, adresse: String? = null) {
    val valeurs = reponse.valeurs
    try {
        when (Nature.de(reponse.what)) {
            Nature.SESSION_OUVERTE -> sessionOuverte(
                valeurs.requise(Cle.JETON),
                valeurs.requise(Cle.EXP),
                valeurs.requise(Cle.COMPTE_ID),
                valeurs.facultative(Cle.PSEUDO),
                adresse,
            )
            Nature.JETON -> jeton(valeurs.requise(Cle.VALEUR), valeurs.requise(Cle.EXP))
            Nature.AUCUNE_SESSION -> aucuneSession()
            Nature.SESSION_PERDUE -> sessionPerdue(valeurs.requise(Cle.RAISON))
            Nature.RESEAU -> reseau(valeurs.requise(Cle.ISSUE))
            Nature.MISE_A_JOUR_REQUISE -> miseAJourRequise()
            Nature.FAIT -> fait()
            Nature.ECHEC -> echec(valeurs.requise(Cle.CODE))
            else -> echec(INTERNE)
        }
    } catch (e: CourrierMalForme) {
        echec(INTERNE)
    }
}

/**
 * Appelle sur ce rappel l'événement [evenement] de `:capture`. Un événement d'un `what` inconnu, ou mal
 * formé, s'ignore, et [journal] en reçoit une ligne, qui ne porte que son nom : jamais une valeur, car
 * un événement porte une position.
 *
 * Ne lève pour aucun événement, comme [Rappel.recevoir], et comme lui ne rattrape pas les exceptions du
 * rappel.
 */
internal fun RappelDeCapture.recevoir(evenement: Courrier, journal: (String) -> Unit) {
    val valeurs = evenement.valeurs
    val nature = Nature.de(evenement.what)
    try {
        when (nature) {
            Nature.POSITION -> position(
                valeurs.requise(Cle.INSTANT),
                valeurs.requise(Cle.LATITUDE),
                valeurs.requise(Cle.LONGITUDE),
                valeurs.requise(Cle.MARGE),
                valeurs.requise(Cle.TUILE),
                valeurs.requise(Cle.IMMOBILE),
                valeurs.requise(Cle.SIMULEE),
            )
            Nature.LOT -> lotApplique(valeurs.requise(Cle.INSTANT), valeurs.requise(Cle.REPONSE))
            Nature.LOT_ABANDONNE -> lotAbandonne(valeurs.requise(Cle.INSTANT))
            Nature.ETAT_RESEAU -> etatReseau(valeurs.requise(Cle.ETAT), valeurs.facultative(Cle.ISSUE))
            Nature.PERTE -> perte()
            Nature.CAPTURE_ARRETEE -> captureArretee(valeurs.requise(Cle.RAISON))
            else -> throw CourrierMalForme()
        }
    } catch (e: CourrierMalForme) {
        journal("événement ignoré : ${nature?.nom ?: evenement.what}")
    }
}

// Une valeur absente ou d'un autre type, ou un événement inconnu : levée avant tout appel du rappel,
// rattrapée par les deux recevoir() seulement.
private class CourrierMalForme : RuntimeException()

// La valeur de cette clé, du type qu'attend le rappel ; absente ou d'un autre type, lève CourrierMalForme.
private inline fun <reified T : Any> Map<String, Any>.requise(cle: String): T = get(cle) as? T ?: throw CourrierMalForme()

// La valeur de cette clé, du type qu'attend le rappel, ou null si elle est absente ; d'un autre type,
// lève CourrierMalForme.
private inline fun <reified T : Any> Map<String, Any>.facultative(cle: String): T? = get(cle)?.let { it as? T ?: throw CourrierMalForme() }
