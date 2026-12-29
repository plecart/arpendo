package com.arpendo.capture

/**
 * Le moteur de la capture app fermée (issue #228) : il assemble le [Releveur], l'[Expedition], le
 * [PiloteGps] et la [PartieGardee], une partie à la fois. Une instance par processus : elle garde l'heure
 * du serveur et le premier plan d'une partie à l'autre.
 *
 * Tout lui vient par ses méthodes et repart par [Appareil] et [Ecouteur] : il n'a ni fil, ni horloge
 * propre, ni rien d'Android. **Un seul fil l'appelle.** Sans capture en cours, une position, un
 * mouvement, un rappel ou une réponse en retard sont sans effet.
 *
 * **La fin passe avant tout** : chaque appel la vérifie d'abord. Passée, la capture s'arrête, sa file
 * disparaît, sa partie s'efface du disque et l'[Ecouteur] l'apprend une fois. Elle se lit à l'heure du
 * serveur, l'en-tête `Date` de la dernière réponse signée de l'api posé sur l'horloge monotone ; avant
 * toute réponse, à celle du téléphone (décision 12). Un lot déjà pris suit : à la fin, à l'arrêt ou au
 * remplacement de la partie, il ne part plus s'il attend encore la session ; une requête déjà partie
 * n'est pas rappelée.
 *
 * Aucun texte ne porte une position ni une tuile.
 *
 * @param journal reçoit une ligne quand un lot est abandonné, des points écartés ou le disque en panne.
 */
