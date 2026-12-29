package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import java.time.Instant

/** La file des positions, ses lots et l'état du réseau, à une horloge que les tests avancent. */
class ExpeditionTest {

    @get:Rule
    val ecarts = ErrorCollector()

    private val journal = mutableListOf<String>()
    private var expedition = Expedition { journal += it }

    // ─── Le groupement ────────────────────────────────────────────────────────────────────────

    @Test
    fun la_premiere_position_part_aussitot_puis_les_suivantes_se_groupent() {
        class Cas(val premierPlan: Boolean, val groupementS: Long)

        for (cas in listOf(Cas(premierPlan = true, 3), Cas(premierPlan = false, 60))) {
            expedition = Expedition { }
            expedition.premierPlan = cas.premierPlan
            ajouter(0)
            appliquer(prendre(0))
            assertNull("rien à attendre", expedition.rappelMs)

            for (seconde in 1 until cas.groupementS) {
                ajouter(seconde)
                assertNull("à $seconde s", expedition.prendreLot(seconde * 1_000))
                assertEquals("à $seconde s", cas.groupementS * 1_000, expedition.rappelMs)
            }

            assertEquals((1 until cas.groupementS).toList(), secondes(prendre(cas.groupementS)))
        }
    }

    @Test
    fun le_retour_au_premier_plan_envoie_la_file_aussitot() {
        ajouter(0)
        appliquer(prendre(0))
        ajouter(10)
        assertNull(expedition.prendreLot(11_000))

        expedition.premierPlan = true

        assertEquals(listOf(10L), secondes(prendre(11)))
    }

    @Test
    fun un_premier_plan_qui_va_et_vient_reste_sous_30_lots_par_minute() {
        val lots = (0L until 60_000 step 500).count { instant ->
            expedition.premierPlan = instant % 1_000 == 0L
            expedition.ajouter(releve(instant), instant)
            expedition.reessayer()
            expedition.prendreLot(instant)?.also { appliquer(it, instant) } != null
        }

        assertEquals("un lot toutes les 3 s", 20, lots)
    }

    @Test
    fun une_file_part_en_lots_de_300_points_au_plus_dans_l_ordre_et_sans_attente() {
        for ((nombre, attendus) in listOf(1 to listOf(1), 300 to listOf(300), 301 to listOf(300, 1), 601 to listOf(300, 300, 1))) {
            expedition = Expedition { }
            repeat(nombre) { expedition.ajouter(releve(it * 100L), it * 100L) }
            val maintenantMs = nombre * 100L

            val lots = generateSequence { expedition.prendreLot(maintenantMs)?.also { appliquer(it, maintenantMs) } }
                .take(attendus.size + 1).map(::instants).toList()

            assertEquals("$nombre points", attendus, lots.map { it.size })
            assertEquals("$nombre points", List(nombre) { it * 100L }, lots.flatten())
        }
    }

    @Test
    fun le_reste_d_une_file_de_plus_de_300_points_annonce_un_envoi_immediat() {
        repeat(301) { expedition.ajouter(releve(it * 100L), it * 100L) }
        val premier = prendre(31)
        assertNull("un seul lot en vol", expedition.rappelMs)
        assertNull("un seul lot en vol", expedition.prendreLot(200_000))

        appliquer(premier, 31_000)

        assertTrue("à ${expedition.rappelMs}", expedition.rappelMs!! <= 31_000)
    }

    @Test
    fun une_file_vide_n_a_rien_a_envoyer_ni_a_attendre() {
        assertNull(expedition.prendreLot(0))
        assertNull(expedition.rappelMs)
    }

    // ─── L'immobilité ─────────────────────────────────────────────────────────────────────────

    @Test
    fun a_l_endormissement_la_file_part_aussitot_puis_plus_rien() {
        ajouter(0)
        appliquer(prendre(0))
        ajouter(10)
        ajouter(20)

        ajouter(21, immobile = true)

        val dernier = prendre(21)
        assertEquals("sans le relevé immobile", listOf(10L, 20L), secondes(dernier))
        appliquer(dernier, 21_000)
        for (seconde in 22L..600) {
            ajouter(seconde, immobile = true)
            assertNull("à $seconde s", expedition.prendreLot(seconde * 1_000))
            assertNull("à $seconde s", expedition.rappelMs)
        }
        assertEquals(EtatReseau.Stable, expedition.etat)

        ajouter(601)
        val reprise = prendre(601)
        assertEquals("le joueur repart", listOf(601L), secondes(reprise))
        appliquer(reprise, 601_000)
        ajouter(602)
        assertNull("le groupement d'arrière-plan reprend", expedition.prendreLot(605_000))
    }

