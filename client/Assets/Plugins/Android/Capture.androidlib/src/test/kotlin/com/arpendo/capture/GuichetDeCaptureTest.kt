package com.arpendo.capture

import com.arpendo.capture.FauxTelephone.Companion.panne
import com.arpendo.capture.FauxTelephone.Companion.refus
import com.arpendo.capture.FauxTelephone.Companion.succes
import com.uber.h3core.H3Core
import org.hamcrest.CoreMatchers.equalTo
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.io.File

/** Le guichet de la capture et son abonnement, sur le vrai moteur et un téléphone simulé. */
class GuichetDeCaptureTest {

    /** Un processus Unity : ce qu'il reçoit, et s'il vit encore. */
    private class Unity : Demandeur {
        val recus = mutableListOf<Courrier>()
        var vivant = true
        var envois = 0

        val natures get() = recus.map { Nature.de(it.what) }

        override fun envoyer(id: Int, courrier: Courrier): Boolean {
            assertEquals(0, id)
            envois++
            if (vivant) recus += courrier
            return vivant
        }
    }

    @get:Rule
    val ecarts = ErrorCollector()

    @get:Rule
    val dossier = TemporaryFolder()

    private val journal = mutableListOf<String>()
    private val gestes = mutableListOf<String>()
    private val unity = Unity()

    private lateinit var telephone: FauxTelephone
    private lateinit var moteur: Moteur
    private lateinit var guichet: GuichetDeCapture

    // Un processus :capture neuf, sur le même disque. Le téléphone simulé ne sert que d'Appareil.
    @Before
    fun lancer() {
        telephone = FauxTelephone(dossier.root).apply {
            serveur = {
                gestes += "envoi"
                null
            }
        }
        val abonnement = Abonnement()
        moteur = Moteur(telephone, abonnement, TUILES, MagasinDePartie(dossier.root) { }) { }
        guichet = GuichetDeCapture(moteur, abonnement, { gestes += "attente levée" }, journal::add)
    }

    private fun traiter(demande: Courrier, demandeur: Demandeur = unity): String {
        val reponse = guichet.traiter(demande, demandeur)
        return "${Nature.de(reponse.what)} ${reponse.valeurs}"
    }

    private fun demarrer(partie: String = "partie-secrete", dureeMs: Long = HEURE) =
        traiter(Courrier(6, mapOf("partie" to partie, "fin" to telephone.vraieHeureMs + dureeMs)))

    private fun abonner(demandeur: Demandeur = unity) = traiter(Courrier(10), demandeur)

    private fun premierPlan(oui: Boolean) = traiter(Courrier(11, mapOf("premier_plan" to oui)))

    private fun position(margeM: Float = 10f, simulee: Boolean = false) {
        telephone.maintenantMs += 1_000
        moteur.position(fabriquee(telephone.maintenantMs, margeM = margeM, simulee = simulee))
    }

    // Une coupure de 5 min : des positions sont perdues.
    private fun perdreDesPositions() {
        position()
        moteur.recevoir(telephone.envois.last(), panne())
        telephone.maintenantMs += 300_000
        moteur.reveiller()
    }

    // ─── Les demandes ─────────────────────────────────────────────────────────────────────────

    @Test
    fun chaque_demande_du_moteur_l_appelle_et_repond_fait() {
        ecarts.checkThat("démarrer", demarrer(), equalTo(FAIT))
        ecarts.checkThat("démarrer", telephone.affichages.map { it.second }, equalTo(listOf("1 h 00 restantes")))

        ecarts.checkThat("premier plan", premierPlan(true), equalTo(FAIT))
        ecarts.checkThat("premier plan", telephone.reglages.last(), equalTo(1_000L))
        ecarts.checkThat("arrière-plan", premierPlan(false), equalTo(FAIT))
        ecarts.checkThat("arrière-plan", telephone.reglages.last(), equalTo(30_000L))

        position()
        moteur.recevoir(telephone.envois.last(), panne())
        gestes.clear()
        ecarts.checkThat("réessayer", traiter(Courrier(8)), equalTo(FAIT))
        ecarts.checkThat("réessayer", gestes, equalTo(listOf("attente levée", "envoi")))

        ecarts.checkThat("arrêter", traiter(Courrier(7)), equalTo(FAIT))
        ecarts.checkThat("arrêter", telephone.arrets, equalTo(1))
        ecarts.checkThat("arrêter", File(dossier.root, "partie").exists(), equalTo(false))
    }

