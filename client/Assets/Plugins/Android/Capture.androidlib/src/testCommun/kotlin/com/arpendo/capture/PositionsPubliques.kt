package com.arpendo.capture

/** Une position publique de l'essai 3, en degrés WGS84, et l'index de sa tuile écrit par h3-py. */
internal class PositionPublique(val nom: String, val latitude: Double, val longitude: Double, val tuileSelonH3Py: String)

/**
 * Les six positions publiques de l'essai 3 (`51-h3-positions-connues.txt`), et l'index de leur
 * tuile tel que l'écrit h3-py 4.5.1, la liaison Python du cœur C de H3 dont h3-java est la liaison
 * Java, par :
 *
 * ```
 * uv run --no-project --with h3==4.5.1 python -I -c "import h3; [print(h3.latlng_to_cell(la, lo, 10)) for la, lo in [(48.86745, 2.3635), (48.85826, 2.2945), (43.2951, 5.374), (0.0, 0.0), (-16.5, 179.99), (-33.85678, 151.2153)]]"
 * ```
 *
 * Relevé le 13 décembre 2026 : les six index de l'essai.
 */
internal val POSITIONS_PUBLIQUES = listOf(
    PositionPublique("place de la République, Paris", 48.86745, 2.3635, "8a1fb4662b17fff"),
    PositionPublique("tour Eiffel, Paris", 48.85826, 2.2945, "8a1fb46741affff"),
    PositionPublique("Vieux-Port, Marseille", 43.2951, 5.374, "8a3968152af7fff"),
    PositionPublique("équateur et méridien d'origine", 0.0, 0.0, "8a754e64992ffff"),
    PositionPublique("près de l'antiméridien", -16.5, 179.99, "8a9b5dc4608ffff"),
    PositionPublique("Sydney Opera House", -33.85678, 151.2153, "8abe0e35c097fff"),
)

/** Le nom de chaque position publique et l'index de sa tuile écrit par h3-py. */
internal fun tuilesSelonH3Py(): Map<String, String> = POSITIONS_PUBLIQUES.associate { it.nom to it.tuileSelonH3Py }

/**
 * Le nom de chaque position publique et l'index de sa tuile selon [tuiles], écrit comme h3-py :
 * en hexadécimal, sans préfixe. Un index H3 est positif : son bit de poids fort est nul.
 */
internal fun tuilesSelon(tuiles: Tuiles): Map<String, String> =
    POSITIONS_PUBLIQUES.associate { it.nom to tuiles.indexDe(it.latitude, it.longitude).toString(16) }
