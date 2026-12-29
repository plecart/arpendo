package com.arpendo.capture

import com.arpendo.capture.FauxTelephone.Companion.panne
import com.arpendo.capture.FauxTelephone.Companion.succes
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder

/** La capture app fermée, de bout en bout, sur un téléphone simulé. */
class ScenariosDeCaptureTest {

    @get:Rule
    val dossier = TemporaryFolder()

    private val telephone by lazy { FauxTelephone(dossier.root) }

    @Test
    fun une_marche_en_poche_puis_un_arret_puis_un_nouveau_depart() {
        demarrer(4 * HEURE)
        telephone.marcher(AU_PAS_MPS)
        telephone.laisserPasser(10 * MINUTE)
        assertTrue("un lot par minute au plus : ${telephone.envois.size}", telephone.envois.size in 5..10)

        telephone.sArreter()
        telephone.laisserPasser(5 * MINUTE)
        val arret = telephone.releves.size
        assertNull("le GPS dort", telephone.reglages.last())
        telephone.laisserPasser(HEURE)
        assertEquals("rien pendant une heure", arret, telephone.releves.size)

        telephone.marcher(AU_PAS_MPS)
        telephone.laisserPasser(10 * MINUTE)

        assertTrue(telephone.releves.size > arret)
        assertEquals("tout ce qui bouge part, une fois, dans l'ordre", bouges().take(envoyes().size), envoyes())
        assertTrue("sauf le groupement en cours", bouges().size - envoyes().size <= 2)
        assertEquals("la marche entière est couverte", 20 * 60 * AU_PAS_MPS, distanceM(telephone.releves.first(), telephone.releves.last()), 60.0)
        assertFalse("perte" in telephone.entendus)
    }

    @Test
    fun une_coupure_en_marchant_perd_ses_positions_puis_reprend_a_la_tuile_courante() {
        demarrer(4 * HEURE)
        telephone.marcher(AU_PAS_MPS)
        telephone.laisserPasser(5 * MINUTE)
        telephone.serveur = { panne() }
        telephone.laisserPasser(20 * MINUTE)
        assertEquals(listOf("Instable(PasDeReseau)", "Coupe(PasDeReseau)", "perte"), telephone.entendus.takeLast(3))

        telephone.serveur = { succes(tuiles = 9) }
        val avant = telephone.envois.size
        telephone.moteur.reessayer()
        telephone.laisserPasser()

        assertEquals("la seule dernière position", listOf(telephone.releves.last().position.instantMs), envoyes(depuis = avant))
        assertEquals(listOf("lot(9)", "Stable"), telephone.entendus.takeLast(2))
        telephone.laisserPasser(5 * MINUTE)
        val repris = envoyes(depuis = avant)
        assertEquals("la suite part comme avant", bouges().filter { it >= repris.first() }.take(repris.size), repris)
        assertTrue(repris.size >= 8)
        assertEquals("la perte se dit une fois", 1, telephone.entendus.count { it == "perte" })
    }

    @Test
    fun une_coupure_immobile_capture_la_tuile_courante_au_retour_du_reseau() {
        demarrer(4 * HEURE)
        telephone.serveur = { panne() }
        telephone.marcher(AU_PAS_MPS)
        telephone.laisserPasser(2 * MINUTE)
        telephone.sArreter()
        telephone.laisserPasser(HEURE)
        assertNull("le GPS dort", telephone.reglages.last())
        assertEquals("perte", telephone.entendus.last())
        val essais = telephone.envois.size
        telephone.laisserPasser(HEURE)
        assertEquals("plus aucun essai", essais, telephone.envois.size)

        telephone.serveur = { succes(tuiles = 9) }
        telephone.moteur.reessayer()
        assertEquals(1, telephone.positionsDemandees)
        telephone.moteur.position(telephone.lieu(telephone.maintenantMs)!!)
        telephone.laisserPasser()

        assertTrue("toujours immobile", telephone.releves.last().immobile)
        assertEquals(listOf(telephone.maintenantMs), envoyes(depuis = essais))
        assertEquals(listOf("lot(9)", "Stable"), telephone.entendus.takeLast(2))
        assertNull("il se rendort", telephone.reglages.last())
        telephone.laisserPasser(HEURE)
        assertEquals("puis plus rien", essais + 1, telephone.envois.size)
    }

    @Test
    fun la_partie_finit_hors_ligne_a_son_heure_sans_dire_de_perte() {
        demarrer(30 * MINUTE)
        telephone.marcher(AU_PAS_MPS)
        telephone.laisserPasser(26 * MINUTE)
        telephone.serveur = { panne() }

        telephone.laisserPasser(4 * MINUTE)

        assertEquals(listOf("Instable(PasDeReseau)", "arrêt(Fin)"), telephone.entendus.takeLast(2))
        assertFalse("perte" in telephone.entendus)
        assertEquals(0, dossier.root.list()!!.size)
        val envois = telephone.envois.size
        telephone.serveur = { succes() }
        telephone.moteur.reessayer()
        telephone.laisserPasser(HEURE)
        assertEquals("rien ne part après la fin", envois, telephone.envois.size)
    }