    @Test
    fun le_journal_ne_porte_ni_la_partie_ni_un_evenement() {
        abonner()
        demarrer()
        premierPlan(true)
        position()
        moteur.recevoir(telephone.envois.last(), succes())
        traiter(Courrier(8))
        traiter(Courrier(9))
        traiter(Courrier(7))

        assertEquals(
            listOf("abonnement", "capture", "premier_plan", "reessai", "perte_dite", "arret").map { "demande_$it → fait" },
            journal,
        )
    }

    @Test
    fun une_demande_mal_formee_ou_d_un_autre_guichet_rend_un_echec_interne_sans_rien_demarrer() {
        val fin = telephone.vraieHeureMs + HEURE
        val demandes = mapOf(
            "partie absente" to Courrier(6, mapOf("fin" to fin)),
            "partie en Long" to Courrier(6, mapOf("partie" to 1L, "fin" to fin)),
            "fin absente" to Courrier(6, mapOf("partie" to "p")),
            "fin en Int" to Courrier(6, mapOf("partie" to "p", "fin" to 1)),
            "fin en Double" to Courrier(6, mapOf("partie" to "p", "fin" to 1.0)),
            "premier plan absent" to Courrier(11),
            "premier plan en chaîne" to Courrier(11, mapOf("premier_plan" to "true")),
            "demande de la session" to Courrier(Nature.DEMANDE_NONCE),
            "événement" to Courrier(Nature.PERTE),
            "what inconnu" to Courrier(42),
        )

        demandes.forEach { (cas, demande) ->
            journal.clear()
            ecarts.checkThat(cas, traiter(demande), equalTo("ECHEC {code=interne}"))
            ecarts.checkThat(cas, journal.single().substringAfter("→ ").substringBefore(" :"), equalTo("echec(interne)"))
        }
        assertEquals(emptyList<Long?>(), telephone.reglages)
    }

    // ─── Les événements ───────────────────────────────────────────────────────────────────────

    @Test
    fun une_position_porte_son_instant_ses_coordonnees_et_sa_tuile_comme_l_api_l_ecrit() {
        abonner()
        demarrer()
        unity.recus.clear()

        position(margeM = 12.5f, simulee = true)

        val evenement = unity.recus.single()
        assertEquals(201, evenement.what)
        assertEquals(
            mapOf(
                "instant" to telephone.maintenantMs,
                "latitude" to PARIS.latitude,
                "longitude" to PARIS.longitude,
                "marge" to 12.5,
                "tuile" to PARIS.tuileSelonH3Py,
                "immobile" to false,
                "simulee" to true,
            ),
            evenement.valeurs,
        )
    }

    @Test
    fun le_joueur_immobile_se_dit_dans_la_position() {
        abonner()
        demarrer()
        premierPlan(true)

        repeat(121) { position() }

        val immobiles = unity.recus.filter { it.what == 201 }.map { it.valeurs["immobile"] to it.valeurs["simulee"] }
        assertEquals(false to false, immobiles.first())
        assertEquals(true to false, immobiles.last())
    }

    @Test
    fun chaque_reponse_d_un_lot_devient_son_evenement() {
        val cas = listOf(
            Triple(succes(tuiles = 7), 202, setOf("instant", "reponse")),
            Triple(refus("point_invalide"), 203, setOf("instant")),
        )
        for ((reponse, what, cles) in cas) {
            lancer()
            abonner()
            demarrer()
            position()
            val instantMs = telephone.maintenantMs
            unity.recus.clear()

            moteur.recevoir(telephone.envois.last(), reponse)

            val evenement = unity.recus.single()
            ecarts.checkThat("$what", evenement.what, equalTo(what))
            ecarts.checkThat("$what", evenement.valeurs.keys, equalTo(cles))
            ecarts.checkThat("$what", evenement.valeurs["instant"], equalTo(instantMs as Any))
            evenement.valeurs["reponse"]?.let { ecarts.checkThat("$what", JSONObject(it as String).getInt("tuiles"), equalTo(7)) }
        }
    }

