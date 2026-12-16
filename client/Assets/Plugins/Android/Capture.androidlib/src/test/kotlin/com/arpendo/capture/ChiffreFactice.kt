package com.arpendo.capture

import javax.crypto.Cipher
import javax.crypto.spec.GCMParameterSpec
import javax.crypto.spec.SecretKeySpec

/**
 * Un [Chiffre] de test : AES-GCM du JDK, sous une clé fixe, le vecteur d'initialisation en tête.
 * Comme celui du Keystore, il lève (`AEADBadTagException`) sur un seul octet changé.
 */
class ChiffreFactice : Chiffre {

    private val cle = SecretKeySpec(ByteArray(TAILLE_CLE), "AES")

    override fun chiffrer(clair: ByteArray): ByteArray {
        val chiffreur = Cipher.getInstance(TRANSFORMATION).apply { init(Cipher.ENCRYPT_MODE, cle) }
        return chiffreur.iv + chiffreur.doFinal(clair)
    }

    override fun dechiffrer(chiffre: ByteArray): ByteArray {
        val dechiffreur = Cipher.getInstance(TRANSFORMATION).apply {
            init(Cipher.DECRYPT_MODE, cle, GCMParameterSpec(BITS_ETIQUETTE, chiffre, 0, TAILLE_IV))
        }
        return dechiffreur.doFinal(chiffre, TAILLE_IV, chiffre.size - TAILLE_IV)
    }

    private companion object {
        const val TRANSFORMATION = "AES/GCM/NoPadding"
        const val TAILLE_CLE = 32
        const val TAILLE_IV = 12
        const val BITS_ETIQUETTE = 128
    }
}
