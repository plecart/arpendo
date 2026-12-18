package com.arpendo.capture

import org.junit.Assert.assertArrayEquals
import org.junit.Assert.assertThrows
import org.junit.Test
import javax.crypto.AEADBadTagException

/** Le chiffre du Keystore d'Android, sur l'appareil : la clé d'alias fixe sert à toute instance. */
class ChiffreKeystoreTest {

    private val clair = "racine et jeton de rafraîchissement".toByteArray(Charsets.UTF_8)

    @Test
    fun ce_qu_une_instance_chiffre_une_autre_le_dechiffre() {
        assertArrayEquals(clair, ChiffreKeystore().dechiffrer(ChiffreKeystore().chiffrer(clair)))
    }

    @Test
    fun un_octet_altere_ne_se_dechiffre_pas() {
        val chiffre = ChiffreKeystore().chiffrer(clair)
        chiffre[chiffre.lastIndex] = (chiffre.last().toInt() xor 1).toByte()

        assertThrows(AEADBadTagException::class.java) { ChiffreKeystore().dechiffrer(chiffre) }
    }
}
