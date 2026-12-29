package com.arpendo.capture

import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder
import java.io.File

/** La partie que `:capture` garde sur le disque, et la règle qui la fait repartir. */
class PartieGardeeTest {

    @get:Rule
    val dossier = TemporaryFolder()

    private val journal = mutableListOf<String>()
    private val fichier get() = File(dossier.root, "partie")

    // Un magasin neuf à chaque appel : ce qu'il lit vient du disque, comme dans un processus neuf.
    private fun magasin() = MagasinDePartie(dossier.root) { journal += it }

    // ─── Le magasin ───────────────────────────────────────────────────────────────────────────

    @Test
    fun une_partie_ecrite_se_relit_dans_un_processus_neuf() {
        for (partie in listOf(PARTIE, PARTIE.copy(tuiles = null), PARTIE.copy(tuiles = 0, perteADire = true))) {
            magasin().ecrire(partie)

            assertEquals(partie, magasin().lire())
        }
        assertEquals("aucun temporaire ne reste", listOf("partie"), dossier.root.list()!!.toList())
    }

    @Test
    fun le_format_du_fichier_ne_change_pas_d_une_version_a_l_autre() {
        fichier.writeText("""{"id":"partie-1","fin":1798567946000,"tuiles":124,"perte":true}""")

        assertEquals(PartieGardee("partie-1", 1_798_567_946_000, tuiles = 124, perteADire = true), magasin().lire())
    }

    @Test
    fun le_fichier_ne_porte_que_la_partie() {
        magasin().ecrire(PARTIE)

        assertEquals(setOf("id", "fin", "tuiles", "perte"), JSONObject(fichier.readText()).keys().asSequence().toSet())
    }

    @Test
    fun le_texte_d_une_partie_ne_porte_pas_son_identifiant() {
        val texte = PartieGardee("partie-secrete", 1_000, tuiles = 124, perteADire = true).toString()

        assertEquals("PartieGardee(finMs=1000, tuiles=124, perteADire=true)", texte)
    }

    @Test
    fun sans_fichier_il_n_y_a_pas_de_partie() {
        assertNull(magasin().lire())
        magasin().effacer()
        assertEquals(emptyList<String>(), journal)
    }

    @Test
    fun une_partie_effacee_ne_se_relit_plus() {
        magasin().ecrire(PARTIE)

        magasin().effacer()

        assertNull(magasin().lire())
        assertEquals(0, dossier.root.list()!!.size)
    }

    @Test
    fun un_fichier_illisible_incomplet_ou_d_une_autre_forme_vaut_pas_de_partie_et_s_efface() {
        val formes = mapOf(
            "vide" to "",
            "coupé" to """{"id":"partie-1","fin":17985""",
            "pas du JSON" to "\u0000\u0001",
            "une autre racine" to "[1]",
            "sans id" to """{"fin":1798567946000,"perte":false}""",
            "id vide" to """{"id":"","fin":1798567946000,"perte":false}""",
            "id qui n'est pas une chaîne" to """{"id":7,"fin":1798567946000,"perte":false}""",
            "sans fin" to """{"id":"partie-1","perte":false}""",
            "fin en chaîne" to """{"id":"partie-1","fin":"1798567946000","perte":false}""",
            "fin à virgule" to """{"id":"partie-1","fin":1798567946000.5,"perte":false}""",
            "tuiles en chaîne" to """{"id":"partie-1","fin":1798567946000,"tuiles":"124","perte":false}""",
            "tuiles négatives" to """{"id":"partie-1","fin":1798567946000,"tuiles":-1,"perte":false}""",
            "sans perte" to """{"id":"partie-1","fin":1798567946000}""",
            "perte en chaîne" to """{"id":"partie-1","fin":1798567946000,"perte":"oui"}""",
        )
        for ((nom, texte) in formes) {
            fichier.writeText(texte)

            assertNull(nom, magasin().lire())
            assertFalse(nom, fichier.exists())
        }
    }

    @Test
    fun une_panne_du_disque_se_journalise_sans_lever() {
        // Un dossier plein à la place du fichier : il ne se lit, ne se remplace ni ne s'efface.
        File(fichier, "plein").mkdirs()

        magasin().ecrire(PARTIE)
        magasin().effacer()
        val lignes = journal.toList()

        assertNull(magasin().lire())
        assertEquals(listOf("partie non gardée", "partie non effacée"), lignes.map { it.substringBefore(" : ") })
        for (ligne in lignes) assertTrue(ligne, ligne.endsWith("Exception"))
    }

    // ─── La reprise ───────────────────────────────────────────────────────────────────────────

    @Test
    fun la_capture_repart_si_la_partie_court_la_session_existe_et_la_localisation_le_permet() {
        class Cas(
            val nom: String,
            val attendu: Boolean,
            val heureMs: Long = FIN_MS - 1,
            val session: Boolean = true,
            val localisation: Localisation = Localisation.Toujours,
            val parLeSysteme: Boolean = true,
        )

        val cas = listOf(
            Cas("tout y est", true),
            Cas("à la fin même", false, heureMs = FIN_MS),
            Cas("après la fin", false, heureMs = FIN_MS + 1),
            Cas("sans session", false, session = false),
            Cas("sans localisation", false, localisation = Localisation.Refusee),
            Cas("système, pendant l'utilisation seulement", false, localisation = Localisation.PendantLUtilisation),
            Cas("Unity, pendant l'utilisation", true, localisation = Localisation.PendantLUtilisation, parLeSysteme = false),
            Cas("Unity, toujours", true, parLeSysteme = false),
            Cas("Unity, sans localisation", false, localisation = Localisation.Refusee, parLeSysteme = false),
            Cas("Unity, après la fin", false, heureMs = FIN_MS, parLeSysteme = false),
            Cas("Unity, sans session", false, session = false, parLeSysteme = false),
        )
        for (c in cas) {
            assertEquals(c.nom, c.attendu, PARTIE.peutRepartir(c.heureMs, c.session, c.localisation, c.parLeSysteme))
        }
    }

    private companion object {
        const val FIN_MS = 1_798_567_946_000
        val PARTIE = PartieGardee("partie-1", FIN_MS, tuiles = 124, perteADire = false)
    }
}