    @Test
    fun l_etat_du_reseau_porte_son_issue_seulement_s_il_n_est_pas_stable() {
        abonner()
        demarrer()

        perdreDesPositions()

        val etats = unity.recus.filter { it.what == 204 }.map { it.valeurs }
        assertEquals(
            listOf(mapOf("etat" to "Stable"), mapOf("etat" to "Instable", "issue" to "PasDeReseau"), mapOf("etat" to "Coupe", "issue" to "PasDeReseau")),
            etats,
        )
        assertEquals(205 to emptyMap<String, Any>(), unity.recus.last().run { what to valeurs })
    }

    @Test
    fun chaque_raison_d_arret_se_dit_par_son_nom() {
        for (raison in RaisonDArret.entries) {
            demarrer()
            abonner()

            moteur.arreter(raison)

            val evenement = unity.recus.last()
            ecarts.checkThat("$raison", evenement.what to evenement.valeurs, equalTo(206 to mapOf<String, Any>("raison" to raison.name)))
        }
    }

    // ─── L'abonné ─────────────────────────────────────────────────────────────────────────────

    @Test
    fun ce_qui_se_passe_sans_abonne_se_jette_sauf_l_etat_et_la_perte_que_l_abonne_apprend() {
        demarrer()
        perdreDesPositions()

        abonner()

        assertEquals(listOf(Nature.ETAT_RESEAU, Nature.PERTE), unity.natures)
        assertEquals("Coupe", unity.recus.first().valeurs["etat"])
    }

    @Test
    fun la_perte_se_redit_a_chaque_abonne_jusqu_a_son_accuse_meme_apres_la_mort_de_capture() {
        demarrer()
        perdreDesPositions()
        lancer()
        demarrer()

        abonner()
        assertTrue(Nature.PERTE in unity.natures)
        traiter(Courrier(9))
        unity.recus.clear()
        abonner()

        assertEquals(listOf(Nature.ETAT_RESEAU), unity.natures)
    }

    @Test
    fun le_dernier_abonne_remplace_le_precedent() {
        demarrer()
        val suivant = Unity()
        abonner()
        abonner(suivant)
        unity.recus.clear()

        position()

        assertEquals(emptyList<Nature?>(), unity.natures)
        assertEquals(listOf(Nature.ETAT_RESEAU, Nature.POSITION), suivant.natures)
    }

    @Test
    fun un_abonne_mort_ne_recoit_plus_rien_et_la_capture_continue() {
        abonner()
        demarrer()
        unity.vivant = false
        val avant = unity.envois

        repeat(3) { position() }

        assertEquals(avant + 1, unity.envois)
        assertEquals(1, telephone.envois.size)
    }

    @Test
    fun delie_unity_n_est_plus_abonne_et_l_app_n_est_plus_au_premier_plan() {
        abonner()
        demarrer()
        premierPlan(true)
        unity.recus.clear()

        guichet.delier()
        position()

        assertEquals(emptyList<Nature?>(), unity.natures)
        assertEquals(30_000L, telephone.reglages.last())
    }

    @Test
    fun aucun_texte_ne_porte_une_coordonnee_ni_une_tuile() {
        abonner()
        demarrer()
        position()

        val textes = unity.recus.map { "$it" } + "$guichet"

        assertFalse(textes.any { PARIS.tuileSelonH3Py in it || "48.8" in it || "partie-secrete" in it })
    }

    private companion object {
        const val HEURE = 3_600_000L
        const val FAIT = "FAIT {}"
        val TUILES = Tuiles(H3Core.newInstance())
    }
}