    // ─── La table des réponses ────────────────────────────────────────────────────────────────

    /**
     * Une réponse et son effet sur un premier lot, une position attendant derrière lui.
     *
     * @param suite ce que rend [Expedition.recevoir].
     * @param etat l'état du réseau, puis l'issue qui l'explique.
     * @param prochain le lot suivant : `meme` pour le réessai du même, `suivant` pour celui de la
     *   position qui attendait, `aucun` quand la file est vide.
     * @param attenteMs le délai annoncé avant ce lot ; `null` sans lot.
     */
    private class Ligne(
        val nom: String,
        val reponse: ReponseAuthentifiee,
        val suite: String,
        val etat: Pair<EtatReseau, Issue?>,
        val prochain: String,
        val attenteMs: Long?,
    )

    private fun lignes(): List<Ligne> {
        fun echec(nom: String, reponse: ReponseAuthentifiee, issue: Issue) =
            Ligne(nom, reponse, "Rien", EtatReseau.Instable to issue, "meme", 1_000)

        fun recue(issue: Issue, raison: String? = null, delaiS: Int? = null, corps: JSONObject? = null) =
            ReponseAuthentifiee.Recue(Echange(issue, corps, raison, delaiS))

        fun abandon(nom: String, issue: Issue, code: String) =
            Ligne(nom, recue(issue, code), "LotAbandonne(0)", STABLE, "suivant", 60_000)

        fun fin(nom: String, reponse: ReponseAuthentifiee, suite: String) = Ligne(nom, reponse, suite, STABLE, "aucun", null)

        fun sansJeton(reponse: ReponseJeton) = ReponseAuthentifiee.SansJeton(reponse)

        return listOf(
            Ligne("succès", succes(tuiles = 7), "LotApplique(0, 7, corps)", STABLE, "suivant", 60_000),
            echec("succès sans corps", recue(Issue.Succes), Issue.ReponseInvalide),
            echec("succès sans nombre de tuiles", recue(Issue.Succes, corps = JSONObject()), Issue.ReponseInvalide),
            echec("2xx illisible", recue(Issue.ReponseInvalide), Issue.ReponseInvalide),
            echec("second 401", recue(Issue.NonAuthentifie, "jeton_invalide"), Issue.NonAuthentifie),
            echec("compte banni", recue(Issue.CompteBanni, "compte_banni"), Issue.CompteBanni),
            echec("5xx", recue(Issue.ErreurServeur), Issue.ErreurServeur),
            echec("5xx qui porte un code", recue(Issue.ErreurServeur, "mapbox_injoignable"), Issue.ErreurServeur),
            echec("délai", recue(Issue.DelaiDepasse), Issue.DelaiDepasse),
            echec("pas de réseau", recue(Issue.PasDeReseau), Issue.PasDeReseau),
            echec("serveur injoignable", recue(Issue.ServeurInjoignable), Issue.ServeurInjoignable),
            echec("403 sans code", recue(Issue.Interdit), Issue.Interdit),
            echec("autre statut sans code, le portail captif", recue(Issue.AutreStatut), Issue.AutreStatut),
            Ligne("429, Retry-After 7", recue(Issue.TropDeRequetes, "trop_de_requetes", delaiS = 7), "Rien", STABLE, "meme", 7_000),
            Ligne("429, Retry-After 0", recue(Issue.TropDeRequetes, delaiS = 0), "Rien", STABLE, "meme", 1_000),
            Ligne("429 sans Retry-After", recue(Issue.TropDeRequetes), "Rien", STABLE, "meme", 1_000),
            abandon("403 à code", Issue.Interdit, "pseudo_requis"),
            abandon("413", Issue.AutreStatut, "corps_trop_volumineux"),
            abandon("422", Issue.AutreStatut, "requete_invalide"),
            fin("409 aucune_partie_active", recue(Issue.AutreStatut, "aucune_partie_active"), "PartieFinie"),
            fin("426", recue(Issue.MiseAJourRequise, "mise_a_jour_requise"), "MiseAJourRequise"),
            fin("jeton : aucune session", sansJeton(ReponseJeton.AucuneSession), "SessionFinie"),
            fin("jeton : session perdue", sansJeton(ReponseJeton.SessionPerdue("session_fermee")), "SessionFinie"),
            fin("jeton : 426", sansJeton(ReponseJeton.MiseAJourRequise), "MiseAJourRequise"),
            echec("jeton : pas de réseau", sansJeton(ReponseJeton.Reseau(Issue.PasDeReseau)), Issue.PasDeReseau),
            echec("jeton : 403 du rafraîchissement", sansJeton(ReponseJeton.Reseau(Issue.Interdit)), Issue.Interdit),
            echec("jeton : autre statut", sansJeton(ReponseJeton.Reseau(Issue.AutreStatut)), Issue.AutreStatut),
            Ligne("jeton : 429", sansJeton(ReponseJeton.Reseau(Issue.TropDeRequetes)), "Rien", STABLE, "meme", 1_000),
        )
    }

