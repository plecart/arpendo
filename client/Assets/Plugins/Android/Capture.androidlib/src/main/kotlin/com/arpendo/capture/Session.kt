package com.arpendo.capture

import org.json.JSONObject

/**
 * Ce que [Session.jetonAcces] rend : les réponses de `JetonAcces` au relais (ADR backend-11,
 * « Décision », point 3), plus [MiseAJourRequise], la voie du contrôle de version (point 4).
 */
sealed interface ReponseJeton {
    /**
     * Un jeton d'accès. Une classe simple, pas un `data class` : son texte (`toString`) ne porte
     * pas [valeur].
     *
     * @property valeur le JWT, présenté en `Authorization: Bearer`.
     * @property exp son échéance, en secondes depuis l'epoch : l'horloge de `:capture` à sa
     *   réception, plus `expires_in`, arrondie vers le passé.
     */
    class Jeton(val valeur: String, val exp: Long) : ReponseJeton

    /** Ni session ni perte notée : le joueur ne s'est jamais connecté, ou s'est déconnecté. */
    object AucuneSession : ReponseJeton

    /** La session est perdue ; [raison] est l'une de [Session.RAISONS_DE_PERTE]. */
    class SessionPerdue(val raison: String) : ReponseJeton

    /**
     * Pas de jeton pour l'instant, la session gardée : [issue] est celle du dernier
     * rafraîchissement, rendue sans requête jusqu'à son échéance. Le nom de l'ADR et du relais ; le
     * domaine C# la lit en `JetonIndisponible`, car [issue] n'est pas toujours une panne réseau.
     */
    class Reseau(val issue: Issue) : ReponseJeton

    /** 426 : cette version n'est plus acceptée ; la session est gardée. */
    object MiseAJourRequise : ReponseJeton
}

/** Ce que [Session.demanderNonce] rend. */
sealed interface ReponseNonce {
    /** Le nonce à passer à Credential Manager. Une classe simple : son texte ne le porte pas. */
    class Nonce(val valeur: String) : ReponseNonce

    /** Un échec ; [code] suit la règle de [Session], « Le code d'un échec ». */
    class Echec(val code: String) : ReponseNonce
}

/** Ce que [Session.ouvrir] rend. */
sealed interface ReponseConnexion {
    /**
     * La session ouverte, écrite dans le magasin.
     *
     * @property jeton le jeton d'accès, gardé aussi en mémoire.
     * @property compteId l'identifiant du compte.
     * @property pseudo son pseudo, `null` tant que le joueur n'en a pas choisi.
     */
    class Ouverte(val jeton: ReponseJeton.Jeton, val compteId: String, val pseudo: String?) : ReponseConnexion

    /** Un échec ; [code] suit la règle de [Session], « Le code d'un échec ». */
    class Echec(val code: String) : ReponseConnexion
}

/** Ce que [Session.supprimerCompte] rend. */
sealed interface ReponseSuppression {
    /** Le compte supprimé, la session effacée. */
    object Fait : ReponseSuppression

    /** Un échec ; [code] suit la règle de [Session], « Le code d'un échec ». */
    class Echec(val code: String) : ReponseSuppression
}

/** Ce que [Session.envoyer] rend. Des classes simples : leur texte ne porte ni jeton ni corps. */
sealed interface ReponseAuthentifiee {
    /** L'échange tel quel : succès, refus ou panne, second 401 compris. */
    class Recue(val echange: Echange) : ReponseAuthentifiee

    /** Aucun jeton d'accès, et [reponse] dit pourquoi : jamais un [ReponseJeton.Jeton]. */
    class SansJeton(val reponse: ReponseJeton) : ReponseAuthentifiee

    /** La requête n'a plus lieu d'être : elle n'est pas partie, ou n'a pas été rejouée après un 401. */
    object SansObjet : ReponseAuthentifiee
}

