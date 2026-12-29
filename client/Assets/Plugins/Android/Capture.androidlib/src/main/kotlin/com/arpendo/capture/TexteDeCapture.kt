package com.arpendo.capture

/**
 * Le texte nominal de la notification permanente (UX §10.2) : `124 hex · 2 j 04 h restantes`, ou le
 * temps seul tant que le nombre de tuiles est inconnu — jamais 0, une information fausse.
 *
 * Le temps suit le format de UX §7.1, sauf sous 10 min : la notification change une fois par minute au
 * plus (UX §10.2), donc elle garde les minutes au lieu des secondes. Le reste s'arrondit vers le bas,
 * et la dernière minute se dit `1 min`.
 *
 * @param tuiles le nombre de tuiles du joueur, `null` s'il est inconnu.
 * @param resteMs le temps jusqu'à la fin de la partie.
 */
internal fun texteDeCapture(tuiles: Int?, resteMs: Long): String {
    val temps = tempsRestant(resteMs)
    return if (tuiles == null) temps else "${parMilliers(tuiles)} hex · $temps"
}

// Les milliers séparés d'une espace insécable, comme les points du cadre (« 12 400 pts », UX §7.1).
private fun parMilliers(nombre: Int) = nombre.toString().reversed().chunked(3).joinToString("\u00A0").reversed()

private fun tempsRestant(resteMs: Long): String {
    val minutes = maxOf(resteMs / MINUTE_MS, 1)
    val heures = minutes / 60
    val jours = heures / 24
    return when {
        resteMs > 7 * JOUR_MS -> "$jours j restants"
        jours >= 2 -> "$jours j ${deuxChiffres(heures % 24)} h restantes"
        heures >= 2 -> "$heures h restantes"
        heures == 1L -> "1 h ${deuxChiffres(minutes % 60)} restantes"
        minutes == 1L -> "1 min restante"
        else -> "$minutes min restantes"
    }
}

// Sans String.format, qui écrirait les chiffres de la langue du téléphone.
private fun deuxChiffres(nombre: Long) = nombre.toString().padStart(2, '0')

private const val MINUTE_MS = 60_000L
private const val JOUR_MS = 24 * 60 * MINUTE_MS
