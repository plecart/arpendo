package com.arpendo.capture

import com.arpendo.capture.FauxTelephone.Companion.panne
import com.arpendo.capture.FauxTelephone.Companion.refus
import com.arpendo.capture.FauxTelephone.Companion.succes
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder
import java.io.File

/** Le moteur de la capture, sur un téléphone simulé. */
class MoteurTest {

    @get:Rule
    val dossier = TemporaryFolder()

    private val journal = mutableListOf<String>()
    private val fichier get() = File(dossier.root, "partie")
    private val gardee get() = MagasinDePartie(dossier.root) { }.lire()

    private lateinit var telephone: FauxTelephone
    private val moteur get() = telephone.moteur

    // Un processus neuf : la mémoire vide, le disque tel quel.
    private fun lancer(capteur: Boolean = true) {
        telephone = FauxTelephone(dossier.root, { journal += it }, capteur)
    }

    private fun demarrer(dureeMs: Long = 4 * HEURE, id: String = "partie-1") = moteur.demarrer(id, telephone.vraieHeureMs + dureeMs)

    // ─── Démarrer ─────────────────────────────────────────────────────────────────────────────

    @Test
    fun au_demarrage_le_gps_part_la_notification_s_affiche_et_la_partie_se_garde() {
        for ((premierPlan, intervalleMs) in listOf(true to 1_000L, false to 30_000L)) {
            fichier.delete()
            lancer()
            moteur.premierPlan(premierPlan)

            demarrer()

            assertEquals(listOf<Long?>(intervalleMs), telephone.reglages)
            assertEquals(listOf(telephone.maintenantMs to "4 h restantes"), telephone.affichages)
            assertEquals(listOf("Stable"), telephone.entendus)
            assertEquals(PartieGardee("partie-1", telephone.vraieHeureMs + 4 * HEURE), gardee)
            repeat(4) { moteur.position(fabriquee(telephone.maintenantMs + it)).also { telephone.laisserPasser(1_000) } }
            assertEquals("premier plan $premierPlan : le groupement de l'expédition", if (premierPlan) 2 else 1, telephone.envois.size)
        }
    }

    @Test
    fun demarrer_deux_fois_la_meme_partie_est_sans_effet() {
        lancer()
        demarrer()
        telephone.laisserPasser(45_000)
        val avant = releveDuTelephone()

        moteur.demarrer("partie-1", telephone.vraieHeureMs - 45_000 + 4 * HEURE)

        assertEquals(avant, releveDuTelephone())
        telephone.laisserPasser(16_000)
        assertEquals("la minute de la notification court encore", 2, telephone.affichages.size)
    }

    @Test
    fun une_autre_partie_remplace_la_premiere_sans_rien_en_garder() {
        lancer()
        moteur.premierPlan(true)
        demarrer()
        telephone.serveur = { null }
        telephone.laisserPasser(10_000)
        val premierLot = telephone.envois.single()

        demarrer(dureeMs = 18 * HEURE, id = "partie-2")

        assertEquals(PartieGardee("partie-2", telephone.vraieHeureMs + 18 * HEURE), gardee)
        assertEquals("18 h restantes", telephone.affichages.last().second)
        assertEquals("toujours au premier plan", 1_000L, telephone.reglages.last())
        val debutMs = telephone.maintenantMs
        telephone.laisserPasser(1_000)
        assertEquals("sans la file de la première", listOf(debutMs + 1_000), telephone.envois.last().instants())
        for (reponse in listOf(succes(tuiles = 99), refus("aucune_partie_active"))) moteur.recevoir(premierLot, reponse)
        assertEquals("sa réponse est sans effet", listOf("Stable", "Stable"), telephone.entendus)
        assertEquals(0, telephone.arrets)
    }

    @Test
    fun une_fin_corrigee_s_applique_a_la_partie_en_cours() {
        for (dureeMs in listOf(2 * HEURE, 9 * HEURE)) {
            lancer()
            demarrer(4 * HEURE)
            telephone.lieu = { null }

            demarrer(dureeMs)

            assertEquals(telephone.vraieHeureMs + dureeMs, gardee!!.finMs)
            telephone.laisserPasser(dureeMs - 1)
            assertEquals("à $dureeMs ms", 0, telephone.arrets)
            telephone.laisserPasser(1)
            assertEquals("à $dureeMs ms", listOf("Stable", "arrêt(Fin)"), telephone.entendus)
        }
    }