    @Test
    fun chaque_reponse_a_son_effet() {
        for (ligne in lignes()) {
            expedition = Expedition { }
            ajouter(0)
            val lot = prendre(0)
            ajouter(1)

            val suite = expedition.recevoir(lot, ligne.reponse, 2_000)

            // L'espacement court depuis la réponse ; le groupement, depuis le lot.
            val departMs = ligne.attenteMs?.plus(if (ligne.prochain == "meme") 2_000 else 0)
            verifier(ligne.nom, "la suite", decrire(suite), ligne.suite)
            verifier(ligne.nom, "l'état", expedition.etat to expedition.echec, ligne.etat)
            verifier(ligne.nom, "le rappel", expedition.rappelMs, departMs)
            verifier(ligne.nom, "une perte", expedition.perteADire, false)
            if (departMs != null) verifier(ligne.nom, "avant l'heure", expedition.prendreLot(departMs - 1), null)
            val prochain = expedition.prendreLot(departMs ?: 120_000)
            val relu = when {
                prochain == null -> "aucun"
                identifiant(prochain) == identifiant(lot) && secondes(prochain) == listOf(0L) -> "meme"
                secondes(prochain) == listOf(1L) -> "suivant"
                else -> "autre"
            }
            verifier(ligne.nom, "le prochain lot", relu, ligne.prochain)
        }
    }

    @Test
    fun la_table_des_reponses_couvre_chaque_issue_et_chaque_reponse_du_jeton() {
        val reponses = lignes().map { it.reponse }

        val issues = reponses.filterIsInstance<ReponseAuthentifiee.Recue>().map { it.echange.issue }
        assertEquals(Issue.entries.toSet(), issues.toSet())
        val jetons = reponses.filterIsInstance<ReponseAuthentifiee.SansJeton>().map {
            when (it.reponse) {
                is ReponseJeton.Jeton -> "Jeton"
                ReponseJeton.AucuneSession -> "AucuneSession"
                is ReponseJeton.SessionPerdue -> "SessionPerdue"
                is ReponseJeton.Reseau -> "Reseau"
                ReponseJeton.MiseAJourRequise -> "MiseAJourRequise"
            }
        }
        assertEquals(setOf("AucuneSession", "SessionPerdue", "Reseau", "MiseAJourRequise"), jetons.toSet())
    }

    @Test
    fun un_refus_qui_porte_un_jeton_est_une_erreur_de_programme() {
        ajouter(0)
        val lot = prendre(0)

        assertThrows(IllegalStateException::class.java) {
            expedition.recevoir(lot, ReponseAuthentifiee.SansJeton(ReponseJeton.Jeton("acces", 0)), 0)
        }
    }

    // ─── Un lot jamais parti ──────────────────────────────────────────────────────────────────

    @Test
    fun un_lot_jamais_parti_ne_dit_rien_du_reseau_et_se_reprend_tel_quel() {
        val avant = mapOf<String, () -> Unit>(
            "rien" to { },
            "un échec" to { prendre(0); echouer(0) },
            "un 429" to { expedition.recevoir(prendre(0), trop(delaiS = 2), 0) },
        )
        for ((nom, preparer) in avant) {
            expedition = Expedition { }
            ajouter(0)
            preparer()
            val etat = expedition.etat to expedition.echec
            val rappelMs = expedition.rappelMs
            val lot = prendre(2)

            verifier(nom, "la suite", decrire(expedition.recevoir(lot, ReponseAuthentifiee.SansObjet, 2_000)), "Rien")

            verifier(nom, "l'état", expedition.etat to expedition.echec, etat)
            verifier(nom, "l'espacement", expedition.rappelMs, rappelMs)
            verifier(nom, "le même lot", identifiant(prendre(2)), identifiant(lot))
            echouer(2_000)
            verifier(nom, "la progression de l'espacement", expedition.rappelMs, if (nom == "un échec") 4_000L else 3_000L)
        }
    }