/**
 * La session du joueur dans `:capture` (ADR backend-11, « Décision », points 1, 3, 4, 6 et 7) :
 * seule à appeler les routes `/v1/auth/…` et `DELETE /v1/compte`, seule à tenir le jeton de
 * rafraîchissement, par le [Magasin]. Les lots de positions partent par [envoyer].
 *
 * **Une par processus.** À sa création, elle lit le magasin : une session écrite passe en mémoire,
 * sans jeton d'accès ; une session illisible est perdue, de raison `stockage` (point 6).
 *
 * **Un seul verrou** sérialise toutes ses méthodes, appelables depuis plusieurs fils : un seul
 * rafraîchissement à la fois, quel que soit l'appelant — le relais du C#, le démarrage du téléphone,
 * l'envoi d'un lot —, et le second demandeur trouve le jeton frais. Seul l'échange d'[envoyer] se
 * fait hors de lui. Les méthodes sont bloquantes : jamais sur le fil principal.
 * ponytail: un verrou pour tout le reste — un nonce attend la fin d'un rafraîchissement ; un verrou
 * par route le jour où cette attente se mesure.
 *
 * **Le code d'un échec** ([ReponseNonce.Echec], [ReponseConnexion.Echec],
 * [ReponseSuppression.Echec]) : la raison de l'échange (`detail.code` du serveur) s'il en porte
 * une ; sinon le nom de son [Issue] (`PasDeReseau`, `ReponseInvalide`…) ; `stockage` si le magasin
 * ne s'écrit pas. Une suppression qui n'obtient pas de jeton rend celui de la réponse du jeton :
 * `aucune_session`, la raison d'une session perdue, le nom de l'issue d'un
 * [ReponseJeton.Reseau], ou `mise_a_jour_requise`.
 *
 * **Le disque d'abord.** Une session ouverte, perdue ou effacée s'écrit dans le magasin avant la
 * mémoire : si le magasin lève, la mémoire reste ce qu'elle était.
 *
 * **Ce qui lève** : une panne du disque, ci-dessus ; une configuration refusée et un fil
 * interrompu, que [ClientHttp.envoyer] laisse passer. Jamais une panne réseau.
 *
 * Elle ne journalise rien, et aucun jeton n'entre dans le texte d'une réponse.
 *
 * @param magasin le magasin de la session, lu à la création.
 * @param client le client HTTP d'une racine d'api, demandé à chaque requête, depuis plusieurs fils à
 *   la fois.
 * @param horloge l'heure, en millisecondes depuis l'epoch : `System::currentTimeMillis`. Elle date
 *   l'échéance d'un jeton, et mesure aussi le seuil et l'attente d'un échec.
 *   ponytail: durées sur l'horloge murale, qu'un recul de l'heure du téléphone prolonge ;
 *   `elapsedRealtime` le jour où un recul d'heure se mesure.
 * @param espacement l'espacement des reprises du rafraîchissement.
 * @param surFin prévenu quand la session prend fin : à la déconnexion, avant sa requête ; à la
 *   suppression du compte, une fois le serveur d'accord ; à la perte, quelle qu'en soit la raison, celle
 *   d'un magasin illisible comprise, dès la création. Une fois par fin, jamais sans session. Il passe
 *   avant l'effacement du magasin : si le disque lève, la session reste, et sa prochaine fin
 *   prévient de nouveau. Une connexion qui remplace une session n'en est pas une. Appelé sous le
 *   verrou : il ne rappelle pas la session, ne bloque pas et ne lève pas.
 * @throws java.io.IOException si le magasin ne se lit pas, ou si la perte d'une session illisible
 *   ne s'écrit pas : une panne du disque n'est pas une session perdue.
 */
