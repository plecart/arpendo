package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test
import java.util.Locale

/** Le texte de la notification permanente, aux bornes de chaque format (UX §7.1 et §10.2). */
class TexteDeCaptureTest {

    @Test
    fun le_temps_restant_change_de_format_aux_bornes_de_la_specification() {
        val cas = listOf(
            31 * JOUR to "31 j restants",
            27 * JOUR + 5 * HEURE to "27 j restants",
            7 * JOUR + 1 to "7 j restants",
            7 * JOUR to "7 j 00 h restantes",
            7 * JOUR - 1 to "6 j 23 h restantes",
            2 * JOUR + 4 * HEURE to "2 j 04 h restantes",
            2 * JOUR to "2 j 00 h restantes",
            2 * JOUR - 1 to "47 h restantes",
            18 * HEURE to "18 h restantes",
            2 * HEURE to "2 h restantes",
            2 * HEURE - 1 to "1 h 59 restantes",
            HEURE + 12 * MINUTE to "1 h 12 restantes",
            HEURE + 5 * MINUTE to "1 h 05 restantes",
            HEURE to "1 h 00 restantes",
            HEURE - 1 to "59 min restantes",
            47 * MINUTE to "47 min restantes",
            10 * MINUTE to "10 min restantes",
            10 * MINUTE - 1 to "9 min restantes",
            2 * MINUTE to "2 min restantes",
            2 * MINUTE - 1 to "1 min restante",
            1L to "1 min restante",
        )
        for ((resteMs, attendu) in cas) assertEquals("à $resteMs ms", attendu, texteDeCapture(tuiles = null, resteMs))
    }

    @Test
    fun le_nombre_de_tuiles_precede_le_temps_quand_il_est_connu() {
        val resteMs = 2 * JOUR + 4 * HEURE

        assertEquals("124 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 124, resteMs))
        assertEquals("0 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 0, resteMs))
        assertEquals("999 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 999, resteMs))
        assertEquals("1\u00A0240 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 1_240, resteMs))
        assertEquals("1\u00A0234\u00A0567 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 1_234_567, resteMs))
        assertEquals("inconnu, jamais 0", "2 j 04 h restantes", texteDeCapture(tuiles = null, resteMs))
    }

    @Test
    fun les_chiffres_ne_suivent_pas_la_langue_du_telephone() {
        val langue = Locale.getDefault()
        try {
            Locale.setDefault(Locale.forLanguageTag("ar-EG-u-nu-arab"))
            assertEquals("124 hex · 2 j 04 h restantes", texteDeCapture(tuiles = 124, 2 * JOUR + 4 * HEURE))
        } finally {
            Locale.setDefault(langue)
        }
    }

    private companion object {
        const val MINUTE = 60_000L
        const val HEURE = 60 * MINUTE
        const val JOUR = 24 * HEURE
    }
}
