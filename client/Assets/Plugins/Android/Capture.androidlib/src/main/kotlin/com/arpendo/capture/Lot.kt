package com.arpendo.capture

import org.json.JSONArray
import org.json.JSONObject
import java.time.Instant
import java.time.format.DateTimeFormatter
import java.time.format.DateTimeFormatterBuilder
import java.util.UUID

/**
 * Un lot de positions, figé : ses points, et l'identifiant qui permet au serveur de ne l'appliquer
 * qu'une fois (`api/README.md`, « Territoire »). Une classe simple : son texte ne porte aucune
 * coordonnée.
 *
 * @param points les positions, de la plus ancienne à la plus récente.
 * @throws IllegalArgumentException si [points] n'en porte pas de 1 à [POINTS_MAX].
 */
class Lot private constructor(private val points: List<Position>, private val id: String) {

    constructor(points: List<Position>) : this(points, UUID.randomUUID().toString())

    init {
        require(points.size in 1..POINTS_MAX) { "Un lot porte de 1 à $POINTS_MAX points" }
    }

    /** L'instant de son point le plus ancien, sur l'horloge monotone. */
    val premierInstantMs: Long get() = points.first().instantMs

    /** L'instant de son point le plus récent, sur l'horloge monotone. */
    val dernierInstantMs: Long get() = points.last().instantMs

    /**
     * Le corps de `POST /v1/positions` pour **cette** tentative, à refaire à chacune : le serveur ne
     * lit que l'écart entre `sent_at` et `recorded_at`, l'âge du point, donc une horloge fausse ne
     * change rien.
     *
     * @param maintenantMs l'instant de la tentative, sur l'horloge monotone.
     * @param heureMs l'heure murale au même moment, en millisecondes depuis l'epoch.
     */
    fun corps(maintenantMs: Long, heureMs: Long): JSONObject = JSONObject()
        .put("id", id)
        .put("sent_at", date(heureMs))
        .put("points", JSONArray(points.map { point(it, heureMs - (maintenantMs - it.instantMs)) }))

    /** Le même lot, du même identifiant, sans ses points jusqu'à [limiteMs] compris ; `null` s'il n'en reste aucun. */
    fun apres(limiteMs: Long): Lot? = points.filter { it.instantMs > limiteMs }.takeIf { it.isNotEmpty() }?.let { Lot(it, id) }

    companion object {
        /** Le nombre de points au plus qu'un lot porte : `MAX_POINTS` de l'api. */
        const val POINTS_MAX = 300

        // Toujours trois décimales, qu'Instant.toString omet quand elles sont nulles.
        private val ISO_8601: DateTimeFormatter = DateTimeFormatterBuilder().appendInstant(3).toFormatter()

        private fun date(heureMs: Long) = ISO_8601.format(Instant.ofEpochMilli(heureMs))

        private fun point(position: Position, heureMs: Long) = JSONObject()
            .put("recorded_at", date(heureMs))
            .put("latitude", position.latitude)
            .put("longitude", position.longitude)
            .put("accuracy", position.margeM.toDouble())
            .put("is_mock", position.simulee)
    }
}
