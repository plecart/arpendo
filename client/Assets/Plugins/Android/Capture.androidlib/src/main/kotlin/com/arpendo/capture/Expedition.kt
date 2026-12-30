package com.arpendo.capture

import org.json.JSONObject

/** L'état du réseau que dit l'interface (cadrage §10.1) ; [Expedition.echec] l'explique. */
internal enum class EtatReseau {
    /** Aucun échec constaté : un silence ou un 429 n'en est pas un. */
    Stable,

    /** Un échec constaté : la file s'empile encore. */
    Instable,

    /** Un échec constaté et une position de 5 min : la file est vidée et ne s'empile plus. */
    Coupe,
}

/** Ce que la réponse à un lot entraîne. Des classes simples : leur texte ne porte aucune tuile. */
internal sealed interface Suite {
    /**
     * Le serveur a appliqué le lot.
     *
     * @property dernierInstantMs l'instant du dernier point que la réponse couvre, sur l'horloge monotone.
     * @property corps la réponse du serveur, pour Unity.
     * @property tuiles le nombre de tuiles du joueur après le lot.
     */
    class LotApplique(val dernierInstantMs: Long, val corps: JSONObject, val tuiles: Int) : Suite

    /** L'api refuse ce lot, abandonné : aucun point jusqu'à [dernierInstantMs] n'a compté. */
    class LotAbandonne(val dernierInstantMs: Long) : Suite

    /** Plus de partie active. La file est vidée, sans perte à dire (issue #228, décision 3). */
    object PartieFinie : Suite

    /** Plus de session. La file est vidée. */
    object SessionFinie : Suite

    /** Cette version n'est plus acceptée. La file est vidée, la perte à dire gardée avec la partie. */
    object MiseAJourRequise : Suite

    /** Rien à faire que redemander un lot au [Expedition.rappelMs]. */
    object Rien : Suite
}

/**
 * La file des positions d'une partie, ses lots et l'état du réseau (cadrage §10 ; issue #228,
 * décisions 3 à 9). Tout tient en mémoire : aucune position ne s'écrit sur le téléphone.
 *
 * Elle n'envoie rien et n'a pas d'horloge : l'appelant passe à chaque appel l'instant de l'horloge
 * monotone. Il [ajouter] chaque relevé, demande [prendreLot], l'envoie ailleurs, rend sa réponse à
 * [recevoir], et redemande un lot à [rappelMs]. Un seul lot en vol à la fois.
 *
 * **Un lot reste le même jusqu'à sa réponse** : un réessai garde son identifiant et ses points, et les
 * positions neuves attendent derrière lui.
 *
 * **La coupure** se compte depuis la plus ancienne position non envoyée, une fois un échec constaté :
 * à [Lot.FENETRE_HORS_LIGNE_MS], tout est purgé et une perte reste à dire. Ensuite, seul le dernier
 * relevé, même immobile, sert d'essai ; le premier que l'api traite rétablit le réseau. Sans échec
 * constaté — téléphone resté en veille —, les points de cet âge s'écartent sans rien dire au joueur.
 *
 * **Le débit** : deux lots neufs partent à [GROUPEMENT_COURT_MS] au moins l'un de l'autre, soit 20 par
 * minute pour les 30 que l'api accepte, sauf la suite d'une file de plus de [Lot.POINTS_MAX] points et
 * les essais d'une coupure, que l'[Espacement] retient.
 *
 * Pas de verrou : l'appelant sérialise.
 *
 * @param perteADire une perte que la capture précédente de cette partie n'a pas pu dire au joueur.
 * @param journal reçoit une ligne, sans position, quand un lot est abandonné ou des points écartés.
 */
internal class Expedition(perteADire: Boolean = false, private val journal: (String) -> Unit) {

    /**
     * L'app est-elle au premier plan ? Au retour, la file part aussitôt, ou [GROUPEMENT_COURT_MS] après
     * le dernier lot.
     */
    var premierPlan = false

    /**
     * La fin de la partie, sur l'horloge monotone ; aucune tant qu'on ne la pose pas. Corrigée, elle
     * s'applique aussi au lot déjà pris : avancée, il ne part plus après elle ; repoussée, il part encore.
     */
    var finInstantMs = Long.MAX_VALUE
        set(instantMs) {
            field = instantMs
            lot?.finInstantMs = instantMs
        }

    /** L'état du réseau, à jour du dernier appel. */
    val etat: EtatReseau
        get() = when {
            echec == null -> EtatReseau.Stable
            coupe -> EtatReseau.Coupe
            else -> EtatReseau.Instable
        }

    /** L'issue du dernier échec constaté : réseau ou serveur (cadrage §10.3) ; `null` à l'état stable. */
    var echec: Issue? = null
        private set

    /** Une coupure a purgé des positions, et le joueur ne le sait pas encore. Une fois par épisode. */
    var perteADire = perteADire
        private set