class Session(
    private val magasin: Magasin,
    private val client: (racine: String) -> ClientHttp,
    private val horloge: () -> Long,
    private val espacement: Espacement = Espacement(),
    private val surFin: () -> Unit = {},
) {
    private val verrou = Any()

    // La session gardée, et son jeton d'accès quand elle en a reçu un ; sous le verrou.
    private var session: SessionStockee? = null
    private var acces: Acces? = null

    // Le dernier échec du rafraîchissement, jusqu'à son échéance ; null après un succès.
    private var attente: Attente? = null

    init {
        when (val lecture = magasin.lire()) {
            is Lecture.Presente -> session = lecture.session
            Lecture.Illisible -> {
                surFin()
                magasin.perdre(STOCKAGE)
            }
            Lecture.Aucune -> Unit
        }
    }

    /**
     * Demande un nonce, `POST /v1/auth/nonce` (point 1.1).
     *
     * @param racine la racine de l'api, celle de la connexion qui suivra.
     * @return [ReponseNonce.Nonce] sur un succès qui porte `nonce`, chaîne non vide ;
     *   [ReponseNonce.Echec] sinon, `ReponseInvalide` pour un succès sans nonce.
     * @throws IllegalArgumentException si [racine] n'est ni en `http://` ni en `https://`.
     */
    fun demanderNonce(racine: String): ReponseNonce = synchronized(verrou) {
        val echange = client(racine).envoyer(Requete("POST", "/v1/auth/nonce"))
        if (echange.issue != Issue.Succes) return ReponseNonce.Echec(code(echange))
        texte(echange.corps, "nonce")?.let { ReponseNonce.Nonce(it) } ?: ReponseNonce.Echec(Issue.ReponseInvalide.name)
    }

    /**
     * Ouvre une session par le jeton d'identité de Google, `POST /v1/auth/google` (point 1.3).
     *
     * Un succès complet porte `access_token`, `expires_in` entier positif, `refresh_token`,
     * `account.id`, et `account.pseudo`, chaîne ou `null`. Le magasin écrit alors la session
     * **avant** la réponse : `:capture` tué juste après la retrouve. Elle remplace la précédente,
     * en mémoire avec son jeton d'accès ; la perte notée s'efface, l'espacement repart de zéro. Un
     * magasin qui ne s'écrit pas laisse en mémoire la session précédente, s'il y en avait une.
     *
     * @param racine la racine de l'api, gardée avec la session.
     * @param idToken le jeton d'identité de Google ; il ne sort pas de cet appel.
     * @return [ReponseConnexion.Ouverte], `exp` à l'horloge plus `expires_in` ;
     *   [ReponseConnexion.Echec] sinon, la mémoire inchangée : `stockage` si le magasin ne s'écrit
     *   pas, `ReponseInvalide` pour un succès incomplet, le code de l'échange pour tout autre
     *   (`id_token_invalide`, `google_injoignable`, `compte_banni`, `PasDeReseau`…).
     * @throws IllegalArgumentException si [racine] n'est ni en `http://` ni en `https://`.
     */
    fun ouvrir(racine: String, idToken: String): ReponseConnexion = synchronized(verrou) {
        val echange = client(racine).envoyer(Requete("POST", "/v1/auth/google", JSONObject().put("id_token", idToken)))
        if (echange.issue != Issue.Succes) return ReponseConnexion.Echec(code(echange))
        val corps = echange.corps
        val acces = lireAcces(corps)
        val rafraichissement = texte(corps, "refresh_token")
        val compte = corps?.optJSONObject("account")
        val compteId = texte(compte, "id")
        val pseudo = compte?.opt("pseudo")
        val pseudoLisible = pseudo == JSONObject.NULL || pseudo is String
        if (acces == null || rafraichissement == null || compteId == null || !pseudoLisible) {
            return ReponseConnexion.Echec(Issue.ReponseInvalide.name)
        }
        val nouvelle = SessionStockee(racine, rafraichissement)
        try {
            magasin.ecrire(nouvelle)
        } catch (e: Exception) {
            // Le Chiffre ne fixe pas le type de ce qu'il lève (KDoc de Magasin.ecrire).
            return ReponseConnexion.Echec(STOCKAGE)
        }
        session = nouvelle
        retenir(acces)
        ReponseConnexion.Ouverte(acces.jeton, compteId, pseudo as? String)
    }

    /**
     * Le jeton d'accès (points 3 et 4).
     *
     * 1. Sans session : [ReponseJeton.SessionPerdue] si une perte est notée,
     *    [ReponseJeton.AucuneSession] sinon.
     * 2. Le jeton en mémoire, sans requête, si [forcer] est faux et qu'il lui reste plus que son
     *    seuil : 60 s, ou le quart de son `expires_in` si ce quart est plus court.
     * 3. Avant l'échéance du dernier échec : [ReponseJeton.Reseau] de son issue, sans requête, sauf si
     *    [reessayer] l'a levée.
     * 4. Sinon `POST /v1/auth/refresh`, et la table du point 4 :
     *    - un succès qui porte `access_token` et `expires_in` entier positif : le jeton, gardé en
     *      mémoire, l'espacement remis à zéro ; un succès incomplet est un `ReponseInvalide` ;
     *    - 401, ou 403 `compte_banni` : la session perdue, effacée du magasin et de la mémoire, sa
     *      raison notée — celle du serveur si elle est l'une de [RAISONS_DE_PERTE],
     *      `session_inconnue` sinon ;
     *    - 429 : [ReponseJeton.Reseau], l'échéance à `Retry-After`, ou à l'espacement sans lui ;
     *    - 426 : [ReponseJeton.MiseAJourRequise], sans échéance ;
     *    - toute autre issue : [ReponseJeton.Reseau], l'échéance à l'espacement suivant.
     *
     *    Hors la perte, la session est gardée.
     *
     * @param forcer vrai pour rafraîchir même un jeton frais : après le 401 d'une route à jeton.
     * @throws java.io.IOException si le magasin ne lit pas la perte, ou ne l'écrit pas.
     */
    fun jetonAcces(forcer: Boolean): ReponseJeton = synchronized(verrou) {
        val session = session ?: return sansSession()
        val maintenant = horloge()
        acces?.takeIf { !forcer && it.suffit(maintenant) }?.let { return it.jeton }
        attente?.takeIf { maintenant < it.finMs }?.let { return ReponseJeton.Reseau(it.issue) }
        rafraichir(session)
    }

    /**
     * Envoie une requête à jeton d'accès, un lot de positions (points 3 et 4), à la racine de la
     * session. Le jeton de [jetonAcces] se prend sous le verrou, l'échange se fait hors de lui : un
     * envoi lent ne retarde pas les autres méthodes.
     *
     * Obtenir ce jeton peut attendre longtemps — le verrou, un rafraîchissement, avant le premier départ
     * comme avant le rejeu. L'appelant se prononce donc après l'attente, par [corps], juste avant chaque
     * départ. Une fois le corps rendu, la requête est partie : sa connexion peut encore durer, et rien ne
     * la rappelle.
     *
     * Un 401 se rejoue une fois : sous le jeton qu'un autre appel a obtenu entre-temps, sinon sous un
     * jeton forcé. Un second 401 se rend tel quel, la session gardée : seul le rafraîchissement
     * la perd. Si une autre connexion l'a remplacée pendant l'envoi, le 401 se rend sans rejeu : la
     * requête d'un compte ne se rejoue pas sous le jeton d'un autre. Cela ne vaut que du rejeu : un nouvel
     * appel part sous la session du moment, et une connexion qui en remplace une autre ne prévient pas
     * [surFin]. L'appelant arrête lui-même ce qui appartenait au compte précédent.
     *
     * @param corps le corps de la requête, demandé hors du verrou à chaque tentative, une fois le jeton
     *   obtenu : l'heure d'envoi qu'il porte est celle du rejeu. `null` : la requête n'a plus lieu d'être,
     *   et rien ne part, pas même une requête sans corps.
     * @return [ReponseAuthentifiee.Recue], le dernier échange ; [ReponseAuthentifiee.SansJeton] si
     *   aucun jeton n'est disponible, sans envoi — ou sans rejeu, après un 401 ;
     *   [ReponseAuthentifiee.SansObjet] si [corps] a rendu `null`, sans envoi ou sans rejeu de même.
     * @throws java.io.IOException comme [jetonAcces] ; et ce que [ClientHttp.envoyer] laisse passer.
     */
    fun envoyer(methode: String, chemin: String, corps: () -> JSONObject?): ReponseAuthentifiee {
        val (depart, premier) = synchronized(verrou) { session to jetonAcces(forcer = false) }
        if (depart == null || premier !is ReponseJeton.Jeton) return ReponseAuthentifiee.SansJeton(premier)
        fun tenter(jeton: ReponseJeton.Jeton): ReponseAuthentifiee {
            val client = client(depart.racine)
            // En dernier : rien ne s'attend plus entre le corps et le départ.
            val contenu = corps() ?: return ReponseAuthentifiee.SansObjet
            return ReponseAuthentifiee.Recue(client.envoyer(Requete(methode, chemin, contenu, jeton.valeur)))
        }

        val reponse = tenter(premier)
        if (reponse !is ReponseAuthentifiee.Recue || reponse.echange.issue != Issue.NonAuthentifie) return reponse
        val second = synchronized(verrou) {
            if (session != null && session !== depart) return reponse
            jetonAcces(forcer = acces?.jeton?.valeur == premier.valeur)
        }
        return if (second is ReponseJeton.Jeton) tenter(second) else ReponseAuthentifiee.SansJeton(second)
    }

    /**
     * Lève l'attente d'un rafraîchissement échoué : la prochaine demande de jeton part aussitôt, quand
     * le joueur demande à réessayer. N'envoie rien, et l'espacement garde sa progression : un nouvel
     * échec attend le délai suivant. L'attente d'un 429, `Retry-After` ou non, reste : c'est le serveur
     * qui la demande (point 4). Sans session ou sans attente, sans effet.
     */
    fun reessayer(): Unit = synchronized(verrou) {
        if (attente?.issue != Issue.TropDeRequetes) attente = null
    }

    /** Vrai si une session est gardée. Aucune requête, mais l'attente du verrou. */
    fun presente(): Boolean = synchronized(verrou) { session != null }

    /**
     * Se déconnecte (point 3) : [surFin] d'abord, puis `POST /v1/auth/logout` au mieux, s'il y a une
     * session — son issue ne change rien —, puis le magasin effacé, perte notée comprise : une
     * déconnexion voulue n'a rien à apprendre au joueur. Ne lève pour aucune panne réseau. Le magasin
     * s'efface même quand la requête lève.
     *
     * @throws java.io.IOException si le magasin ne s'efface pas.
     * @throws java.net.UnknownServiceException ou [java.io.InterruptedIOException], que
     *   [ClientHttp.envoyer] laisse passer : après l'effacement.
     */
    fun seDeconnecter(): Unit = synchronized(verrou) {
        try {
            session?.let {
                surFin()
                client(it.racine).envoyer(Requete("POST", "/v1/auth/logout", corpsDeRafraichissement(it)))
            }
        } finally {
            oublier { effacer() }
        }
    }

    /**
     * Supprime le compte, `DELETE /v1/compte` (point 3 ; ADR backend-10), avec le jeton de
     * [jetonAcces]. Un 401 se rejoue une fois, sur un jeton forcé. Un compte banni ne se supprime
     * pas depuis l'app : la page web le fait.
     *
     * @return [ReponseSuppression.Fait], le magasin effacé ; [ReponseSuppression.Echec] sinon, la
     *   session gardée, sauf si le rafraîchissement l'a perdue.
     * @throws java.io.IOException si le magasin ne s'efface pas.
     */
    fun supprimerCompte(): ReponseSuppression = synchronized(verrou) { supprimer(forcer = false) }

    // Une tentative ; un premier 401 en appelle une seconde, sur un jeton forcé.
    private fun supprimer(forcer: Boolean): ReponseSuppression {
        val jeton = when (val reponse = jetonAcces(forcer)) {
            is ReponseJeton.Jeton -> reponse
            ReponseJeton.AucuneSession -> return ReponseSuppression.Echec(AUCUNE_SESSION)
            is ReponseJeton.SessionPerdue -> return ReponseSuppression.Echec(reponse.raison)
            is ReponseJeton.Reseau -> return ReponseSuppression.Echec(reponse.issue.name)
            ReponseJeton.MiseAJourRequise -> return ReponseSuppression.Echec(MISE_A_JOUR_REQUISE)
        }
        // Un jeton n'est rendu qu'avec une session.
        val racine = checkNotNull(session).racine
        val echange = client(racine).envoyer(Requete("DELETE", "/v1/compte", jetonAcces = jeton.valeur))
        return when {
            echange.issue == Issue.Succes -> {
                surFin()
                oublier { effacer() }
                ReponseSuppression.Fait
            }
            echange.issue == Issue.NonAuthentifie && !forcer -> supprimer(forcer = true)
            else -> ReponseSuppression.Echec(code(echange))
        }
    }

    private fun sansSession(): ReponseJeton =
        magasin.perte()?.let { ReponseJeton.SessionPerdue(connue(it)) } ?: ReponseJeton.AucuneSession

    // La table du point 4.
    private fun rafraichir(session: SessionStockee): ReponseJeton {
        val echange = client(session.racine).envoyer(Requete("POST", "/v1/auth/refresh", corpsDeRafraichissement(session)))
        if (echange.issue == Issue.Succes) {
            val acces = lireAcces(echange.corps) ?: return attendre(Issue.ReponseInvalide, espacement.suivant())
            retenir(acces)
            return acces.jeton
        }
        return when (echange.issue) {
            Issue.NonAuthentifie, Issue.CompteBanni -> {
                val raison = connue(echange.raison)
                surFin()
                oublier { perdre(raison) }
                ReponseJeton.SessionPerdue(raison)
            }
            Issue.TropDeRequetes -> attendre(echange.issue, echange.delaiSecondes?.let { it * 1_000L } ?: espacement.suivant())
            Issue.MiseAJourRequise -> ReponseJeton.MiseAJourRequise
            else -> attendre(echange.issue, espacement.suivant())
        }
    }

    // Un échec du rafraîchissement : rendu sans requête pendant [delaiMs].
    private fun attendre(issue: Issue, delaiMs: Long): ReponseJeton {
        attente = Attente(horloge() + delaiMs, issue)
        return ReponseJeton.Reseau(issue)
    }

    // Un succès : le jeton en mémoire, plus d'attente, l'espacement à zéro.
    private fun retenir(acces: Acces) {
        this.acces = acces
        attente = null
        espacement.reinitialiser()
    }

    // Le disque d'abord, puis la mémoire : si le magasin lève, la session reste.
    private fun oublier(surLeDisque: Magasin.() -> Unit) {
        magasin.surLeDisque()
        session = null
        acces = null
    }

    // Le jeton d'accès d'un corps de succès : `access_token` non vide, `expires_in` entier positif.
    private fun lireAcces(corps: JSONObject?): Acces? {
        val valeur = texte(corps, "access_token") ?: return null
        val dureeS = (corps?.opt("expires_in") as? Int)?.takeIf { it > 0 } ?: return null
        val dureeMs = dureeS * 1_000L
        val expirationMs = horloge() + dureeMs
        return Acces(ReponseJeton.Jeton(valeur, expirationMs / 1_000), expirationMs, minOf(SEUIL_MAXIMAL_MS, dureeMs / 4))
    }

    // Un jeton d'accès, son échéance et son seuil, en millisecondes de l'horloge.
    private class Acces(val jeton: ReponseJeton.Jeton, private val expirationMs: Long, private val seuilMs: Long) {
        fun suffit(maintenant: Long) = expirationMs - maintenant > seuilMs
    }

    private class Attente(val finMs: Long, val issue: Issue)

    companion object {
        // Les codes que la session rend elle-même ; contrats/pont.json les épingle, groupe codes.
        internal const val STOCKAGE = "stockage"
        internal const val AUCUNE_SESSION = "aucune_session"
        internal const val MISE_A_JOUR_REQUISE = "mise_a_jour_requise"

        private const val SESSION_INCONNUE = "session_inconnue"
        private const val SEUIL_MAXIMAL_MS = 60_000L

        /**
         * Les raisons d'une session perdue (point 7) : les codes du serveur, tels quels, et
         * `stockage`. Les seules qu'une [ReponseJeton.SessionPerdue] porte ; `contrats/pont.json`
         * les épingle, groupe `raisons`.
         */
        val RAISONS_DE_PERTE = setOf("session_remplacee", SESSION_INCONNUE, "session_expiree", "session_fermee", "compte_banni", STOCKAGE)

        // La règle du code d'un échec (KDoc de Session).
        private fun code(echange: Echange) = echange.raison ?: echange.issue.name

        // Une raison hors de RAISONS_DE_PERTE — absente, inconnue, ou d'une autre version, lue
        // dans le magasin — devient session_inconnue.
        private fun connue(raison: String?) = raison?.takeIf { it in RAISONS_DE_PERTE } ?: SESSION_INCONNUE

        // Une chaîne non vide de [objet], ou null.
        private fun texte(objet: JSONObject?, cle: String) = (objet?.opt(cle) as? String)?.takeIf { it.isNotEmpty() }

        private fun corpsDeRafraichissement(session: SessionStockee) = JSONObject().put("refresh_token", session.jetonDeRafraichissement)
    }
}