    @Test
    fun une_partie_deja_finie_ne_demarre_pas() {
        lancer()
        fichier.writeText("illisible")

        demarrer(dureeMs = 0)

        assertEquals(listOf("arrêt(Fin)"), telephone.entendus)
        assertEquals(1, telephone.arrets)
        assertEquals(0, telephone.affichages.size)
        assertFalse(fichier.exists())
    }

    @Test
    fun une_partie_reprise_retrouve_son_nombre_de_tuiles_et_sa_perte_pas_ceux_d_une_autre() {
        for ((id, texte, entendus) in listOf(
            Triple("partie-1", "124 hex · 4 h restantes", listOf("Stable", "perte")),
            Triple("partie-2", "4 h restantes", listOf("Stable")),
        )) {
            lancer()
            MagasinDePartie(dossier.root) { }.ecrire(PartieGardee("partie-1", telephone.vraieHeureMs + HEURE, tuiles = 124, perteADire = true))

            demarrer(id = id)

            assertEquals(id, texte, telephone.affichages.single().second)
            assertEquals(id, entendus, telephone.entendus)
        }
    }

    // ─── La fin ───────────────────────────────────────────────────────────────────────────────

    @Test
    fun la_fin_passe_avant_toute_autre_chose_et_se_dit_une_fois() {
        val entrees = mapOf<String, (Lot) -> Unit>(
            "une position" to { moteur.position(fabriquee(telephone.maintenantMs, nordM = 200.0)) },
            "un rappel ou un réveil" to { moteur.reveiller() },
            "la réponse d'un lot" to { moteur.recevoir(it, succes()) },
            "le mouvement" to { moteur.mouvement() },
            "le premier plan" to { moteur.premierPlan(true) },
            "réessayer" to { moteur.reessayer() },
            "la même partie redemandée" to { moteur.demarrer("partie-1", telephone.vraieHeureMs) },
            "l'accusé d'une perte" to { moteur.accuserPerte() },
            "Unity relié" to { moteur.redire() },
        )
        for ((nom, entree) in entrees) {
            lancer()
            demarrer(HEURE)
            telephone.serveur = { null }
            moteur.position(fabriquee(telephone.maintenantMs))
            val lot = telephone.envois.single()
            moteur.position(fabriquee(telephone.maintenantMs + 1))
            // Le réveil du système manque : c'est l'entrée qui découvre la fin.
            telephone.maintenantMs += HEURE

            entree(lot)

            assertEquals(nom, listOf("Stable", "arrêt(Fin)"), telephone.entendus)
            assertEquals(nom, 1, telephone.arrets)
            assertEquals(nom, 1, telephone.envois.size)
            assertEquals(nom, 1, telephone.affichages.size)
            assertEquals(nom, 0, telephone.positionsDemandees)
            assertFalse(nom, fichier.exists())
            for ((autre, suivante) in entrees - "la même partie redemandée") {
                suivante(lot)
                assertEquals("$nom, puis $autre", listOf("Stable", "arrêt(Fin)"), telephone.entendus)
                assertEquals("$nom, puis $autre", 1, telephone.envois.size)
            }
        }
    }

