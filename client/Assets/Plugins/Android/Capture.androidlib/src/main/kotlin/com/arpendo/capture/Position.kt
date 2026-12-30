package com.arpendo.capture

import kotlin.math.asin
import kotlin.math.cos
import kotlin.math.pow
import kotlin.math.sin
import kotlin.math.sqrt

/**
 * Une position, brute ou filtrée. Une classe simple, pas un `data class` : son texte (`toString`) ne
 * porte aucune coordonnée.
 *
 * @property latitude en degrés WGS84.
 * @property longitude en degrés WGS84.
 * @property margeM la marge d'erreur d'Android, `Location.getAccuracy()`, en mètres ; le filtre ne la
 *   change jamais.
 * @property instantMs l'instant du fix sur l'horloge monotone (`elapsedRealtime`), en millisecondes.
 * @property simulee le drapeau `isMock` d'Android (cadrage §13.2).
 */
internal class Position(
    val latitude: Double,
    val longitude: Double,
    val margeM: Float,
    val instantMs: Long,
    val simulee: Boolean,
) {
    /**
     * Des coordonnées dans leurs bornes, et une marge finie et positive. Le serveur refuse le lot
     * entier (422) pour une seule position hors de ses bornes. Il accepterait une marge nulle, mais aucun
     * GPS n'est exact : elle vaut une marge absente.
     */
    val exploitable: Boolean
        get() = latitude in -90.0..90.0 && longitude in -180.0..180.0 && margeM > 0 && margeM.isFinite()
}

/**
 * La seule forme d'une position qui sort vers la file, Unity et le serveur ; [Releveur] la construit.
 * Une classe simple : son texte ne porte ni coordonnée ni tuile.
 *
 * @property position la position filtrée.
 * @property tuile l'index H3 de la tuile de [position].
 * @property immobile le joueur n'a pas bougé : le relevé ne part pas au serveur (cadrage §9.1), sauf en
 *   coupure, où il sert d'essai ([Expedition]).
 */
internal class Releve(val position: Position, val tuile: Long, val immobile: Boolean)

/** La distance entre [a] et [b] sur la sphère, en mètres (haversine). */
internal fun distanceM(a: Position, b: Position): Double {
    val latitudeA = Math.toRadians(a.latitude)
    val latitudeB = Math.toRadians(b.latitude)
    val demiEcartLongitude = Math.toRadians(b.longitude - a.longitude) / 2
    val haversine = sin((latitudeB - latitudeA) / 2).pow(2) +
        cos(latitudeA) * cos(latitudeB) * sin(demiEcartLongitude).pow(2)
    return 2 * RAYON_TERRE_M * asin(sqrt(haversine))
}

/** Le rayon de la Terre que prend H3 (h3-py 4.5.1, relevé le 29 décembre 2026), en mètres. */
private const val RAYON_TERRE_M = 6_371_007.180918475
