package com.arpendo.pont

import org.hamcrest.CoreMatchers.equalTo
import org.junit.Assert.assertEquals
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector

/** La capture vue de la façade : ses demandes, ses événements et le premier plan, à travers un [Relais]. */
class DemarchesDeCaptureTest {

    /** Un [RappelDeCapture] qui note chacun de ses appels, en texte. */
    private class CaptureNotee(val appels: MutableList<String> = mutableListOf()) : RappelDeCapture {
        override fun position(instantMs: Long, latitude: Double, longitude: Double, margeM: Double, tuile: String, immobile: Boolean, simulee: Boolean) {
            appels += "position($instantMs, $latitude, $longitude, $margeM, $tuile, $immobile, $simulee)"
        }

        override fun lotApplique(dernierInstantMs: Long, reponse: String) {
            appels += "lotApplique($dernierInstantMs, $reponse)"
        }

        override fun lotAbandonne(dernierInstantMs: Long) {
            appels += "lotAbandonne($dernierInstantMs)"
        }

        override fun etatReseau(etat: String, issue: String?) {
            appels += "etatReseau($etat, $issue)"
        }

        override fun perte() {
            appels += "perte()"
        }

        override fun captureArretee(raison: String) {
            appels += "captureArretee($raison)"
        }
    }

    @get:Rule
    val ecarts = ErrorCollector()

    private val relais = Relais()
    private val journal = mutableListOf<String>()
    private val demarches = DemarchesDeCapture(relais, journal::add)
    private val rappel = RappelNote()
    private val capture = CaptureNotee()

    // Ce qui part vers :capture, « what{valeurs} », et l'identifiant du dernier envoi.
    private val envois = mutableListOf<String>()
    private var dernierId = 0

    private fun relier() = relais.relier { id, courrier ->
        envois += "${courrier.what}${courrier.valeurs.toSortedMap()}"
        dernierId = id
    }

    private fun mourirPuisRenaitre() {
        relais.delier()
        envois.clear()
        relier()
    }

    // ─── Les demandes ─────────────────────────────────────────────────────────────────────────

    @Test
    fun chaque_demande_porte_son_what_et_ses_valeurs_et_rend_sa_reponse() {
        val demandes = listOf<Pair<String, () -> Unit>>(
            "6{fin=1798500000000, partie=p-1}" to { demarches.demarrer("p-1", 1_798_500_000_000L, rappel) },
            "7{}" to { demarches.arreter(rappel) },
            "8{}" to { demarches.reessayer(rappel) },
            "9{}" to { demarches.accuserPerte(rappel) },
        )
        relier()

        for ((attendu, demander) in demandes) {
            envois.clear()
            rappel.appels.clear()
            demander()
            relais.recevoir(dernierId, Courrier(108))
            demander()
            relais.recevoir(dernierId, Courrier(109, mapOf("code" to "interne")))
            ecarts.checkThat(attendu, envois, equalTo(listOf(attendu, attendu)))
            ecarts.checkThat(attendu, rappel.appels, equalTo(listOf("fait()", "echec(interne)")))
        }
    }

    @Test
    fun une_capture_acceptee_ne_repart_pas_apres_une_mort_de_capture_une_capture_sans_reponse_repart_une_fois() {
        demarches.premierPlan(true)
        demarches.abonner(capture)
        relier()
        demarches.demarrer("p-1", 1L, rappel)
        val redits = listOf("10{}", "11{premier_plan=true}")

        mourirPuisRenaitre()
        assertEquals("sans réponse", redits + "6{fin=1, partie=p-1}", envois)

        relais.recevoir(dernierId, Courrier(108))
        mourirPuisRenaitre()
        assertEquals("acceptée", redits, envois)
        assertEquals(listOf("fait()"), rappel.appels)
    }

    // ─── Le premier plan ──────────────────────────────────────────────────────────────────────