    @Test
    fun la_fin_se_lit_a_l_heure_du_serveur_des_sa_premiere_reponse_signee() {
        class Cas(val nom: String, val avanceMs: Long, val reponse: (Long) -> ReponseAuthentifiee, val finMs: Long)

        fun recue(issue: Issue, raison: String? = null, corps: JSONObject? = null) =
            { heure: Long -> ReponseAuthentifiee.Recue(Echange(issue, corps, raison, dateServeurMs = heure)) }

        val signee = { heure: Long -> succes(dateServeurMs = heure) }
        val cas = listOf(
            Cas("téléphone en avance", 3 * HEURE, signee, 4 * HEURE),
            Cas("téléphone en retard", -3 * HEURE, signee, 4 * HEURE),
            Cas("un refus de l'api porte aussi son heure", 3 * HEURE, recue(Issue.AutreStatut, "requete_invalide"), 4 * HEURE),
            Cas("réponse sans date", 3 * HEURE, { succes() }, HEURE),
            Cas("sans code, un portail captif", 3 * HEURE, recue(Issue.AutreStatut), HEURE),
            Cas("2xx illisible, un portail captif", 3 * HEURE, recue(Issue.ReponseInvalide), HEURE),
        )
        for (c in cas) {
            lancer()
            telephone.avanceMs = c.avanceMs
            val finMs = telephone.vraieHeureMs + 4 * HEURE
            moteur.demarrer("partie-1", finMs)
            telephone.serveur = { c.reponse(telephone.vraieHeureMs) }
            val debutMs = telephone.maintenantMs
            moteur.position(fabriquee(debutMs))
            telephone.laisserPasser()
            telephone.lieu = { null }

            telephone.laisserPasser(c.finMs - 1)
            assertFalse(c.nom, "arrêt(Fin)" in telephone.entendus)
            telephone.laisserPasser(1)
            assertEquals(c.nom, "arrêt(Fin)", telephone.entendus.last())
        }
    }

    @Test
    fun la_reponse_d_un_lot_corrige_l_heure_avant_que_la_fin_se_verifie() {
        for ((avanceMs, entendus) in listOf(HEURE to listOf("Stable", "lot(1)"), -HEURE to listOf("Stable", "arrêt(Fin)"))) {
            lancer()
            telephone.avanceMs = avanceMs
            telephone.serveur = { null }
            demarrer(2 * HEURE)
            moteur.position(fabriquee(telephone.maintenantMs))
            // La fin à l'heure du téléphone en avance, puis à la vraie heure pour l'autre.
            telephone.maintenantMs += if (avanceMs > 0) HEURE else 2 * HEURE

            moteur.recevoir(telephone.envois.single(), succes(dateServeurMs = telephone.vraieHeureMs))

            assertEquals("avance de $avanceMs ms", entendus, telephone.entendus)
        }
    }

    @Test
    fun l_heure_du_serveur_vaut_encore_pour_la_partie_suivante() {
        lancer()
        telephone.avanceMs = 3 * HEURE
        demarrer(4 * HEURE)
        telephone.serveur = { succes(dateServeurMs = telephone.vraieHeureMs) }
        moteur.position(fabriquee(telephone.maintenantMs))
        telephone.laisserPasser()

        demarrer(2 * HEURE, id = "partie-2")

        assertEquals("2 h restantes", telephone.affichages.last().second)
    }

    @Test
    fun la_fin_arrive_telephone_en_veille() {
        lancer()
        demarrer(HEURE)
        telephone.laisserPasser(3 * MINUTE)
        assertNull("immobile, le GPS est arrêté", telephone.reglages.last())
        telephone.enVeille = true

        telephone.laisserPasser(57 * MINUTE - 1)
        assertEquals(0, telephone.arrets)
        telephone.laisserPasser(1)

        assertEquals("arrêt(Fin)", telephone.entendus.last())
    }

    // ─── Les autres arrêts ────────────────────────────────────────────────────────────────────