internal class Moteur(
    private val appareil: Appareil,
    private val ecouteur: Ecouteur,
    private val tuiles: Tuiles,
    private val magasin: MagasinDePartie,
    private val journal: (String) -> Unit,
) {
    private var enCours: EnCours? = null
    private var auPremierPlan = false

    // L'heure du serveur moins l'instant monotone ; null avant la première réponse de l'api.
    private var decalageMs: Long? = null

    /** L'heure la mieux connue, en millisecondes depuis l'epoch : celle du serveur, sinon du téléphone. */
    val heureMs: Long get() = decalageMs?.plus(appareil.maintenantMs) ?: appareil.heureMs

    /**
     * Démarre la capture de la partie [id], ou la reprend : le nombre de tuiles et la perte à dire
     * gardés sur le disque reviennent. Déjà en cours, seul [finMs] s'applique ; une autre partie en
     * cours laisse la place, sa file oubliée. Une partie déjà finie s'arrête aussitôt.
     *
     * @param finMs sa fin, `ends_at`, en millisecondes depuis l'epoch.
     */
    fun demarrer(id: String, finMs: Long) {
        if (enCours?.partie?.id != id) oublierLaCapture()
        val capture = enCours ?: EnCours(id, finMs)
        // Avant la vérification de la fin, qui la lit.
        capture.partie = capture.partie.copy(finMs = finMs)
        enCours = capture
        agir { }
    }

    /**
     * Arrête la capture et l'oublie sur le disque, même si aucune n'est en cours : une partie gardée
     * ne repart plus.
     *
     * @param raison dite à l'[Ecouteur] si une capture était en cours, et qui peut garder la partie ;
     *   `null` pour un arrêt que le joueur a demandé, départ définitif compris.
     */
    fun arreter(raison: RaisonDArret? = null) {
        if (raison?.gardeLaPartie != true) magasin.effacer()
        if (enCours == null) return
        oublierLaCapture()
        appareil.arreter()
        raison?.let(ecouteur::captureArretee)
    }

    /** Une position brute du GPS. */
    fun position(brute: Position) = agir {
        releveur.relever(brute)?.let {
            gps.noter(it)
            expedition.ajouter(it, appareil.maintenantMs)
            ecouteur.position(it)
        }
    }

    /** Le capteur de mouvement a parlé. */
    fun mouvement() = agir {
        releveur.reveiller()
        gps.bouger()
    }

    /** L'heure d'un rappel ou d'un réveil est venue. Un appel de trop est sans effet. */
    fun reveiller() = agir { }

    /** La réponse à [lot], que [Appareil.envoyer] doit à chaque envoi. */
    fun recevoir(lot: Lot, reponse: ReponseAuthentifiee) {
        if (reponse is ReponseAuthentifiee.Recue) dater(reponse.echange)
        agir {
            when (val suite = expedition.recevoir(lot, reponse, appareil.maintenantMs)) {
                is Suite.LotApplique -> {
                    partie = partie.copy(tuiles = suite.tuiles)
                    ecouteur.lotApplique(suite)
                }
                is Suite.LotAbandonne -> ecouteur.lotAbandonne(suite)
                Suite.PartieFinie -> arreter(RaisonDArret.Fin)
                Suite.SessionFinie -> arreter(RaisonDArret.Session)
                Suite.MiseAJourRequise -> arreter(RaisonDArret.MiseAJour)
                Suite.Rien -> Unit
            }
        }
    }

    /** L'app passe au premier plan, ou le quitte. Sans liaison avec Unity, elle n'y est pas. */
    fun premierPlan(oui: Boolean) {
        auPremierPlan = oui
        agir {
            expedition.premierPlan = oui
            gps.changerDePlan(oui)
        }
    }

    /**
     * Le réseau est revenu, ou le joueur demande à réessayer : le lot retenu part aussitôt. Après une
     * coupure, si le GPS dort, une position unique est demandée pour capturer la tuile courante.
     *
     * L'appelant lève **d'abord** l'attente du jeton, [Session.reessayer], sur le fil des envois : sans
     * quoi le lot reviendrait sans être parti.
     */
    fun reessayer() {
        agir { expedition.reessayer() }
        // Après l'envoi : c'est lui qui constate une coupure passée pendant la veille du téléphone.
        enCours?.run { if (expedition.etat == EtatReseau.Coupe && gps.dort) appareil.demanderPosition() }
    }

    /** Unity a dit la perte au joueur : elle s'oublie, sur le disque aussi, capture en cours ou non. */
    fun accuserPerte() {
        if (enCours == null) magasin.lire()?.let { magasin.ecrire(it.copy(perteADire = false)) }
        agir { expedition.accuserPerte() }
    }

    /** Unity se relie : l'état du réseau et la perte à dire lui sont redits. */
    fun redire() = agir { oublierCeQuiEstDit() }

    // L'api signe ses réponses, d'un corps lisible ou d'un code : l'heure d'une autre — un portail
    // captif — finirait la partie à tort.
    private fun dater(echange: Echange) {
        if (echange.issue != Issue.Succes && echange.raison == null) return
        echange.dateServeurMs?.let { decalageMs = it - appareil.maintenantMs }
    }

    private fun oublierLaCapture() {
        enCours?.expedition?.vider()
        enCours = null
    }

    /** Tout appel passe ici : la fin d'abord, puis [geste], puis ce qu'il entraîne. */
    private fun agir(geste: EnCours.() -> Unit) {
        val capture = enCours ?: return
        if (capture.partie.finie(heureMs)) return arreter(RaisonDArret.Fin)
        capture.geste()
        if (capture === enCours) capture.avancer()
    }

    /** La capture d'une partie, de son démarrage à son arrêt. */
    private inner class EnCours(id: String, finMs: Long) {

        // Ce que porte le disque, pour n'écrire qu'un changement.
        private var gardee = magasin.lire()?.takeIf { it.id == id }
        var partie = gardee ?: PartieGardee(id, finMs)

        val releveur = Releveur(tuiles)
        val expedition = Expedition(partie.perteADire, journal).also { it.premierPlan = auPremierPlan }
        val gps = PiloteGps(appareil, auPremierPlan)

        // Ce que l'écouteur sait déjà.
        private var etatDit: Pair<EtatReseau, Issue?>? = null
        private var perteDite = false

        private var affichageMs: Long? = null
        private var reveilMs: Long? = null

        // La fin sur l'horloge monotone, à l'heure la mieux connue.
        private val finInstantMs get() = appareil.maintenantMs + (partie.finMs - heureMs)

        fun oublierCeQuiEstDit() {
            etatDit = null
            perteDite = false
        }

        fun avancer() {
            gps.regler()
            expedition.finInstantMs = finInstantMs
            expedition.prendreLot(appareil.maintenantMs)?.let(appareil::envoyer)
            garder()
            dire()
            val prochainAffichageMs = afficher()
            appareil.programmerRappel(minOf(prochainAffichageMs, expedition.rappelMs ?: Long.MAX_VALUE))
            programmerReveil()
        }

        // Une écriture manquée ne se retente qu'au changement suivant.
        private fun garder() {
            partie = partie.copy(perteADire = expedition.perteADire)
            if (partie != gardee) magasin.ecrire(partie)
            gardee = partie
        }

        private fun dire() {
            val etat = expedition.etat to expedition.echec
            if (etat != etatDit) ecouteur.etatReseau(etat.first, etat.second)
            etatDit = etat
            if (expedition.perteADire && !perteDite) ecouteur.perte()
            perteDite = expedition.perteADire
        }

        /** Rend l'instant du prochain affichage. */
        private fun afficher(): Long {
            val maintenantMs = appareil.maintenantMs
            affichageMs?.plus(AFFICHAGE_MS)?.let { if (maintenantMs < it) return it }
            appareil.afficher(texteDeCapture(partie.tuiles, partie.finMs - heureMs))
            affichageMs = maintenantMs
            return maintenantMs + AFFICHAGE_MS
        }

        // Un réveil trop tôt ne coûte qu'un appel : il ne se redemande qu'avancé, ou passé.
        private fun programmerReveil() {
            val maintenantMs = appareil.maintenantMs
            val vouluMs = minOf(finInstantMs, gps.silenceMs ?: Long.MAX_VALUE)
            val prevuMs = reveilMs
            if (prevuMs != null && prevuMs in (maintenantMs + 1)..vouluMs) return
            appareil.programmerReveil(vouluMs)
            reveilMs = vouluMs
        }
    }

    private companion object {
        /** La notification change une fois par minute au plus (UX §10.2). */
        const val AFFICHAGE_MS = 60_000L
    }
}