    /**
     * L'instant où redemander un lot, passé s'il y en a déjà un à prendre ; `null` s'il n'y a rien à
     * attendre : file vide, ou lot en vol. À relire après chaque appel.
     */
    val rappelMs: Long?
        get() {
            val ancienMs = plusAncienMs()
            return when {
                enVol || ancienMs == null -> null
                etat == EtatReseau.Instable -> minOf(departMs(), ancienMs + Lot.FENETRE_HORS_LIGNE_MS)
                else -> departMs()
            }
        }

    // Les positions qui ne sont dans aucun lot, de la plus ancienne à la plus récente.
    private val file = mutableListOf<Position>()

    // Le lot figé, en vol ou à réessayer.
    private var lot: Lot? = null
    private var enVol = false

    private var coupe = false
    private var immobile = false

    // Le départ du dernier lot neuf ; null quand le suivant n'a pas à attendre de groupement.
    private var dernierLotMs: Long? = null

    // Avant ces instants, rien ne part : l'espacement d'un échec, et le Retry-After d'un 429.
    private val espacement = Espacement()
    private var repriseMs = 0L
    private var retryAfterMs = 0L

    /**
     * Ajoute un relevé, postérieur aux précédents. Immobile, il n'entre pas dans la file, et ce qui y
     * reste part sans attendre le groupement long. En coupure, il remplace le précédent, même immobile.
     */
    fun ajouter(releve: Releve, maintenantMs: Long) {
        perimer(maintenantMs)
        immobile = releve.immobile
        if (coupe) {
            file.clear()
            if (!enVol) lot = null
        }
        if (coupe || !immobile) file += releve.position
    }

    /**
     * Le lot à envoyer maintenant, alors en vol jusqu'à [recevoir] ; `null` s'il n'y en a pas, et
     * [rappelMs] dit quand redemander. Son [Lot.corps] se refait à chaque tentative, et dit si le lot a
     * encore lieu de partir.
     */
    fun prendreLot(maintenantMs: Long): Lot? {
        perimer(maintenantMs)
        if (enVol || plusAncienMs() == null || maintenantMs < departMs()) return null
        enVol = true
        return (lot ?: figer(maintenantMs)).also {
            it.finInstantMs = finInstantMs
            lot = it
        }
    }

    /**
     * Rend la réponse à [envoye], et ce qu'elle entraîne. Toute tentative se rend, même celle qui a levé
     * — en [Issue.ServeurInjoignable] : sans réponse, le lot reste en vol et plus rien ne part. La
     * réponse d'un lot qui n'est plus en vol est sans effet.
     */
    fun recevoir(envoye: Lot, reponse: ReponseAuthentifiee, maintenantMs: Long): Suite {
        if (!enVol || envoye !== lot) return Suite.Rien
        enVol = false
        val suite = when (reponse) {
            is ReponseAuthentifiee.Recue -> conclure(envoye, reponse.echange, maintenantMs)
            is ReponseAuthentifiee.SansJeton -> when (val jeton = reponse.reponse) {
                is ReponseJeton.Jeton -> error("un jeton n'est pas un refus")
                ReponseJeton.AucuneSession, is ReponseJeton.SessionPerdue -> finir(Suite.SessionFinie)
                // Sans jeton, l'issue du rafraîchissement vaut celle du lot.
                is ReponseJeton.Reseau -> conclure(envoye, Echange(jeton.issue), maintenantMs)
                ReponseJeton.MiseAJourRequise -> conclure(envoye, Echange(Issue.MiseAJourRequise), maintenantMs)
            }
            // Pas parti, ou pas rejoué après un 401 : il ne dit rien du réseau. Trop vieux, la péremption
            // qui suit en décide ; sinon, la fin a été repoussée entre-temps, et il se reprend.
            ReponseAuthentifiee.SansObjet -> garder()
        }
        perimer(maintenantMs)
        return suite
    }

    /** « Réessayer » : l'espacement ne retient plus le prochain lot. Un `Retry-After`, si. */
    fun reessayer() {
        repriseMs = 0
    }

    /** Le joueur sait que des positions ont été perdues. */
    fun accuserPerte() {
        perteADire = false
    }

    /**
     * La fin — départ, déconnexion, fin de partie, une autre à sa place : tout s'oublie. Un lot en vol
     * s'annule s'il n'est pas encore parti, et sa réponse sera sans effet.
     */
    fun vider() {
        retablir()
        purger()
        perteADire = false
        dernierLotMs = null
        repriseMs = 0
        retryAfterMs = 0
    }

