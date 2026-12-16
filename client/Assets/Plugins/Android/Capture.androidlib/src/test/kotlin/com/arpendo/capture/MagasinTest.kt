package com.arpendo.capture

import org.hamcrest.CoreMatchers.sameInstance
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Assert.assertThrows
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.io.File
import java.io.IOException
import java.security.ProviderException

/** Le magasin du jeton de rafraîchissement, sur un dossier temporaire et un chiffre factice. */
class MagasinTest {

    @get:Rule
    val dossier = TemporaryFolder()

    @get:Rule
    val ecarts = ErrorCollector()

    private val chiffre = ChiffreFactice()

    // Un magasin neuf à chaque appel : ce qu'il lit vient du disque, comme après un redémarrage de
    // `:capture`.
    private fun magasin() = Magasin(dossier.root, chiffre)

    private fun jetonLu() = (magasin().lire() as Lecture.Presente).session.jetonDeRafraichissement

    @Test
    fun une_session_ecrite_se_relit_par_un_autre_magasin() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton-de-rafraichissement"))

        val session = (magasin().lire() as Lecture.Presente).session
        assertEquals(listOf("https://api.example", "jeton-de-rafraichissement"), listOf(session.racine, session.jetonDeRafraichissement))
    }

    @Test
    fun sans_session_ecrite_la_lecture_n_en_trouve_aucune() {
        assertSame(Lecture.Aucune, magasin().lire())
    }

    @Test
    fun une_ecriture_remplace_la_precedente() {
        magasin().ecrire(SessionStockee("https://api.example", "ancien"))
        magasin().ecrire(SessionStockee("https://api.example", "nouveau"))

        assertEquals("nouveau", jetonLu())
    }

    @Test
    fun le_jeton_n_est_jamais_ecrit_en_clair() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton-de-rafraichissement"))

        val fichiers = dossier.root.listFiles()!!.toList()
        assertTrue(fichiers.isNotEmpty())
        for (fichier in fichiers) {
            assertFalse(fichier.name, String(fichier.readBytes(), Charsets.ISO_8859_1).contains("jeton-de-rafraichissement"))
        }
    }

    @Test
    fun un_fichier_altere_d_un_octet_est_illisible() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton-de-rafraichissement"))
        val fichier = dossier.root.listFiles()!!.single()
        val octets = fichier.readBytes()
        octets[octets.size / 2] = (octets[octets.size / 2].toInt() xor 1).toByte()
        fichier.writeBytes(octets)

        assertSame(Lecture.Illisible, magasin().lire())
    }

    @Test
    fun un_dechiffrement_qui_leve_rend_la_session_illisible() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton-de-rafraichissement"))

        assertSame(Lecture.Illisible, Magasin(dossier.root, CLE_INUTILISABLE).lire())
    }

    // Une panne du disque n'est pas une session perdue : elle lève, et rien ne s'efface. Ici, un
    // dossier à la place du fichier.
    @Test
    fun un_fichier_qui_ne_se_lit_pas_fait_lever_la_lecture() {
        File(dossier.root, "session").mkdir()

        assertThrows(IOException::class.java) { magasin().lire() }
    }

    // Le format stocké : un objet JSON, `racine` et `jeton`. Le renommer perdrait les sessions des
    // téléphones à leur mise à jour.
    @Test
    fun le_clair_stocke_est_un_objet_racine_et_jeton() {
        val session = (lireLeClair("""{"racine":"https://api.example","jeton":"r"}""") as Lecture.Presente).session

        assertEquals(listOf("https://api.example", "r"), listOf(session.racine, session.jetonDeRafraichissement))
    }

    @Test
    fun un_clair_incomplet_est_illisible() {
        val clairs = mapOf(
            "pas du JSON" to "pas du json",
            "sans jeton" to """{"racine":"https://api.example"}""",
            "sans racine" to """{"jeton":"r"}""",
            "jeton vide" to """{"racine":"https://api.example","jeton":""}""",
            "racine vide" to """{"racine":"","jeton":"r"}""",
            "jeton non textuel" to """{"racine":"https://api.example","jeton":42}""",
        )

        for ((nom, clair) in clairs) {
            ecarts.checkThat(nom, lireLeClair(clair), sameInstance(Lecture.Illisible))
        }
    }

    // Ce que lit le magasin quand le déchiffrement rend [clair].
    private fun lireLeClair(clair: String): Lecture {
        val transparent = object : Chiffre {
            override fun chiffrer(clair: ByteArray) = clair
            override fun dechiffrer(chiffre: ByteArray) = clair.toByteArray(Charsets.UTF_8)
        }
        Magasin(dossier.root, transparent).ecrire(SessionStockee("https://autre.example", "autre"))
        return Magasin(dossier.root, transparent).lire()
    }

    @Test
    fun un_chiffrement_qui_leve_fait_lever_l_ecriture_et_garde_la_session_precedente() {
        magasin().ecrire(SessionStockee("https://api.example", "precedent"))
        val avant = dossier.root.list()!!.toSet()

        assertThrows(ProviderException::class.java) { Magasin(dossier.root, CLE_INUTILISABLE).ecrire(SessionStockee("https://api.example", "suivant")) }
        assertEquals("precedent", jetonLu())
        assertEquals(avant, dossier.root.list()!!.toSet())
    }

    // Un dossier non vide à la place du fichier [nom] : ni s'y renommer ni l'effacer ne réussit.
    private fun occuper(nom: String) = File(dossier.newFolder(nom), "occupe").writeText("")

    // Un renommage refusé : la cible est un dossier non vide.
    @Test
    fun une_ecriture_qui_echoue_au_renommage_leve_et_ne_laisse_pas_de_temporaire() {
        occuper("session")

        assertThrows(IOException::class.java) { magasin().ecrire(SessionStockee("https://api.example", "jeton")) }
        assertEquals(setOf("session"), dossier.root.list()!!.toSet())
    }

    @Test
    fun une_session_perdue_ne_se_lit_plus_et_garde_sa_raison() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton"))
        assertNull(magasin().perte())

        magasin().perdre("session_remplacee")

        assertSame(Lecture.Aucune, magasin().lire())
        assertEquals("session_remplacee", magasin().perte())
    }

    /**
     * L'ordre de [Magasin.perdre] : la raison d'abord. Un effacement de la session qui lève — un
     * dossier non vide à sa place — laisse la raison écrite.
     *
     * Population : les ordres d'écriture que `Magasin` affirme (bloc 1, `5dff8db`), 3 : `ecrire`
     * (la session, puis la perte effacée), `perdre` (la raison, puis la session effacée),
     * `ecrireAtomiquement` (le temporaire vidé sur le disque, puis renommé). Aucun n'était gardé
     * par un test. Les deux premiers le sont ici et au test suivant ; le troisième ne se voit
     * qu'après une coupure de courant, et sa KDoc le dit « lu seulement ».
     */
    @Test
    fun perdre_ecrit_la_raison_avant_d_effacer_la_session() {
        occuper("session")

        assertThrows(IOException::class.java) { magasin().perdre("session_remplacee") }
        assertEquals("session_remplacee", magasin().perte())
    }

    // L'ordre d'[Magasin.ecrire] : la session d'abord. Un effacement de la perte qui lève laisse la
    // session écrite (population : test précédent).
    @Test
    fun ecrire_ecrit_la_session_avant_d_effacer_la_perte() {
        occuper("perte")

        assertThrows(IOException::class.java) { magasin().ecrire(SessionStockee("https://api.example", "jeton")) }
        assertEquals("jeton", jetonLu())
    }

    // La raison `stockage` se note quand la clé ne sert plus : la perte s'écrit sans elle.
    @Test
    fun une_perte_se_note_sans_la_cle() {
        Magasin(dossier.root, CLE_INUTILISABLE).perdre("stockage")

        assertEquals("stockage", Magasin(dossier.root, CLE_INUTILISABLE).perte())
    }

    @Test
    fun une_ecriture_efface_la_perte() {
        magasin().perdre("session_expiree")

        magasin().ecrire(SessionStockee("https://api.example", "jeton"))

        assertNull(magasin().perte())
    }

    @Test
    fun effacer_efface_la_session_et_la_perte() {
        magasin().ecrire(SessionStockee("https://api.example", "jeton"))
        magasin().effacer()
        assertSame(Lecture.Aucune, magasin().lire())

        magasin().perdre("session_fermee")
        magasin().effacer()
        assertNull(magasin().perte())
    }

    @Test
    fun le_texte_d_une_session_ne_porte_pas_son_jeton() {
        val texte = SessionStockee("https://api.example", "jeton-de-rafraichissement").toString()

        assertFalse(texte, texte.contains("jeton-de-rafraichissement"))
    }

    private companion object {
        // Une clé que le Keystore ne sait plus servir. Il lève aussi hors de
        // GeneralSecurityException : une ProviderException (AndroidKeyStoreCipherSpiBase, sources
        // d'android-36).
        val CLE_INUTILISABLE = object : Chiffre {
            override fun chiffrer(clair: ByteArray): ByteArray = throw ProviderException("clé inutilisable")
            override fun dechiffrer(chiffre: ByteArray): ByteArray = throw ProviderException("clé inutilisable")
        }
    }
}