    @Test
    fun chaque_arret_dit_sa_raison_et_n_efface_la_partie_que_si_elle_ne_court_plus() {
        class Cas(val nom: String, val entendu: String?, val gardee: Boolean, val arret: (Lot) -> Unit)

        fun reponse(reponse: ReponseAuthentifiee) = { lot: Lot -> moteur.recevoir(lot, reponse) }

        val cas = listOf(
            Cas("409", "arrêt(Fin)", gardee = false, reponse(refus("aucune_partie_active"))),
            Cas("aucune session", "arrêt(Session)", gardee = false, reponse(ReponseAuthentifiee.SansJeton(ReponseJeton.AucuneSession))),
            Cas("session perdue", "arrêt(Session)", gardee = false, reponse(ReponseAuthentifiee.SansJeton(ReponseJeton.SessionPerdue("session_fermee")))),
            Cas("426", "arrêt(MiseAJour)", gardee = true, reponse(refus("mise_a_jour_requise", Issue.MiseAJourRequise))),
            Cas("426 du jeton", "arrêt(MiseAJour)", gardee = true, reponse(ReponseAuthentifiee.SansJeton(ReponseJeton.MiseAJourRequise))),
            Cas("départ ou arrêt demandé", null, gardee = false) { moteur.arreter() },
            Cas("déconnexion", "arrêt(Session)", gardee = false) { moteur.arreter(RaisonDArret.Session) },
            Cas("autorisation retirée", "arrêt(Autorisation)", gardee = true) { moteur.arreter(RaisonDArret.Autorisation) },
        )
        for (c in cas) {
            lancer()
            demarrer()
            telephone.serveur = { null }
            moteur.position(fabriquee(telephone.maintenantMs))
            val lot = telephone.envois.single()
            moteur.position(fabriquee(telephone.maintenantMs + 1))

            c.arret(lot)

            val attendus = listOfNotNull("Stable", c.entendu)
            assertEquals(c.nom, attendus, telephone.entendus)
            assertEquals(c.nom, 1, telephone.arrets)
            assertEquals(c.nom, c.gardee, gardee != null)
            assertEquals("${c.nom} : ni GPS, ni rappel, ni réveil", listOf(null, null, null), with(telephone) { listOf(reglages.last(), rappelMs, reveilMs) })

            moteur.arreter(if (c.gardee) RaisonDArret.Autorisation else RaisonDArret.Session)
            moteur.recevoir(lot, succes())
            moteur.position(fabriquee(telephone.maintenantMs + 2))
            moteur.reessayer()
            telephone.laisserPasser(5 * HEURE)
            assertEquals("${c.nom} : plus rien ensuite", attendus, telephone.entendus)
            assertEquals("${c.nom} : plus rien ensuite", listOf(1, 1, 1), listOf(telephone.arrets, telephone.envois.size, telephone.affichages.size))
        }
    }

    @Test
    fun un_arret_sans_capture_en_cours_efface_quand_meme_la_partie_gardee() {
        for (raison in listOf(null, RaisonDArret.Session)) {
            lancer()
            MagasinDePartie(dossier.root) { }.ecrire(PartieGardee("partie-1", telephone.vraieHeureMs + HEURE))

            moteur.arreter(raison)

            assertFalse("$raison", fichier.exists())
            assertEquals("$raison", emptyList<String>(), telephone.entendus)
            assertEquals("$raison", 0, telephone.arrets)
        }
    }

    @Test
    fun apres_un_arret_qui_garde_la_partie_la_capture_se_redemarre() {
        lancer()
        demarrer()
        telephone.serveur = { refus("mise_a_jour_requise", Issue.MiseAJourRequise) }
        telephone.laisserPasser(30_000)
        assertEquals("arrêt(MiseAJour)", telephone.entendus.last())
        telephone.serveur = { succes(tuiles = 3) }

        demarrer()
        telephone.laisserPasser(30_000)

        assertEquals(listOf("Stable", "lot(3)"), telephone.entendus.takeLast(2))
    }

    // ─── Le GPS ───────────────────────────────────────────────────────────────────────────────

    @Test
    fun l_intervalle_suit_la_vitesse_et_ne_se_redemande_que_s_il_change() {
        lancer()
        demarrer()

        telephone.marcher(vitesseMps = VITESSE_DU_PLAFOND_MPS)
        telephone.laisserPasser(10 * MINUTE)
        telephone.marcher(vitesseMps = 3.0)
        telephone.laisserPasser(20_000)

        assertEquals(listOf<Long?>(30_000, 10_000, 20_000), telephone.reglages)
    }

    @Test
    fun immobile_en_arriere_plan_la_file_part_le_gps_s_arrete_et_le_mouvement_le_relance() {
        lancer()
        demarrer()
        telephone.laisserPasser(100_000)
        val departs = telephone.envois.size

        telephone.laisserPasser(60_000)

        assertEquals(listOf<Long?>(30_000, null), telephone.reglages)
        assertEquals(1, telephone.armements)
        assertTrue("la file est partie", telephone.envois.size > departs)
        val envoyes = telephone.envois.flatMap { it.instants() }
        assertEquals(telephone.releves.filterNot { it.immobile }.map { it.position.instantMs }, envoyes)
        telephone.laisserPasser(HEURE)
        assertEquals("plus rien ne part", envoyes.size, telephone.envois.sumOf { it.instants().size })
        assertEquals("ni ne se redemande", 1, telephone.armements)

        moteur.mouvement()

        assertEquals(listOf<Long?>(30_000, null, 30_000), telephone.reglages)
        telephone.laisserPasser(30_000)
        assertFalse("l'immobilité repart de zéro", telephone.releves.last().immobile)
    }

