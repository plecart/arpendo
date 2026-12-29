package com.arpendo.capture

import com.uber.h3core.H3Core
import kotlin.math.PI
import kotlin.math.cos

/** Les tuiles, par la bibliothèque que h3-java tire de son jar. */
internal val TUILES = Tuiles(H3Core.newInstance())

/** Le départ des positions fabriquées : la première position publique, à la latitude de Paris. */
internal val PARIS = POSITIONS_PUBLIQUES.first()

/** 25 km/h, le plafond de vitesse (cadrage §4.3), en mètres par seconde. */
internal const val VITESSE_DU_PLAFOND_MPS = 25 / 3.6

/** Un degré de latitude, en mètres, sur la sphère de H3. */
private const val METRES_PAR_DEGRE = 6_371_007.18 * PI / 180

/** Une position fabriquée, à [nordM] et [estM] mètres de [origine], sur un plan : juste à cette échelle. */
internal fun fabriquee(
    instantMs: Long,
    nordM: Double = 0.0,
    estM: Double = 0.0,
    margeM: Float = 10f,
    simulee: Boolean = false,
    origine: PositionPublique = PARIS,
) = Position(
    latitude = origine.latitude + nordM / METRES_PAR_DEGRE,
    longitude = origine.longitude + estM / (METRES_PAR_DEGRE * cos(Math.toRadians(origine.latitude))),
    margeM = margeM,
    instantMs = instantMs,
    simulee = simulee,
)

/** Tout ce que porte une position, pour comparer deux positions : [Position] n'a pas d'égalité. */
internal fun Position.valeurs(): List<Any> = listOf(latitude, longitude, margeM, instantMs, simulee)