    // Rien ne boucle : ce qui a 5 min disparaît, et le reste part, ou attend un relevé.
    @Test
    fun a_5_min_un_lot_jamais_parti_suit_la_regle_de_la_peremption() {
        class Cas(val nom: String, val etat: EtatReseau, val perte: Boolean, val reste: List<Long>?, val prendre: () -> Lot)

        val cas = listOf(
            Cas("réseau stable", EtatReseau.Stable, perte = false, listOf(100L)) {
                ajouter(0)
                ajouter(100)
                prendre(299)
            },
            Cas("échec constaté", EtatReseau.Instable, perte = true, null) {
                ajouter(0)
                prendre(0)
                echouer(0)
                prendre(299)
            },
            Cas("réseau coupé", EtatReseau.Coupe, perte = false, null) {
                couper()
                expedition.accuserPerte()
                ajouter(301)
                prendre(599)
            },
        )
        for (ligne in cas) {
            expedition = Expedition { }
            val lot = ligne.prendre()
            verifier(ligne.nom, "avant", expedition.etat, ligne.etat)
            val maintenantMs = lot.premierInstantMs + FENETRE_MS

            assertNull(ligne.nom, lot.corps(maintenantMs, heureMs = 0))
            expedition.recevoir(lot, ReponseAuthentifiee.SansObjet, maintenantMs)

            verifier(ligne.nom, "l'état", expedition.etat, if (ligne.etat == EtatReseau.Stable) EtatReseau.Stable else EtatReseau.Coupe)
            verifier(ligne.nom, "une perte", expedition.perteADire, ligne.perte)
            verifier(ligne.nom, "ce qui reste", expedition.prendreLot(maintenantMs)?.let(::secondes), ligne.reste)
            verifier(ligne.nom, "aucune boucle", expedition.rappelMs, null)
        }
    }

    // ─── L'espacement ─────────────────────────────────────────────────────────────────────────

    @Test
    fun les_reessais_du_meme_lot_s_espacent_de_1_a_30_s_et_un_succes_les_remet_a_zero() {
        ajouter(0)
        val lot = prendre(0)
        ajouter(1)
        var maintenantMs = 2_000L
        for (delaiMs in listOf(1_000L, 2_000L, 4_000L, 8_000L, 16_000L, 30_000L, 30_000L)) {
            echouer(maintenantMs)
            assertNull("avant $delaiMs", expedition.prendreLot(maintenantMs + delaiMs - 1))
            maintenantMs += delaiMs
            val reessai = expedition.prendreLot(maintenantMs)!!.also { lotEnVol = it }
            assertEquals("à $delaiMs", identifiant(lot), identifiant(reessai))
            assertEquals("la position neuve attend derrière", listOf(0L), secondes(reessai))
        }

        appliquer(lotEnVol!!, maintenantMs)

        assertEquals(EtatReseau.Stable, expedition.etat)
        assertNull(expedition.echec)
        assertEquals("la file reprend", listOf(1L), secondes(expedition.prendreLot(maintenantMs)!!.also { lotEnVol = it }))
        echouer(maintenantMs)
        assertEquals(maintenantMs + 1_000, expedition.rappelMs)
    }

    @Test
    fun un_429_n_efface_pas_un_echec_constate_et_ne_retarde_pas_la_coupure() {
        ajouter(0)
        prendre(0)
        echouer(0)
        prendre(1)

        expedition.recevoir(lotEnVol!!, trop(delaiS = 600), 1_000)

        assertEquals(EtatReseau.Instable to Issue.PasDeReseau, expedition.etat to expedition.echec)
        assertEquals("à la coupure, avant la fin du Retry-After", FENETRE_MS, expedition.rappelMs)
        assertNull(expedition.prendreLot(FENETRE_MS))
        assertEquals(EtatReseau.Coupe, expedition.etat)
        ajouter(301)
        assertNull("le Retry-After tient en coupure", expedition.prendreLot(600_999))
    }

    // ─── « Réessayer » ────────────────────────────────────────────────────────────────────────