    @Test
    fun sans_capteur_l_immobile_garde_une_position_toutes_les_2_min() {
        lancer(capteur = false)
        demarrer()

        telephone.laisserPasser(HEURE)

        assertEquals(listOf<Long?>(30_000, 120_000), telephone.reglages)
        assertEquals("le capteur ne se redemande pas", 1, telephone.armements)
        val envois = telephone.envois.size
        telephone.marcher(vitesseMps = 1.4)
        telephone.laisserPasser(2 * MINUTE)
        assertEquals("hors du rayon, le GPS repart", 30_000L, telephone.reglages.last())
        assertTrue(telephone.envois.size > envois)
    }

    @Test
    fun sans_position_depuis_2_min_en_arriere_plan_le_gps_s_arrete_meme_en_veille() {
        lancer()
        demarrer()
        telephone.laisserPasser(45_000)
        telephone.lieu = { null }
        telephone.enVeille = true

        telephone.laisserPasser(105_000 - 1)
        assertEquals(listOf<Long?>(30_000), telephone.reglages)
        telephone.laisserPasser(1)
        assertEquals("2 min après la position de 30 s", listOf<Long?>(30_000, null), telephone.reglages)

        moteur.mouvement()
        assertEquals("le mouvement lui rend 2 min", listOf<Long?>(30_000, null, 30_000), telephone.reglages)
        telephone.laisserPasser(2 * MINUTE)
        assertEquals(listOf<Long?>(30_000, null, 30_000, null), telephone.reglages)
    }

    @Test
    fun le_silence_se_compte_depuis_le_passage_en_arriere_plan() {
        lancer()
        moteur.premierPlan(true)
        demarrer()
        telephone.lieu = { null }
        telephone.laisserPasser(10 * MINUTE + 30_000)
        assertEquals("au premier plan, le GPS cherche toujours", listOf<Long?>(1_000), telephone.reglages)

        moteur.premierPlan(false)

        telephone.laisserPasser(2 * MINUTE - 1)
        assertEquals(listOf<Long?>(1_000, 30_000), telephone.reglages)
        telephone.laisserPasser(1)
        assertEquals(listOf<Long?>(1_000, 30_000, null), telephone.reglages)
    }

    @Test
    fun au_premier_plan_l_immobile_garde_une_position_par_seconde_pour_unity_seule() {
        lancer()
        moteur.premierPlan(true)
        demarrer()

        telephone.laisserPasser(10 * MINUTE)

        assertEquals(listOf<Long?>(1_000), telephone.reglages)
        assertEquals(600, telephone.releves.size)
        assertEquals("le réveil de la fin ne se redemande pas", 1, telephone.reveils)
        assertTrue(telephone.releves.last().immobile)
        assertEquals(telephone.releves.filterNot { it.immobile }.map { it.position.instantMs }, telephone.envois.flatMap { it.instants() })

        moteur.premierPlan(false)
        assertNull("déjà immobile, l'arrière-plan l'endort", telephone.reglages.last())
        moteur.premierPlan(true)
        assertEquals("le premier plan le réveille", 1_000L, telephone.reglages.last())
    }

    @Test
    fun une_position_inexploitable_s_ignore() {
        lancer()
        demarrer()

        moteur.position(fabriquee(telephone.maintenantMs, margeM = 0f))

        assertEquals(0, telephone.releves.size)
        assertEquals(0, telephone.envois.size)
    }

    // ─── Le réseau ────────────────────────────────────────────────────────────────────────────

