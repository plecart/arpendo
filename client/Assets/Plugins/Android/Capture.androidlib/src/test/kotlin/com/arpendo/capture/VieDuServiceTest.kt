package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector

/** La vie du service de premier plan, sur un système simulé qui note chaque geste. */
class VieDuServiceTest {

    private class Systeme : ServiceDuSysteme {
        val gestes = mutableListOf<String>()
        var refus: RuntimeException? = null

        override fun demander() = noter("demander")

        override fun passerAuPremierPlan(texte: String) = noter("premier plan($texte)")

        override fun afficher(texte: String) {
            gestes += "afficher($texte)"
        }

        override fun arreter() {
            gestes += "arrêter"
        }

        private fun noter(geste: String) {
            gestes += geste
            refus?.let { throw it }
        }
    }

    @get:Rule
    val ecarts = ErrorCollector()

    private val systeme = Systeme()
    private val journal = mutableListOf<String>()
    private var localisation = Localisation.PendantLUtilisation
    private var refus = 0
    private var reprises = 0
    private val vie = VieDuService(systeme, { localisation }, { refus++ }, { reprises++ }, journal::add)

    @Test
    fun le_premier_texte_demande_le_service_qui_passe_au_premier_plan_puis_chaque_texte_se_reaffiche() {
        vie.afficher("a")
        assertEquals(listOf("demander"), systeme.gestes)
        // Le système n'a pas encore démarré le service : une seconde demande serait de trop.
        vie.afficher("b")
        vie.demarre(relance = false)
        vie.afficher("c")
        vie.afficher("c")

        assertEquals(listOf("demander", "premier plan(b)", "afficher(c)", "afficher(c)"), systeme.gestes)
        assertEquals(0 to 0, refus to reprises)
    }

    @Test
    fun arretee_la_capture_arrete_le_service_et_la_suivante_le_redemande() {
        vie.afficher("a")
        vie.demarre(relance = false)
        vie.arreter()
        vie.arreter()
        vie.afficher("b")

        assertEquals(listOf("demander", "premier plan(a)", "arrêter", "demander"), systeme.gestes)
    }

    // Arrêter un service demandé par startForegroundService avant son passage au premier plan ferait
    // planter l'app : il y passe d'abord.
    @Test
    fun arretee_avant_le_demarrage_du_service_elle_attend_qu_il_soit_au_premier_plan() {
        vie.afficher("a")
        vie.arreter()
        assertEquals(listOf("demander"), systeme.gestes)

        vie.demarre(relance = false)

        assertEquals(listOf("demander", "premier plan(a)", "arrêter"), systeme.gestes)
    }

    @Test
    fun relance_par_le_systeme_le_service_attend_la_reprise_sans_se_redemander() {
        vie.demarre(relance = true)
        assertEquals(1, reprises)
        assertEquals(emptyList<String>(), systeme.gestes)

        vie.afficher("a")

        assertEquals(listOf("premier plan(a)"), systeme.gestes)
    }

    @Test
    fun relance_sans_reprise_le_service_s_arrete_sauf_si_une_capture_a_demarre_entre_temps() {
        vie.demarre(relance = true)
        vie.sansReprise()
        assertEquals(listOf("arrêter"), systeme.gestes)

        systeme.gestes.clear()
        vie.demarre(relance = true)
        vie.afficher("a")
        vie.sansReprise()
        assertEquals(listOf("premier plan(a)"), systeme.gestes)
    }

    @Test
    fun sans_autorisation_de_localisation_rien_ne_demarre_et_le_refus_se_dit() {
        localisation = Localisation.Refusee

        vie.afficher("a")
        vie.arreter()

        assertEquals(emptyList<String>(), systeme.gestes)
        assertEquals(1, refus)
        assertEquals(listOf("service refusé : localisation non autorisée"), journal)
    }

    @Test
    fun un_refus_du_systeme_se_rattrape_et_se_dit_par_sa_classe() {
        // ForegroundServiceStartNotAllowedException étend IllegalStateException.
        for (exception in listOf(SecurityException("secret"), IllegalStateException("secret"))) {
            for (relance in listOf(false, true)) {
                refus = 0
                journal.clear()
                systeme.gestes.clear()
                systeme.refus = exception
                if (relance) vie.demarre(relance = true)

                vie.afficher("a")
                vie.arreter()

                val cas = "${exception.javaClass.simpleName}, relance $relance"
                ecarts.checkThat(cas, refus, equalTo(1))
                ecarts.checkThat(cas, journal, equalTo(listOf("service refusé : ${exception.javaClass.name}")))
                val gestes = if (relance) listOf("premier plan(a)", "arrêter") else listOf("demander")
                ecarts.checkThat(cas, systeme.gestes, equalTo(gestes))
            }
        }
    }

    @Test
    fun refuse_au_passage_au_premier_plan_le_service_deja_demarre_s_arrete() {
        vie.afficher("a")
        systeme.refus = SecurityException()
        vie.demarre(relance = false)
        vie.arreter()

        assertEquals(1, refus)
        assertEquals(listOf("demander", "premier plan(a)", "arrêter"), systeme.gestes)
    }

    @Test
    fun detruit_par_le_systeme_le_service_se_redemande_au_texte_suivant() {
        vie.afficher("a")
        vie.demarre(relance = false)
        vie.detruit()
        vie.afficher("b")
        // La destruction de l'instance précédente arrive après la nouvelle demande : sans effet.
        vie.detruit()
        vie.afficher("c")

        assertEquals(listOf("demander", "premier plan(a)", "demander"), systeme.gestes)
    }
}
