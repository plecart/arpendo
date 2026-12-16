package com.arpendo.capture

/**
 * Le chiffrement authentifié du [Magasin] : AES-256-GCM, par une clé du Keystore d'Android dans
 * l'application (ADR backend-11, « Décision », point 5), par un chiffre factice dans les tests JVM.
 */
interface Chiffre {

    /**
     * Chiffre [clair].
     *
     * @return le texte chiffré, avec ce qu'il faut pour le déchiffrer (vecteur d'initialisation,
     *   étiquette d'authentification).
     * @throws Exception si la clé ne peut servir ; le type dépend de l'implémentation.
     */
    fun chiffrer(clair: ByteArray): ByteArray

    /**
     * Déchiffre ce que [chiffrer] a rendu.
     *
     * @return le clair.
     * @throws Exception sur un texte abîmé — un seul octet changé suffit — ou une clé perdue ; le type
     *   dépend de l'implémentation.
     */
    fun dechiffrer(chiffre: ByteArray): ByteArray
}
