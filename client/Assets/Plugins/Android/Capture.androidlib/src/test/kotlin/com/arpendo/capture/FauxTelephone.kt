package com.arpendo.capture

import com.uber.h3core.H3Core
import org.json.JSONObject
import java.io.File
import java.time.Instant

/**
 * Un téléphone simulé, et l'oreille d'Unity : l'horloge n'avance que par [laisserPasser], qui rend au
 * moteur les positions du GPS, les rappels, les réveils et les réponses du serveur à leur heure.
 *
 * @param dossier le disque, qui survit d'un téléphone simulé à l'autre.
 * @param capteur faux pour un téléphone sans capteur de mouvement.
 * @param allumageMs l'heure où l'horloge monotone valait zéro.
 */
internal class FauxTelephone(
    dossier: File,
    journal: (String) -> Unit = {},
    private val capteur: Boolean = true,
    private val allumageMs: Long = 1_798_500_000_000,
    override var maintenantMs: Long = 5_000_000,
) : Appareil, Ecouteur {

    val moteur = Moteur(this, this, TUILES, MagasinDePartie(dossier, journal), journal)

    // ─── L'horloge ────────────────────────────────────────────────────────────────────────────

    /** L'avance de l'heure murale sur la vraie. */
    var avanceMs = 0L
    override val heureMs get() = vraieHeureMs + avanceMs
    val vraieHeureMs get() = allumageMs + maintenantMs

    // ─── Ce que le moteur a demandé ───────────────────────────────────────────────────────────

    /** Chaque réglage du GPS, `null` pour son arrêt. */
    val reglages = mutableListOf<Long?>()
    var positionsDemandees = 0
    var armements = 0
    var rappelMs: Long? = null
    var reveilMs: Long? = null
    var reveils = 0
    val envois = mutableListOf<Lot>()

    /** Les textes affichés, et l'instant de chacun. */
    val affichages = mutableListOf<Pair<Long, String>>()
    var arrets = 0

    // ─── Ce que le monde répond ───────────────────────────────────────────────────────────────

    // Le chemin parcouru vers le nord à un instant, en mètres.
    private var nordM: (Long) -> Double = { 0.0 }

    /** Ce que rend le GPS à un instant ; `null`, il ne voit pas le ciel. */
    var lieu: (Long) -> Position? = { fabriquee(it, nordM(it)) }

    /** La réponse à un lot ; `null`, il reste en vol. */
    var serveur: (Lot) -> ReponseAuthentifiee? = { succes() }

    /** Le téléphone dort : les rappels attendent son éveil, pas les réveils. */
    var enVeille = false

    /** Le système livre les réveils demandés désormais avec ce retard. */
    var retardDuReveilMs = 0L

    /** Ce qu'Unity a entendu, sans les positions, que porte [releves]. */
    val entendus = mutableListOf<String>()
    val releves = mutableListOf<Releve>()

    private var prochainFixMs: Long? = null
    private var arme = false
    private val reponses = ArrayDeque<Pair<Lot, ReponseAuthentifiee>>()

    override fun reglerGps(intervalleMs: Long?) {
        reglages += intervalleMs
        prochainFixMs = intervalleMs?.plus(maintenantMs)
    }

    override fun demanderPosition() {
        positionsDemandees++
    }

    override fun armerMouvement(): Boolean {
        armements++
        arme = capteur
        return capteur
    }

    override fun programmerRappel(instantMs: Long) {
        rappelMs = instantMs
    }

    override fun programmerReveil(instantMs: Long) {
        reveilMs = instantMs + retardDuReveilMs
        reveils++
    }

    override fun envoyer(lot: Lot) {
        check(maintenantMs - lot.premierInstantMs < FENETRE_HORS_LIGNE_MS) { "un point part à plus de 5 min" }
        envois += lot
        serveur(lot)?.let { reponses += lot to it }
    }

    override fun afficher(texte: String) {
        affichages += maintenantMs to texte
    }

    override fun arreter() {
        arrets++
        reglages += null
        prochainFixMs = null
        rappelMs = null
        reveilMs = null
    }

    override fun position(releve: Releve) {
        releves += releve
    }

    override fun lotApplique(lot: Suite.LotApplique) {
        entendus += "lot(${lot.tuiles})"
    }

    override fun lotAbandonne(lot: Suite.LotAbandonne) {
        entendus += "abandon"
    }

    override fun etatReseau(etat: EtatReseau, issue: Issue?) {
        entendus += if (issue == null) "$etat" else "$etat($issue)"
    }

    override fun perte() {
        entendus += "perte"
    }

    override fun captureArretee(raison: RaisonDArret) {
        entendus += "arrêt($raison)"
    }

    /** Le joueur marche vers le nord, depuis là où il est, à pas constant ; le capteur armé le dit. */
    fun marcher(vitesseMps: Double) {
        val departMs = maintenantMs
        val departM = nordM(departMs)
        nordM = { departM + vitesseMps * (it - departMs) / 1_000 }
        lieu = { fabriquee(it, nordM(it)) }
        if (arme) {
            arme = false
            moteur.mouvement()
        }
    }

    /** Le joueur s'arrête où il est. */
    fun sArreter() {
        val ici = nordM(maintenantMs)
        nordM = { ici }
    }

    // ─── Le temps ─────────────────────────────────────────────────────────────────────────────

    /** Rend au moteur les réponses arrivées, puis avance de [dureeMs], chaque échéance à son heure. */
    fun laisserPasser(dureeMs: Long = 0) {
        repondre()
        val finMs = maintenantMs + dureeMs
        var tours = 0
        while (true) {
            val prochainMs = listOfNotNull(rappelMs.takeUnless { enVeille }, reveilMs, prochainFixMs).minOrNull() ?: break
            if (prochainMs > finMs) break
            tours = if (prochainMs > maintenantMs) 0 else tours + 1
            check(tours < 10) { "le moteur boucle sans attendre" }
            maintenantMs = maxOf(maintenantMs, prochainMs)
            echoir()
            repondre()
        }
        maintenantMs = finMs
    }

    private fun echoir() {
        if (rappelMs.takeUnless { enVeille }.estEchu()) {
            rappelMs = null
            moteur.reveiller()
        }
        if (reveilMs.estEchu()) {
            reveilMs = null
            moteur.reveiller()
        }
        if (prochainFixMs.estEchu()) {
            prochainFixMs = maintenantMs + reglages.last()!!
            lieu(maintenantMs)?.let(moteur::position)
        }
    }

    private fun Long?.estEchu() = this != null && this <= maintenantMs

    private fun repondre() {
        while (true) {
            val (lot, reponse) = reponses.removeFirstOrNull() ?: return
            moteur.recevoir(lot, reponse)
        }
    }

    companion object {
        /** Le délai au-delà duquel le serveur écarterait un point (cadrage §10.1). */
        private const val FENETRE_HORS_LIGNE_MS = 300_000L

        private val TUILES = Tuiles(H3Core.newInstance())

        fun succes(tuiles: Int = 1, dateServeurMs: Long? = null) = ReponseAuthentifiee.Recue(
            Echange(Issue.Succes, JSONObject("""{"captures":[],"trop_rapide":false,"tuiles":$tuiles,"score":100}"""), dateServeurMs = dateServeurMs),
        )

        fun panne(issue: Issue = Issue.PasDeReseau) = ReponseAuthentifiee.Recue(Echange(issue))

        fun refus(code: String, issue: Issue = Issue.AutreStatut) = ReponseAuthentifiee.Recue(Echange(issue, raison = code))
    }
}

/** Les instants des points d'un lot, sur l'horloge monotone. */
internal fun Lot.instants(): List<Long> = corps(maintenantMs = 0, heureMs = 0)!!.getJSONArray("points").run {
    List(length()) { Instant.parse(getJSONObject(it).getString("recorded_at")).toEpochMilli() }
}
