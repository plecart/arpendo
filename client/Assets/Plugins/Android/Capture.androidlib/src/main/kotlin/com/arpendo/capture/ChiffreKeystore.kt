package com.arpendo.capture

import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyProperties
import java.security.KeyStore
import javax.crypto.Cipher
import javax.crypto.KeyGenerator
import javax.crypto.SecretKey
import javax.crypto.spec.GCMParameterSpec

/**
 * Le [Chiffre] de l'application : AES-256-GCM, par une clé d'`AndroidKeyStore` d'alias fixe, créée
 * au premier usage si elle manque (ADR backend-11, « Décision », point 5).
 *
 * La clé ne demande ni l'authentification de l'utilisateur ni StrongBox, les défauts de
 * `KeyGenParameterSpec.Builder` (sources d'`android-36`) : `:capture` doit rafraîchir téléphone
 * verrouillé, et ne déchiffre qu'une fois par démarrage du processus. Elle n'est utilisable que par
 * l'application ; que `:capture` en soit le seul usager tient à ce que cette classe n'existe que dans
 * son module.
 *
 * Le chiffré est le vecteur d'initialisation de 12 octets, tiré par le Keystore, suivi du texte
 * chiffré et de son étiquette de 128 bits : les tailles du GCM d'`AndroidKeyStore`
 * (`AndroidKeyStoreAuthenticatedAESCipherSpi`, sources d'`android-36`). L'alias est un format
 * persistant : le changer ferait perdre sa session à un téléphone mis à jour.
 *
 * Ne se teste que sur l'appareil : `ChiffreKeystoreTest`, dans `src/androidTest/`.
 */
class ChiffreKeystore : Chiffre {

    /**
     * Chiffre [clair] sous la clé, créée si elle manque.
     *
     * @return le vecteur d'initialisation, puis le texte chiffré et son étiquette.
     * @throws java.security.GeneralSecurityException si le Keystore refuse la clé ou l'opération.
     */
    override fun chiffrer(clair: ByteArray): ByteArray {
        val chiffreur = Cipher.getInstance(TRANSFORMATION).apply { init(Cipher.ENCRYPT_MODE, cle()) }
        return chiffreur.iv + chiffreur.doFinal(clair)
    }

    /**
     * Déchiffre ce que [chiffrer] a rendu.
     *
     * @throws javax.crypto.AEADBadTagException sur un texte abîmé, ou chiffré sous une clé perdue
     *   depuis : la clé neuve n'authentifie pas ce que l'ancienne a chiffré.
     * @throws java.security.GeneralSecurityException ou `IllegalArgumentException` sur un texte plus
     *   court que le vecteur d'initialisation, ou un Keystore qui refuse l'opération.
     */
    override fun dechiffrer(chiffre: ByteArray): ByteArray {
        val dechiffreur = Cipher.getInstance(TRANSFORMATION).apply {
            init(Cipher.DECRYPT_MODE, cle(), GCMParameterSpec(BITS_ETIQUETTE, chiffre, 0, TAILLE_IV))
        }
        return dechiffreur.doFinal(chiffre, TAILLE_IV, chiffre.size - TAILLE_IV)
    }

    // La clé d'ALIAS, créée si elle manque : pour le chiffrement et le déchiffrement, en GCM, sans
    // remplissage, de 256 bits.
    private fun cle(): SecretKey {
        val cles = KeyStore.getInstance(FOURNISSEUR).apply { load(null) }
        (cles.getKey(ALIAS, null) as SecretKey?)?.let { return it }
        val generateur = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, FOURNISSEUR)
        generateur.init(
            KeyGenParameterSpec.Builder(ALIAS, KeyProperties.PURPOSE_ENCRYPT or KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .setKeySize(BITS_CLE)
                .build(),
        )
        return generateur.generateKey()
    }

    private companion object {
        const val FOURNISSEUR = "AndroidKeyStore"
        const val ALIAS = "arpendo-session"
        const val TRANSFORMATION = "AES/GCM/NoPadding"
        const val BITS_CLE = 256
        const val TAILLE_IV = 12
        const val BITS_ETIQUETTE = 128
    }
}