    @Test
    fun reessayer_court_circuite_l_espacement() {
        ajouter(0)
        val lot = prendre(0)
        repeat(6) {
            echouer(it * 100L)
            expedition.reessayer()
            assertEquals("au réessai $it", identifiant(lot), identifiant(expedition.prendreLot(it * 100L + 1)!!))
        }
    }

    @Test
    fun reessayer_attend_la_fin_d_un_Retry_After() {
        ajouter(0)
        prendre(0)
        expedition.recevoir(lotEnVol!!, trop(delaiS = 7), 1_000)

        expedition.reessayer()

        assertNull(expedition.prendreLot(7_999))
        prendre(8)
    }

    @Test
    fun reessayer_ne_lance_pas_un_second_lot() {
        ajouter(0)
        prendre(0)
        ajouter(1)

        repeat(5) { expedition.reessayer() }

        assertNull(expedition.prendreLot(60_000))
        assertNull(expedition.rappelMs)
    }

    // ─── La coupure ───────────────────────────────────────────────────────────────────────────

    @Test
    fun a_5_min_d_echec_la_file_est_videe_et_une_perte_reste_a_dire() {
        ajouter(0)
        prendre(0)
        ajouter(1)
        echouer(2_000)

        assertNull("jamais un réessai hors délai", expedition.prendreLot(FENETRE_MS))

        assertEquals(EtatReseau.Coupe to Issue.PasDeReseau, expedition.etat to expedition.echec)
        assertNull("plus rien à envoyer", expedition.rappelMs)
        assertTrue(expedition.perteADire)
        expedition.accuserPerte()
        assertFalse(expedition.perteADire)
    }

    @Test
    fun la_coupure_se_compte_depuis_la_plus_ancienne_position_attente_du_groupement_comprise() {
        ajouter(0)
        appliquer(prendre(0))
        ajouter(1)
        prendre(60)
        echouer(62_000)

        // Les réessais, puis la coupure entre deux d'entre eux, 5 min après la position et non après
        // l'échec.
        var rappelMs = expedition.rappelMs!!
        while (rappelMs < 301_000) {
            lotEnVol = expedition.prendreLot(rappelMs)
            echouer(rappelMs)
            assertEquals(EtatReseau.Instable, expedition.etat)
            assertTrue("jamais une boucle sans attente", expedition.rappelMs!! > rappelMs)
            rappelMs = expedition.rappelMs!!
        }

        assertEquals(301_000L, rappelMs)
        assertNull(expedition.prendreLot(301_000))
        assertEquals(EtatReseau.Coupe, expedition.etat)
    }

    @Test
    fun aucune_position_ne_part_a_5_min_d_age_quel_que_soit_le_rythme_des_appels() {
        for (panne in listOf(1L, 40L, 59L, 60L, 200L)) {
            for (pas in listOf(1L, 7L, 30L, 600L)) {
                expedition = Expedition { }
                for (seconde in 0L..1_800) {
                    ajouter(seconde)
                    if (seconde % pas != 0L) continue
                    val lot = expedition.prendreLot(seconde * 1_000) ?: continue
                    val ageMs = seconde * 1_000 - instants(lot).first()
                    assertTrue("panne à $panne s, pas de $pas s : $ageMs ms à $seconde s", ageMs < FENETRE_MS)
                    lotEnVol = lot
                    if (seconde < panne) appliquer(lot, seconde * 1_000) else echouer(seconde * 1_000)
                }
                assertEquals("panne à $panne s, pas de $pas s", EtatReseau.Coupe, expedition.etat)
            }
        }
    }

    @Test
    fun un_echec_rendu_apres_5_min_coupe_aussitot() {
        ajouter(0)
        prendre(0)

        echouer(600_000)

        assertEquals(EtatReseau.Coupe, expedition.etat)
        assertTrue(expedition.perteADire)
    }

    @Test
    fun un_releve_qui_arrive_apres_5_min_d_echec_n_entre_pas_dans_la_file_perdue() {
        ajouter(0)
        prendre(0)
        echouer(0)

        ajouter(600)

        assertEquals(EtatReseau.Coupe, expedition.etat)
        assertEquals("l'essai suivant", listOf(600L), secondes(prendre(600)))
    }