    @Test
    fun reessayer_envoie_aussitot_et_ne_demande_une_position_qu_apres_une_coupure_gps_endormi() {
        class Cas(val nom: String, val coupureMs: Long?, val dort: Boolean, val lots: Int, val positions: Int)

        val cas = listOf(
            Cas("stable, endormi", null, dort = true, lots = 0, positions = 0),
            Cas("instable, endormi", 2 * MINUTE, dort = true, lots = 1, positions = 0),
            Cas("instable, éveillé", 2 * MINUTE, dort = false, lots = 1, positions = 0),
            Cas("coupé, éveillé", 10 * MINUTE, dort = false, lots = 1, positions = 0),
            Cas("coupé, endormi", 10 * MINUTE, dort = true, lots = 0, positions = 1),
        )
        for (c in cas) {
            lancer()
            demarrer()
            if (!c.dort) telephone.marcher(vitesseMps = 1.4)
            if (c.coupureMs != null) telephone.serveur = { panne() }
            // 30 s de plus : la première position. Puis 7 s : l'espacement en cours retient le lot.
            telephone.laisserPasser(30_000 + (c.coupureMs ?: (3 * MINUTE)) + 7_000)
            assertEquals(c.nom, c.dort, telephone.reglages.last() == null)
            val avant = telephone.envois.size

            moteur.reessayer()

            assertEquals(c.nom, c.lots, telephone.envois.size - avant)
            assertEquals(c.nom, c.positions, telephone.positionsDemandees)
        }
    }

    @Test
    fun un_lot_en_echec_se_reessaie_seul_sans_nouvelle_position() {
        lancer()
        demarrer()
        telephone.lieu = { null }
        telephone.serveur = { panne() }

        moteur.position(fabriquee(telephone.maintenantMs))
        telephone.laisserPasser(7_000)

        assertEquals("après 1, 2 puis 4 s", 4, telephone.envois.size)
    }

    @Test
    fun une_coupure_passee_pendant_la_veille_du_telephone_se_constate_au_retour_du_reseau() {
        lancer()
        demarrer()
        telephone.serveur = { panne() }
        telephone.laisserPasser(3 * MINUTE)
        assertEquals("Instable(PasDeReseau)", telephone.entendus.last())
        telephone.enVeille = true
        telephone.laisserPasser(HEURE)

        moteur.reessayer()

        assertEquals(listOf("Coupe(PasDeReseau)", "perte"), telephone.entendus.takeLast(2))
        assertEquals(1, telephone.positionsDemandees)
    }

    @Test
    fun l_etat_du_reseau_se_dit_a_chaque_changement_et_se_redit_a_la_demande() {
        lancer()
        demarrer()
        telephone.marcher(vitesseMps = 1.4)
        telephone.serveur = { panne(Issue.ServeurInjoignable) }
        telephone.laisserPasser(2 * MINUTE)
        telephone.serveur = { panne(Issue.PasDeReseau) }
        telephone.laisserPasser(5 * MINUTE)
        val etats = listOf("Stable", "Instable(ServeurInjoignable)", "Instable(PasDeReseau)", "Coupe(PasDeReseau)", "perte")
        assertEquals(etats, telephone.entendus)

        moteur.redire()

        assertEquals(etats + listOf("Coupe(PasDeReseau)", "perte"), telephone.entendus)
        moteur.reveiller()
        assertEquals("une fois", 7, telephone.entendus.size)
    }

    @Test
    fun un_lot_abandonne_se_dit_a_unity_et_la_capture_continue() {
        lancer()
        demarrer()
        telephone.serveur = { refus("requete_invalide") }

        telephone.laisserPasser(30_000)

        assertEquals(listOf("Stable", "abandon"), telephone.entendus)
        assertEquals(0, telephone.arrets)
    }

    // ─── La perte à dire ──────────────────────────────────────────────────────────────────────

    @Test
    fun la_perte_survit_au_processus_jusqu_a_son_accuse() {
        for (enCours in listOf(true, false)) {
            lancer()
            perdreDesPositions()
            assertTrue(gardee!!.perteADire)
            lancer()
            if (enCours) demarrer()

            moteur.accuserPerte()

            assertFalse("en cours : $enCours", gardee!!.perteADire)
            lancer()
            demarrer()
            assertEquals("en cours : $enCours", listOf("Stable"), telephone.entendus)
        }
    }

    @Test
    fun une_nouvelle_coupure_apres_l_accuse_se_dit_de_nouveau() {
        lancer()
        perdreDesPositions()
        moteur.accuserPerte()
        telephone.serveur = { succes() }
        telephone.laisserPasser(2 * MINUTE)

        telephone.serveur = { panne() }
        telephone.laisserPasser(10 * MINUTE)

        assertEquals(2, telephone.entendus.count { it == "perte" })
    }

