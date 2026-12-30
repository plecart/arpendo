package com.arpendo.capture

/**
 * Ce que le [Moteur] demande au téléphone. Aucune méthode ne le rappelle avant d'avoir rendu la main,
 * ni ne lève.
 */
internal interface Appareil {

    /** L'instant présent sur l'horloge monotone (`elapsedRealtime`), en millisecondes. */
    val maintenantMs: Long

    /** L'heure murale du téléphone, en millisecondes depuis l'epoch. */
    val heureMs: Long

    /** Demande une position tous les [intervalleMs] au GPS, chacune à [Moteur.position] ; `null` l'arrête. */
    fun reglerGps(intervalleMs: Long?)

    /** Demande une seule position, à [Moteur.position], sans changer [reglerGps]. */
    fun demanderPosition()

    /**
     * Arme le capteur de mouvement significatif, pour un seul [Moteur.mouvement]. Déjà armé, il le reste.
     *
     * @return faux si le téléphone n'en a pas.
     */
    fun armerMouvement(): Boolean

    /**
     * Prévoit [Moteur.reveiller] à [instantMs], sur l'horloge monotone, à la place du précédent rappel.
     * Il revient chaque minute au moins : **il ne réveille pas un téléphone en veille**, et tarde alors.
     */
    fun programmerRappel(instantMs: Long)

    /**
     * Prévoit [Moteur.reveiller] à [instantMs], à la place du précédent réveil, **même en veille
     * profonde** : la fin de la partie, ou le GPS à couper faute de position. **Approximatif** : jamais
     * avant l'heure, mais parfois une heure après. Le moteur ne s'y fie donc pas : tout autre appel
     * vérifie la fin aussi.
     */
    fun programmerReveil(instantMs: Long)

    /**
     * Envoie [lot], `POST /v1/positions`, sans attendre : sa réponse va à [Moteur.recevoir], **toujours**,
     * une exception comprise, en [Issue.ServeurInjoignable].
     */
    fun envoyer(lot: Lot)

    /** Affiche [texte] dans la notification permanente, même s'il n'a pas changé : balayée, elle revient. */
    fun afficher(texte: String)

    /** Arrête la capture : GPS, capteur, rappel, réveil, notification et service. */
    fun arreter()
}

/** Ce que le [Moteur] dit à Unity. Aucune méthode ne rappelle le moteur, ni ne lève. */
internal interface Ecouteur {

    /**
     * Un relevé, au premier plan comme en arrière-plan. Immobile, il ne part pas au serveur, sauf en
     * coupure, où il sert d'essai et peut capturer.
     */
    fun position(releve: Releve)

    /** Le serveur a appliqué un lot. */
    fun lotApplique(lot: Suite.LotApplique)

    /** Un lot est abandonné : ses positions n'ont pas compté. */
    fun lotAbandonne(lot: Suite.LotAbandonne)

    /** L'état du réseau, au démarrage puis à chaque changement ; [issue] l'explique, `null` s'il est stable. */
    fun etatReseau(etat: EtatReseau, issue: Issue?)

    /** Des positions ont été perdues : à dire au joueur, puis à rendre à [Moteur.accuserPerte]. */
    fun perte()

    /** La capture s'est arrêtée d'elle-même. */
    fun captureArretee(raison: RaisonDArret)
}

/**
 * Pourquoi la capture s'arrête d'elle-même.
 *
 * @property gardeLaPartie la partie court encore pour le joueur : elle reste sur le disque.
 */
internal enum class RaisonDArret(val gardeLaPartie: Boolean) {
    /** La partie est finie : son heure est passée, ou l'api répond qu'il n'y en a plus. */
    Fin(gardeLaPartie = false),

    /** Plus de session : perdue, ou fermée par le joueur. */
    Session(gardeLaPartie = false),

    /** L'api n'accepte plus cette version de l'app (426). */
    MiseAJour(gardeLaPartie = true),

    /** L'autorisation de localisation a été retirée. */
    Autorisation(gardeLaPartie = true),
}