    @Test
    fun un_silence_ou_un_429_n_est_jamais_une_coupure() {
        for (avec429 in listOf(false, true)) {
            expedition = Expedition { journal += it }
            journal.clear()
            ajouter(0)
            if (avec429) expedition.recevoir(prendre(0), trop(delaiS = 60), 0) else appliquer(prendre(0))
            ajouter(100)
            ajouter(250)

            // Le téléphone dort jusqu'à 500 s sans rien demander.
            val lot = expedition.prendreLot(500_000)!!

            assertEquals("les points de plus de 5 min ne partent pas", listOf(250L), secondes(lot))
            assertEquals(EtatReseau.Stable, expedition.etat)
            assertFalse(expedition.perteADire)
            assertEquals("journalisé une fois, sans position", 1, journal.size)
        }
    }

    @Test
    fun un_lot_fige_sous_429_part_allege_de_ses_points_trop_vieux() {
        ajouter(0)
        ajouter(200)
        val lot = prendre(200)
        expedition.recevoir(lot, trop(delaiS = 60), 200_000)

        val reessai = expedition.prendreLot(400_000)!!

        assertEquals(identifiant(lot), identifiant(reessai))
        assertEquals(listOf(200L), secondes(reessai))
    }

    // ─── En coupure ───────────────────────────────────────────────────────────────────────────

    @Test
    fun en_coupure_seul_le_dernier_releve_meme_immobile_sert_d_essai() {
        couper()
        ajouter(301)
        ajouter(302)
        ajouter(303, immobile = true)

        val essai = prendre(303)
        assertEquals(listOf(303L), secondes(essai))
        echouer(303_000)
        assertEquals("sans relevé neuf, le même", identifiant(essai), identifiant(prendre(400)))

        ajouter(401)
        echouer(402_000)
        val suivant = prendre(500)
        assertEquals("le relevé arrivé pendant le vol remplace l'essai", listOf(401L), secondes(suivant))
        assertNotEquals(identifiant(essai), identifiant(suivant))
        assertEquals(EtatReseau.Coupe, expedition.etat)
    }

    @Test
    fun un_essai_de_plus_de_5_min_ne_part_pas() {
        couper()
        ajouter(301)

        assertNull(expedition.prendreLot(601_000))
        assertNull(expedition.rappelMs)
    }

    @Test
    fun en_coupure_les_essais_suivent_l_espacement_sans_attendre_le_groupement() {
        couper()
        val departs = mutableListOf<Long>()
        for (seconde in 301L..500) {
            ajouter(seconde)
            expedition.prendreLot(seconde * 1_000)?.let {
                departs += seconde
                assertEquals("le dernier relevé", listOf(seconde), secondes(it))
                lotEnVol = it
                echouer(seconde * 1_000)
            }
        }
        assertEquals("1 s, puis le double, jusqu'à 30 s", listOf(301L, 303, 307, 315, 331, 361, 391, 421, 451, 481), departs)
    }

    @Test
    fun un_succes_en_coupure_retablit_le_reseau_et_la_file_reprend() {
        couper()
        ajouter(301)
        val essai = prendre(301)
        ajouter(302)

        assertEquals("LotApplique(301000, 7, corps)", decrire(expedition.recevoir(essai, succes(7), 302_000)))

        assertEquals(EtatReseau.Stable to null, expedition.etat to expedition.echec)
        assertTrue("la perte reste à dire", expedition.perteADire)
        ajouter(303)
        assertEquals(listOf(302L, 303L), secondes(prendre(361)))
        echouer(361_000)
        assertEquals("l'espacement est revenu à 1 s", 362_000L, expedition.rappelMs)
        assertEquals("un nouvel épisode commence instable", EtatReseau.Instable, expedition.etat)
    }

    @Test
    fun immobile_rien_ne_suit_l_essai_qui_retablit_le_reseau() {
        couper()
        ajouter(301, immobile = true)
        val essai = prendre(301)
        ajouter(302, immobile = true)

        appliquer(essai, 302_000)

        assertNull(expedition.prendreLot(400_000))
        assertNull(expedition.rappelMs)
    }

    @Test
    fun une_perte_se_dit_une_fois_par_episode() {
        couper()
        expedition.accuserPerte()
        for (seconde in 301L..1_000) {
            ajouter(seconde)
            expedition.prendreLot(seconde * 1_000)?.let {
                lotEnVol = it
                echouer(seconde * 1_000)
            }
        }
        assertNull("le dernier essai a vieilli", expedition.prendreLot(1_400_000))
        assertFalse("le même épisode", expedition.perteADire)

        ajouter(1_401)
        appliquer(prendre(1_401), 1_401_000)
        ajouter(1_500)
        prendre(1_500)
        echouer(1_500_000)
        assertNull(expedition.prendreLot(1_800_000))
        assertTrue("le suivant", expedition.perteADire)
    }