    @Test
    fun accuser_une_perte_sans_partie_gardee_est_sans_effet() {
        lancer()

        moteur.accuserPerte()

        assertFalse(fichier.exists())
    }

    // ─── La notification et le disque ─────────────────────────────────────────────────────────

    @Test
    fun la_notification_revient_chaque_minute_meme_a_texte_egal_jamais_plus_souvent() {
        lancer()
        moteur.premierPlan(true)
        demarrer(18 * HEURE)
        telephone.marcher(vitesseMps = 1.4)
        val debutMs = telephone.maintenantMs
        telephone.serveur = { succes(tuiles = 7) }

        telephone.laisserPasser(3 * MINUTE)

        assertEquals(
            listOf(0L to "18 h restantes", MINUTE to "7 hex · 17 h restantes", 2 * MINUTE to "7 hex · 17 h restantes", 3 * MINUTE to "7 hex · 17 h restantes"),
            telephone.affichages.map { (instant, texte) -> instant - debutMs to texte },
        )
    }

    @Test
    fun la_notification_suit_le_temps_meme_quand_le_gps_dort() {
        lancer()
        demarrer(47 * MINUTE)
        telephone.laisserPasser(20 * MINUTE)
        assertNull(telephone.reglages.last())

        assertEquals(21, telephone.affichages.size)
        assertEquals("1 hex · 27 min restantes", telephone.affichages.last().second)
    }

    @Test
    fun le_nombre_de_tuiles_ne_s_ecrit_que_s_il_change() {
        lancer()
        demarrer()
        for ((tuiles, ecrit) in listOf(3 to true, 3 to false, 4 to true, 4 to false)) {
            fichier.delete()
            telephone.serveur = { succes(tuiles) }
            telephone.marcher(vitesseMps = 1.4)
            telephone.laisserPasser(90_000)

            assertEquals("$tuiles", ecrit, fichier.exists())
            if (ecrit) assertEquals(tuiles, gardee!!.tuiles)
        }
    }

    @Test
    fun une_panne_du_disque_n_arrete_pas_la_capture() {
        lancer()
        // Un dossier plein à la place du fichier.
        File(fichier, "plein").mkdirs()
        demarrer()

        telephone.laisserPasser(30_000)
        assertEquals(listOf("Stable", "lot(1)"), telephone.entendus)
        val lignes = journal.size
        telephone.laisserPasser(10 * MINUTE)

        assertEquals("une ligne par changement, pas par minute", lignes, journal.size)
        moteur.arreter()
        assertEquals(1, telephone.arrets)
    }

    @Test
    fun aucun_texte_ne_porte_une_coordonnee_ni_une_tuile() {
        lancer()
        demarrer()
        telephone.serveur = { refus("requete_invalide") }
        telephone.laisserPasser(HEURE)
        perdreDesPositions()

        val releve = telephone.releves.first()
        val secrets = listOf("48.86", "2.36", releve.tuile.toString(), releve.tuile.toString(16))
        val textes = journal + telephone.entendus + telephone.affichages.map { it.second } +
            listOf(moteur, releve, gardee, telephone.envois).map { it.toString() } + fichier.readText()
        assertTrue("le journal n'est pas vide", journal.isNotEmpty())
        for (texte in textes) for (secret in secrets) assertFalse(texte, texte.contains(secret))
    }

    // ─── Le banc ──────────────────────────────────────────────────────────────────────────────

    // Une marche hors ligne jusqu'à la coupure.
    private fun perdreDesPositions() {
        demarrer()
        telephone.marcher(vitesseMps = 1.4)
        telephone.serveur = { panne() }
        telephone.laisserPasser(10 * MINUTE)
        assertTrue("perte" in telephone.entendus)
    }

    private fun releveDuTelephone() = with(telephone) {
        listOf(reglages.toList(), armements, positionsDemandees, rappelMs, reveilMs, envois.size, affichages.size, arrets, entendus.toList(), gardee)
    }

    private companion object {
        const val MINUTE = 60_000L
        const val HEURE = 60 * MINUTE
    }
}