    // La table des réponses (issue #228, décisions 3, 6 et 7). L'api signe ses refus d'un code : sans
    // lui, un 4xx vient d'ailleurs — un portail captif — et vaut une panne.
    private fun conclure(lot: Lot, echange: Echange, maintenantMs: Long): Suite = when (echange.issue) {
        Issue.Succes -> {
            val tuiles = echange.corps?.opt("tuiles") as? Int
            if (tuiles == null) {
                echouer(Issue.ReponseInvalide, maintenantMs)
            } else {
                acquitter()
                Suite.LotApplique(lot.dernierInstantMs, echange.corps, tuiles)
            }
        }
        Issue.Interdit, Issue.AutreStatut -> when (echange.raison) {
            null -> echouer(echange.issue, maintenantMs)
            AUCUNE_PARTIE_ACTIVE -> finir(Suite.PartieFinie)
            else -> {
                acquitter()
                journal("lot abandonné : ${echange.raison}")
                Suite.LotAbandonne(lot.dernierInstantMs)
            }
        }
        Issue.TropDeRequetes -> patienter(echange.delaiSecondes, maintenantMs)
        Issue.MiseAJourRequise -> {
            retablir()
            purger()
            Suite.MiseAJourRequise
        }
        Issue.ReponseInvalide, Issue.NonAuthentifie, Issue.CompteBanni, Issue.ErreurServeur,
        Issue.DelaiDepasse, Issue.PasDeReseau, Issue.ServeurInjoignable,
        -> echouer(echange.issue, maintenantMs)
    }

    // L'api a traité le lot, appliqué ou refusé : le réseau est rétabli. Un relevé immobile arrivé
    // derrière un essai n'a plus à partir.
    private fun acquitter() {
        lot = null
        if (coupe && immobile) file.clear()
        retablir()
    }

    private fun echouer(issue: Issue, maintenantMs: Long): Suite {
        echec = issue
        return espacer(maintenantMs)
    }

    // Un Retry-After nul vaut une absence : il ferait boucler sans attente.
    private fun patienter(delaiSecondes: Int?, maintenantMs: Long): Suite {
        if (delaiSecondes == null || delaiSecondes == 0) return espacer(maintenantMs)
        retryAfterMs = maintenantMs + delaiSecondes * 1_000L
        return garder()
    }

    private fun espacer(maintenantMs: Long): Suite {
        repriseMs = maintenantMs + espacement.suivant()
        return garder()
    }

    // Le lot se réessaiera, sauf en coupure si un relevé plus récent l'attendait : il le remplace.
    private fun garder(): Suite {
        if (coupe && file.isNotEmpty()) lot = null
        return Suite.Rien
    }

    private fun finir(suite: Suite): Suite {
        vider()
        return suite
    }

    private fun retablir() {
        echec = null
        coupe = false
        espacement.reinitialiser()
    }

    private fun purger() {
        file.clear()
        lot?.annuler()
        lot = null
        enVol = false
    }

    // Avant tout départ, ce qui a atteint 5 min : la coupure si un échec est constaté, sinon une ligne
    // de journal. Un lot en vol attend sa réponse.
    private fun perimer(maintenantMs: Long) {
        val limiteMs = maintenantMs - Lot.FENETRE_HORS_LIGNE_MS
        val ancienMs = plusAncienMs()
        if (enVol || ancienMs == null || ancienMs > limiteMs) return
        if (etat == EtatReseau.Instable) {
            purger()
            coupe = true
            perteADire = true
        } else {
            // Un lot figé n'a reçu ici que des 429, qui n'appliquent rien, ou n'est pas parti : l'alléger ne
            // perd aucune réponse. En coupure, il ne porte qu'un point : il disparaît.
            lot = lot?.apres(limiteMs)
            file.removeAll { it.instantMs <= limiteMs }
            journal("positions de plus de 5 min écartées")
        }
    }

    private fun plusAncienMs(): Long? = lot?.premierInstantMs ?: file.firstOrNull()?.instantMs

    private fun departMs() = maxOf(repriseMs, retryAfterMs, if (lot == null && !coupe) groupementMs() else 0)

    // La fin du groupement : court au premier plan, et pour ce qui reste quand le joueur s'arrête.
    private fun groupementMs(): Long =
        dernierLotMs?.plus(if (premierPlan || immobile) GROUPEMENT_COURT_MS else GROUPEMENT_LONG_MS) ?: 0

    private fun figer(maintenantMs: Long): Lot {
        val tete = file.take(Lot.POINTS_MAX)
        file.subList(0, tete.size).clear()
        dernierLotMs = if (file.isEmpty()) maintenantMs else null
        return Lot(tete)
    }

    private companion object {
        /** Un lot toutes les 3 s environ au premier plan (issue #228, décision 4). */
        const val GROUPEMENT_COURT_MS = 3_000L

        /** Un lot par minute au plus en arrière-plan (issue #228, décision 4). */
        const val GROUPEMENT_LONG_MS = 60_000L

        /** Le code du 409 de `POST /v1/positions` (`api/README.md`, « Territoire »). */
        const val AUCUNE_PARTIE_ACTIVE = "aucune_partie_active"
    }
}