    // ─── Un lot refusé, la fin ────────────────────────────────────────────────────────────────

    @Test
    fun un_refus_de_l_api_n_abandonne_que_son_lot_et_prouve_le_reseau() {
        ajouter(0)
        val lot = prendre(0)
        ajouter(1)
        echouer(1_000)
        prendre(2)

        val suite = expedition.recevoir(lot, refus("requete_invalide"), 2_000)

        assertEquals("LotAbandonne(0)", decrire(suite))
        assertEquals(EtatReseau.Stable to null, expedition.etat to expedition.echec)
        assertFalse(expedition.perteADire)
        assertEquals(listOf("lot abandonné : requete_invalide"), journal)
        assertEquals("ce qui attendait derrière", listOf(1L), secondes(prendre(60)))
    }

    @Test
    fun la_fin_de_la_partie_ou_de_la_session_n_est_jamais_une_perte() {
        for (reponse in listOf(refus("aucune_partie_active"), ReponseAuthentifiee.SansJeton(ReponseJeton.AucuneSession))) {
            expedition = Expedition { }
            couper()
            ajouter(301)

            expedition.recevoir(prendre(301), reponse, 301_000)

            assertFalse(expedition.perteADire)
            assertEquals(EtatReseau.Stable, expedition.etat)
        }
    }

    @Test
    fun une_perte_d_avant_la_mort_du_processus_reste_a_dire_jusqu_a_son_accuse() {
        expedition = Expedition(perteADire = true) { }
        ajouter(0)
        appliquer(prendre(0))
        assertTrue("un lot appliqué ne l'efface pas", expedition.perteADire)

        expedition.accuserPerte()

        assertFalse(expedition.perteADire)
    }

    @Test
    fun une_mise_a_jour_requise_garde_la_perte_a_dire() {
        couper()
        ajouter(301)

        expedition.recevoir(prendre(301), ReponseAuthentifiee.SansJeton(ReponseJeton.MiseAJourRequise), 301_000)

        assertTrue(expedition.perteADire)
    }

    @Test
    fun vider_rend_la_file_neuve_et_la_reponse_du_lot_en_vol_sans_effet() {
        couper()
        ajouter(301)
        val enVol = prendre(301)
        ajouter(302)

        expedition.vider()

        assertEquals(EtatReseau.Stable to null, expedition.etat to expedition.echec)
        assertFalse(expedition.perteADire)
        assertNull(expedition.prendreLot(400_000))
        // Une autre partie commence, son premier lot en vol quand revient celui de la première.
        ajouter(401)
        val neuf = prendre(401)
        for (reponse in listOf(succes(7), refus("aucune_partie_active"), panne())) {
            assertEquals("Rien", decrire(expedition.recevoir(enVol, reponse, 402_000)))
        }
        assertNull("le lot neuf reste en vol", expedition.prendreLot(500_000))
        echouer(402_000)
        assertEquals("l'espacement repart de 1 s", 403_000L, expedition.rappelMs)
        assertEquals(identifiant(neuf), identifiant(prendre(403)))
    }

    @Test
    fun apres_vider_rien_ne_retient_le_premier_lot_de_la_partie_suivante() {
        val retenues = mapOf<String, (Lot) -> Unit>(
            "le groupement" to { lot -> appliquer(lot) },
            "l'espacement" to { _ -> echouer(0) },
            "un Retry-After" to { lot -> expedition.recevoir(lot, trop(delaiS = 60), 0) },
        )
        for ((nom, retenir) in retenues) {
            expedition = Expedition { }
            ajouter(0)
            retenir(prendre(0))

            expedition.vider()
            expedition.ajouter(releve(500), 500)

            assertEquals(nom, listOf(500L), expedition.prendreLot(500)?.let(::instants))
        }
    }

    @Test
    fun une_reponse_rendue_deux_fois_ne_compte_qu_une() {
        ajouter(0)
        val lot = prendre(0)
        echouer(0)

        assertEquals("Rien", decrire(expedition.recevoir(lot, succes(7), 100)))
        assertEquals(EtatReseau.Instable, expedition.etat)
    }

