package com.arpendo.capture

/**
 * Le guichet de la session, hors d'Android (ADR backend-11, « Décision », point 3) : une demande de
 * `Pont`, décodée en appel de la [Session], et sa réponse codée en [Courrier]. [ServiceCapture] ne
 * fait que passer les `Message` d'Android de l'un à l'autre, et [DemarrageRecu] y passe sa demande du
 * démarrage. Les demandes de la capture ont le leur, [GuichetDeCapture].
 */
object Guichet {

    /**
     * Le code de l'échec d'une demande que `:capture` n'a pas su traiter : une exception de la
     * session — panne du disque, configuration refusée, fil interrompu — ou du moteur, une demande mal
     * formée ou inconnue. `contrats/pont.json` l'épingle, groupe `codes`.
     */
    const val INTERNE = "interne"

    /**
     * Traite [demande] : l'appel de la session qu'elle nomme, puis sa réponse codée. Bloquant, comme
     * la session : sur [Capture.fil] dans l'application.
     *
     * Chaque demande écrit une ligne dans [journal] : les noms de la demande et de la réponse, et
     * seulement la valeur d'[Cle.ISSUE], de [Cle.RAISON] ou de [Cle.CODE], jamais un jeton ni un nonce
     * (`demande_jeton_acces → reseau(PasDeReseau)`). Une exception y ajoute sa classe, jamais son
     * message : `demande_nonce → echec(interne) : java.io.IOException`.
     *
     * @param demande la demande reçue : une [Nature] de demande et ses valeurs, aux types de [Cle].
     * @param session la session du processus, demandée au moment de l'appel : sa création, qui lit
     *   le magasin, peut lever comme ses méthodes.
     * @param journal l'écriture d'une ligne de journal.
     * @return la réponse : celle de la session, codée, et [Nature.FAIT] pour la déconnexion ;
     *   [Nature.ECHEC] de code [INTERNE] pour toute exception, une valeur absente ou d'un autre type,
     *   un `what` inconnu ou celui d'une réponse. Ne lève pour aucune demande ni aucune panne de la
     *   session : toute demande a sa réponse. Seul [journal] pourrait lever.
     */
    fun traiter(demande: Courrier, session: () -> Session, journal: (String) -> Unit): Courrier =
        repondreToujours(demande, journal) { repondre(demande, session) }

    /**
     * Ce que rend [repondre], ou [Nature.ECHEC] de code [INTERNE] pour toute exception, et la ligne de
     * journal de la demande : la règle des deux guichets.
     */
    internal fun repondreToujours(demande: Courrier, journal: (String) -> Unit, repondre: () -> Courrier): Courrier = try {
        repondre().also { journal(resumer(demande, it)) }
    } catch (e: Exception) {
        echec(INTERNE).also { journal("${resumer(demande, it)} : ${e.javaClass.name}") }
    }

    // L'appel de la session que nomme la demande. Une valeur absente ou d'un autre type lève au
    // transtypage, un what qui n'est pas celui d'une demande lève ici : traiter() en fait un échec.
    private fun repondre(demande: Courrier, session: () -> Session): Courrier {
        val valeurs = demande.valeurs
        return when (Nature.de(demande.what)) {
            Nature.DEMANDE_NONCE -> coder(session().demanderNonce(valeurs[Cle.RACINE] as String))
            Nature.DEMANDE_CONNEXION -> coder(session().ouvrir(valeurs[Cle.RACINE] as String, valeurs[Cle.ID_TOKEN] as String))
            Nature.DEMANDE_JETON_ACCES -> coder(session().jetonAcces(valeurs[Cle.FORCER] as Boolean))
            Nature.DEMANDE_DECONNEXION -> {
                session().seDeconnecter()
                Courrier(Nature.FAIT)
            }
            Nature.DEMANDE_SUPPRESSION -> coder(session().supprimerCompte())
            else -> throw IllegalArgumentException("Aucune demande ne porte le what ${demande.what}")
        }
    }

    /** Code une réponse de [Session.demanderNonce]. */
    internal fun coder(reponse: ReponseNonce): Courrier = when (reponse) {
        is ReponseNonce.Nonce -> Courrier(Nature.NONCE, mapOf(Cle.VALEUR to reponse.valeur))
        is ReponseNonce.Echec -> echec(reponse.code)
    }

    /** Code une réponse de [Session.ouvrir] ; un pseudo `null` n'a pas de clé. */
    internal fun coder(reponse: ReponseConnexion): Courrier = when (reponse) {
        is ReponseConnexion.Ouverte -> Courrier(
            Nature.SESSION_OUVERTE,
            buildMap {
                put(Cle.JETON, reponse.jeton.valeur)
                put(Cle.EXP, reponse.jeton.exp)
                put(Cle.COMPTE_ID, reponse.compteId)
                reponse.pseudo?.let { put(Cle.PSEUDO, it) }
            },
        )
        is ReponseConnexion.Echec -> echec(reponse.code)
    }

    /** Code une réponse de [Session.jetonAcces]. */
    internal fun coder(reponse: ReponseJeton): Courrier = when (reponse) {
        is ReponseJeton.Jeton -> Courrier(Nature.JETON, mapOf(Cle.VALEUR to reponse.valeur, Cle.EXP to reponse.exp))
        ReponseJeton.AucuneSession -> Courrier(Nature.AUCUNE_SESSION)
        is ReponseJeton.SessionPerdue -> Courrier(Nature.SESSION_PERDUE, mapOf(Cle.RAISON to reponse.raison))
        is ReponseJeton.Reseau -> Courrier(Nature.RESEAU, mapOf(Cle.ISSUE to reponse.issue.name))
        ReponseJeton.MiseAJourRequise -> Courrier(Nature.MISE_A_JOUR_REQUISE)
    }

    /** Code une réponse de [Session.supprimerCompte]. */
    internal fun coder(reponse: ReponseSuppression): Courrier = when (reponse) {
        ReponseSuppression.Fait -> Courrier(Nature.FAIT)
        is ReponseSuppression.Echec -> echec(reponse.code)
    }

    /**
     * La ligne de journal d'une demande et de sa réponse : leurs noms, et la première valeur de
     * [SANS_SECRET] que porte la réponse, entre parenthèses. Un `what` inconnu s'écrit en chiffres.
     */
    internal fun resumer(demande: Courrier, reponse: Courrier): String {
        val detail = SANS_SECRET.firstNotNullOfOrNull { reponse.valeurs[it] }?.let { "($it)" } ?: ""
        return "${nom(demande)} → ${nom(reponse)}$detail"
    }

    private fun nom(courrier: Courrier) = Nature.de(courrier.what)?.nom ?: courrier.what.toString()

    /** L'échec de code [code]. */
    internal fun echec(code: String) = Courrier(Nature.ECHEC, mapOf(Cle.CODE to code))

    // Les seules valeurs qu'une ligne de journal recopie : aucune n'est un secret.
    private val SANS_SECRET = listOf(Cle.ISSUE, Cle.RAISON, Cle.CODE)
}