    // Le réveil du système est approximatif : une fin en veille peut n'être constatée qu'après coup.
    @Test
    fun la_partie_finit_en_veille_et_rien_ne_part_apres_elle_meme_si_le_reveil_tarde_de_50_min() {
        val eveils = mapOf<String, FauxTelephone.() -> Unit>(
            "une position" to { moteur.position(lieu(maintenantMs)!!) },
            "un rappel, au premier éveil" to { enVeille = false },
            "un mouvement" to { marcher(AU_PAS_MPS) },
            "le réseau revenu" to { moteur.reessayer() },
            "rien, avant le réveil" to { laisserPasser(30 * MINUTE) },
        )
        for ((cas, eveil) in eveils) {
            dossier.root.listFiles()!!.forEach { it.delete() }
            val telephone = FauxTelephone(dossier.root).apply { retardDuReveilMs = 50 * MINUTE }
            telephone.moteur.demarrer("partie-1", telephone.vraieHeureMs + 30 * MINUTE)
            // Un trajet coupé laisse un lot à réessayer, puis le téléphone s'endort, immobile.
            telephone.marcher(AU_PAS_MPS)
            telephone.laisserPasser(24 * MINUTE)
            telephone.serveur = { panne() }
            telephone.laisserPasser(MINUTE)
            telephone.sArreter()
            telephone.laisserPasser(3 * MINUTE)
            assertNull("$cas : le GPS dort", telephone.reglages.last())
            telephone.enVeille = true
            telephone.serveur = { succes() }
            val envois = telephone.envois.size
            telephone.laisserPasser(22 * MINUTE)
            assertFalse("$cas : la fin est passée, le réveil tarde", "arrêt(Fin)" in telephone.entendus)

            telephone.eveil()
            telephone.laisserPasser()

            assertEquals(cas, 1, telephone.entendus.count { it == "arrêt(Fin)" })
            assertEquals("$cas : rien ne part après la fin", envois, telephone.envois.size)
            assertEquals("$cas : la partie est oubliée", 0, dossier.root.list()!!.size)
            telephone.laisserPasser(HEURE)
            assertEquals("$cas : ni ensuite", envois, telephone.envois.size)
        }
    }

    @Test
    fun le_telephone_redemarre_et_la_capture_reprend_sans_unity() {
        demarrer(4 * HEURE)
        telephone.marcher(AU_PAS_MPS)
        telephone.serveur = { succes(tuiles = 12) }
        telephone.laisserPasser(10 * MINUTE)
        // 5 min éteint, puis une horloge monotone qui repart de zéro.
        val rallume = FauxTelephone(dossier.root, allumageMs = telephone.vraieHeureMs + 5 * MINUTE, maintenantMs = 0)

        val partie = MagasinDePartie(dossier.root) { }.lire()!!
        assertTrue(partie.peutRepartir(rallume.heureMs, sessionPresente = true, Localisation.Toujours, parLeSysteme = true))
        rallume.moteur.demarrer(partie.id, partie.finMs)
        rallume.marcher(AU_PAS_MPS)
        rallume.laisserPasser(5 * MINUTE)

        assertEquals("12 hex · 3 h restantes", rallume.affichages.first().second)
        assertEquals(listOf("Stable", "lot(1)"), rallume.entendus.take(2))
        rallume.laisserPasser(4 * HEURE)
        assertEquals("arrêt(Fin)", rallume.entendus.last())
    }

    @Test
    fun le_joueur_rouvre_l_app_au_milieu_d_une_marche() {
        demarrer(4 * HEURE)
        telephone.marcher(AU_PAS_MPS)
        // La première position part à 30 s ; à 90 s, une autre attend son groupement.
        telephone.laisserPasser(75_000)
        val enPoche = telephone.envois.size
        assertTrue("des positions attendent", envoyes().size < bouges().size)

        telephone.moteur.premierPlan(true)
        assertEquals("la file part aussitôt", bouges(), envoyes())
        assertEquals(enPoche + 1, telephone.envois.size)
        telephone.laisserPasser(MINUTE)

        assertEquals(1_000L, telephone.reglages.last())
        assertEquals("un lot toutes les 3 s", 20, telephone.envois.size - enPoche - 1)

        telephone.moteur.premierPlan(false)
        val debut = telephone.envois.size
        telephone.laisserPasser(5 * MINUTE)
        assertTrue("les lots de la poche reprennent", telephone.envois.size - debut in 4..6)
    }

    private fun demarrer(dureeMs: Long) = telephone.moteur.demarrer("partie-1", telephone.vraieHeureMs + dureeMs)

    private fun bouges() = telephone.releves.filterNot { it.immobile }.map { it.position.instantMs }

    private fun envoyes(depuis: Int = 0) = telephone.envois.drop(depuis).flatMap { it.instants() }

    private fun distanceM(a: Releve, b: Releve) = distanceM(a.position, b.position)

    private companion object {
        const val MINUTE = 60_000L
        const val HEURE = 60 * MINUTE
        const val AU_PAS_MPS = 1.4
    }
}