    @Test
    fun aucun_texte_ne_porte_une_coordonnee_ni_une_tuile() {
        val tuile = 0x8a1fb4662b17fffL
        ajouter(0)
        ajouter(400)
        val lot = prendre(400)
        val suite = expedition.recevoir(lot, succes(1, tuile.toString(16)), 400_000)
        ajouter(460)
        val abandon = expedition.recevoir(prendre(460), refus("requete_invalide"), 460_000)

        assertEquals("les deux lignes du journal", 2, journal.size)
        for (texte in journal + listOf(expedition, lot, suite, abandon).map { it.toString() }) {
            for (secret in listOf("48.86745", "2.3635", tuile.toString(), tuile.toString(16))) {
                assertFalse(texte, texte.contains(secret))
            }
        }
    }

    // ─── Le banc ──────────────────────────────────────────────────────────────────────────────

    private var lotEnVol: Lot? = null

    private fun releve(instantMs: Long, immobile: Boolean = false) =
        Releve(fabriquee(instantMs), tuile = 0x8a1fb4662b17fffL, immobile = immobile)

    private fun ajouter(seconde: Long, immobile: Boolean = false) =
        expedition.ajouter(releve(seconde * 1_000, immobile), seconde * 1_000)

    private fun prendre(seconde: Long): Lot =
        checkNotNull(expedition.prendreLot(seconde * 1_000)) { "aucun lot à $seconde s" }.also { lotEnVol = it }

    private fun appliquer(lot: Lot, maintenantMs: Long = 0) {
        assertEquals("LotApplique(${lot.dernierInstantMs}, 1, corps)", decrire(expedition.recevoir(lot, succes(1), maintenantMs)))
    }

    private fun echouer(maintenantMs: Long) {
        assertEquals("Rien", decrire(expedition.recevoir(lotEnVol!!, panne(), maintenantMs)))
    }

    // Une position à 0 s, jamais envoyée : la coupure à 5 min, un seul échec constaté, et la
    // perte qu'elle laisse à dire.
    private fun couper() {
        ajouter(0)
        prendre(0)
        echouer(298_000)
        assertNull(expedition.prendreLot(FENETRE_MS))
        assertEquals(EtatReseau.Coupe, expedition.etat)
        assertTrue(expedition.perteADire)
    }

    private fun decrire(suite: Suite) = when (suite) {
        is Suite.LotApplique -> "LotApplique(${suite.dernierInstantMs}, ${suite.tuiles}, ${if (suite.corps.has("captures")) "corps" else "?"})"
        is Suite.LotAbandonne -> "LotAbandonne(${suite.dernierInstantMs})"
        Suite.PartieFinie -> "PartieFinie"
        Suite.SessionFinie -> "SessionFinie"
        Suite.MiseAJourRequise -> "MiseAJourRequise"
        Suite.Rien -> "Rien"
    }

    private fun verifier(ligne: String, quoi: String, vu: Any?, attendu: Any?) =
        ecarts.checkThat("$ligne, $quoi", vu, equalTo(attendu))

    // À l'horloge et à l'heure zéro, `recorded_at` est l'instant de la position.
    private fun instants(lot: Lot): List<Long> = lot.corps(maintenantMs = 0, heureMs = 0)!!.getJSONArray("points").run {
        List(length()) { Instant.parse(getJSONObject(it).getString("recorded_at")).toEpochMilli() }
    }

    private fun secondes(lot: Lot) = instants(lot).map { it / 1_000 }

    private fun identifiant(lot: Lot) = lot.corps(0, 0)!!.getString("id")

    private companion object {
        /** 5 min : la fenêtre hors ligne (cadrage §10.1). */
        const val FENETRE_MS = 300_000L

        val STABLE = EtatReseau.Stable to null

        fun succes(tuiles: Int, cellule: String = "8a1fb4662b17fff") = ReponseAuthentifiee.Recue(
            Echange(
                Issue.Succes,
                JSONObject("""{"captures":[{"cell":"$cellule","captured_at":"2026-12-29T10:00:00Z"}],"trop_rapide":false,"tuiles":$tuiles,"score":100}"""),
            ),
        )

        fun panne() = ReponseAuthentifiee.Recue(Echange(Issue.PasDeReseau))

        fun trop(delaiS: Int) = ReponseAuthentifiee.Recue(Echange(Issue.TropDeRequetes, raison = "trop_de_requetes", delaiSecondes = delaiS))

        fun refus(code: String) = ReponseAuthentifiee.Recue(Echange(Issue.AutreStatut, raison = code))
    }
}