    @Test
    fun le_premier_plan_se_dit_a_chaque_changement_et_a_chaque_liaison() {
        demarches.premierPlan(true)
        demarches.premierPlan(false)
        assertEquals("sans liaison", emptyList<String>(), envois)

        relier()
        assertEquals("à la liaison", listOf("11{premier_plan=false}"), envois)

        demarches.premierPlan(true)
        assertEquals("au changement", "11{premier_plan=true}", envois.last())

        mourirPuisRenaitre()
        assertEquals("à la reliaison", listOf("11{premier_plan=true}"), envois)
    }

    @Test
    fun le_retour_au_premier_plan_redit_l_abonnement_avant_lui_l_arriere_plan_non() {
        relier()
        demarches.abonner(capture)
        envois.clear()

        demarches.premierPlan(true)
        assertEquals("au retour", listOf("10{}", "11{premier_plan=true}"), envois)

        envois.clear()
        demarches.premierPlan(false)
        assertEquals("au départ", listOf("11{premier_plan=false}"), envois)
    }

    // ─── Les événements ───────────────────────────────────────────────────────────────────────

    // Une position entière, aux types du relais.
    private val position = mapOf(
        "instant" to 5_000L,
        "latitude" to 48.5,
        "longitude" to -2.25,
        "marge" to 12.5,
        "tuile" to "8a1fb4662b17fff",
        "immobile" to true,
        "simulee" to false,
    )

    private val table = listOf(
        Courrier(201, position) to "position(5000, 48.5, -2.25, 12.5, 8a1fb4662b17fff, true, false)",
        Courrier(202, mapOf("instant" to 5_000L, "reponse" to """{"tuiles":7}""")) to """lotApplique(5000, {"tuiles":7})""",
        Courrier(203, mapOf("instant" to 5_000L)) to "lotAbandonne(5000)",
        Courrier(204, mapOf("etat" to "Stable")) to "etatReseau(Stable, null)",
        Courrier(204, mapOf("etat" to "Coupe", "issue" to "PasDeReseau")) to "etatReseau(Coupe, PasDeReseau)",
        Courrier(205) to "perte()",
        Courrier(206, mapOf("raison" to "Fin")) to "captureArretee(Fin)",
    )

    @Test
    fun chaque_evenement_appelle_son_rappel() {
        demarches.abonner(capture)

        table.forEach { (evenement, _) -> relais.recevoir(0, evenement) }

        assertEquals(table.map { it.second }, capture.appels)
        assertEquals(emptyList<String>(), journal)
        assertEquals("toutes les natures d'événement", Nature.entries.map { it.what }.filter { it > 200 }.toSet(), table.map { it.first.what }.toSet())
    }

    /**
     * Le cliquet : les valeurs lues d'un événement, chacune absente puis d'un autre type — 7 pour la
     * position, 2 pour le lot, 1 pour le lot abandonné, l'état et l'arrêt : 12 lectures. `issue`,
     * facultative, d'un autre type seulement.
     */
    @Test
    fun un_evenement_mal_forme_ou_inconnu_s_ignore_avec_une_trace_sans_valeur() {
        demarches.abonner(capture)
        val requises = table.flatMap { (evenement, _) -> evenement.valeurs.keys.filter { it != "issue" }.map { evenement to it } }
            .distinctBy { (evenement, cle) -> evenement.what to cle }
        assertEquals(12, requises.size)
        val malFormes = requises.flatMap { (evenement, cle) -> listOf(evenement.valeurs - cle, evenement.valeurs + (cle to 7)).map { Courrier(evenement.what, it) } } +
            Courrier(204, mapOf("etat" to "Coupe", "issue" to 7L))

        for (evenement in malFormes) {
            journal.clear()
            relais.recevoir(0, evenement)
            val nom = Nature.de(evenement.what)!!.nom
            ecarts.checkThat("$nom ${evenement.valeurs}", journal, equalTo(listOf("événement ignoré : $nom")))
        }
        journal.clear()
        listOf(42, 108, 6).forEach { relais.recevoir(0, Courrier(it)) }

        assertEquals(listOf("42", "fait", "demande_capture").map { "événement ignoré : $it" }, journal)
        assertEquals(emptyList<String>(), capture.appels)
    }
}
