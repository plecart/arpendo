package com.arpendo.capture

import android.os.Bundle
import android.os.Parcel
import org.junit.Assert.assertEquals
import org.junit.Test

/** Les valeurs du relais, d'un processus à l'autre : à travers un vrai `Parcel`. */
class ValeursDuRelaisTest {

    private fun allerRetour(envoye: Bundle): Bundle {
        val colis = Parcel.obtain()
        try {
            colis.writeBundle(envoye)
            colis.setDataPosition(0)
            return checkNotNull(colis.readBundle(javaClass.classLoader))
        } finally {
            colis.recycle()
        }
    }

    @Test
    fun chaque_type_du_relais_revient_tel_quel_un_double_au_bit_pres() {
        val valeurs = mapOf(
            Cle.LATITUDE to 48.85837009999999,
            Cle.LONGITUDE to -0.1,
            Cle.MARGE to 12.3f.toDouble(),
            Cle.INSTANT to Long.MAX_VALUE,
            Cle.TUILE to "8a1fb46622dffff",
            Cle.IMMOBILE to true,
        )

        assertEquals(valeurs, valeurs(allerRetour(bundle(valeurs))))
    }
}
