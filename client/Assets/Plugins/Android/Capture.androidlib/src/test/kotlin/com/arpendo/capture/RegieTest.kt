package com.arpendo.capture

import com.uber.h3core.H3Core
import org.hamcrest.CoreMatchers.equalTo
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.io.File
import java.io.IOException

/**
 * La régie de `:capture`, sur des fils que le test fait avancer : la vraie session, le vrai moteur et la
 * vraie vie du service ; le téléphone, le service du système et Unity sont simulés.
 */
class RegieTest {

    @get:Rule
    val dossier = TemporaryFolder()

    @get:Rule
    val ecarts = ErrorCollector()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    private val filSession = Fil()
    private val filDuMoteur = Fil()
    private val filDesEnvois = Fil()
    private val filPrincipal = Fil()

    private val journal = mutableListOf<String>()

    // Ce que voit le système : le service demandé, au premier plan, arrêté.
    private val service = mutableListOf<String>()

    // Ce qu'Unity reçoit : « nature » ou « nature(raison) » d'un événement, « id:nature » d'une réponse.
    private val unity = mutableListOf<String>()
    private val demandeur = Demandeur { id, courrier ->
        val raison = courrier.valeurs[Cle.RAISON]?.let { "($it)" } ?: ""
        unity.add((if (id == SANS_DEMANDE) "" else "$id:") + Nature.de(courrier.what) + raison)
    }

    private var localisation = Localisation.Toujours
    private var panneDuDisque: IOException? = null
    private var panneDeH3: LinkageError? = null
    private var constructions = 0

    private lateinit var telephone: FauxTelephone
    private lateinit var vie: VieDuService
    private lateinit var regie: Regie
    private lateinit var moteur: Moteur
    private var session: Session? = null

    private val magasinDePartie get() = MagasinDePartie(dossier.root, journal::add)
    private val partieGardee get() = File(dossier.root, "partie").exists()

    // Un processus :capture neuf, sur le même disque.
    @Before
    fun lancer() {
        session = null
        constructions = 0
        telephone = FauxTelephone(dossier.root)
        service.clear()
        unity.clear()
        journal.clear()
        vie = VieDuService(
            object : ServiceDuSysteme {
                override fun demander() = noter("demandé")
                override fun passerAuPremierPlan(texte: String) = noter("au premier plan")
                override fun afficher(texte: String) = Unit
                override fun arreter() = noter("arrêté")
                private fun noter(geste: String) {
                    service += geste
                }
            },
            { localisation },
            refuser = { regie.serviceRefuse() },
            reprendre = { regie.reprendre(parLeSysteme = true) { if (!it) filPrincipal.execute(vie::sansReprise) } },
            journal::add,
        )
        regie = Regie(
            filSession, filDuMoteur, filDesEnvois, ::session, magasinDePartie, { localisation }, telephone::heureMs, journal::add,
        ) { ecouteur ->
            constructions++
            panneDeH3?.let { throw it }
            // Le téléphone simulé, sauf les envois, et la notification, qui fait vivre le service.
            val envois = Envois(filDesEnvois, filDuMoteur, ::session, telephone::maintenantMs, telephone::heureMs, VEILLE, journal::add) { lot, reponse ->
                moteur.recevoir(lot, reponse)
            }
            val appareil = object : Appareil by telephone {
                override fun envoyer(lot: Lot) = envois.envoyer(lot)
                override fun afficher(texte: String) = filPrincipal.execute { vie.afficher(texte) }
                override fun arreter() {
                    telephone.arreter()
                    filPrincipal.execute(vie::arreter)
                }
            }
            Moteur(appareil, ecouteur, TUILES, magasinDePartie, journal::add).also { moteur = it }
        }
    }

    private fun session(): Session {
        panneDuDisque?.let { throw it }
        return session ?: Session(
            Magasin(dossier.root, ChiffreFactice()), { ClientHttp(it, 1, { true }) }, telephone::heureMs, surFin = { regie.sessionFinie() },
        ).also { session = it }
    }

    private fun connecter() = Magasin(dossier.root, ChiffreFactice()).ecrire(SessionStockee(serveur.racine, "rafraichissement"))

    private fun garderUnePartie(dureeMs: Long = HEURE) = magasinDePartie.ecrire(PartieGardee("partie-secrete", telephone.heureMs + dureeMs))

    private fun avancer() = Fil.toutAvancer(filSession, filDuMoteur, filDesEnvois, filPrincipal)

    private fun demander(demande: Courrier) {
        regie.recevoir(demande.what, demande, demandeur)
        avancer()
    }

    private fun demanderLaCapture() =
        demander(Courrier(Nature.DEMANDE_CAPTURE, mapOf("partie" to "partie-secrete", "fin" to telephone.heureMs + HEURE)))

    private fun premierPlan(oui: Boolean) = demander(Courrier(Nature.DEMANDE_PREMIER_PLAN, mapOf("premier_plan" to oui)))

    private fun reprendreParLeSysteme(): Boolean {
        var repartie: Boolean? = null
        regie.reprendre(parLeSysteme = true) { repartie = it }
        avancer()
        return checkNotNull(repartie) { "la suite n'a pas été appelée" }
    }

    // ─── La demande d'Unity ───────────────────────────────────────────────────────────────────

    @Test
    fun demandee_par_unity_la_capture_demande_le_service() {
        connecter()
        demander(Courrier(Nature.DEMANDE_ABONNEMENT))
        demanderLaCapture()

        assertEquals(listOf("10:FAIT", "ETAT_RESEAU", "6:FAIT"), unity)
        assertEquals(listOf("demandé"), service)
        assertTrue(partieGardee)
    }

    @Test
    fun sans_autorisation_rien_ne_demarre_unity_l_apprend_et_la_partie_reste_gardee() {
        connecter()
        localisation = Localisation.Refusee
        demander(Courrier(Nature.DEMANDE_ABONNEMENT))

        demanderLaCapture()

        assertEquals(listOf("10:FAIT", "ETAT_RESEAU", "6:FAIT", "CAPTURE_ARRETEE(Autorisation)"), unity)
        assertEquals(emptyList<String>(), service)
        assertEquals("le GPS est arrêté", null, telephone.reglages.last())
        assertTrue(partieGardee)
    }

    @Test
    fun sans_h3_les_demandes_de_la_capture_echouent_et_la_session_repond_encore() {
        for (panne in listOf(UnsatisfiedLinkError("secret"), NoClassDefFoundError("secret"))) {
            lancer()
            panneDeH3 = panne
            demanderLaCapture()
            demander(Courrier(Nature.DEMANDE_JETON_ACCES, mapOf("forcer" to false)))
            ecarts.checkThat("$panne", unity, equalTo(listOf("6:ECHEC", "3:AUCUNE_SESSION")))
            ecarts.checkThat("$panne", journal.first(), equalTo("moteur indisponible : ${panne.javaClass.name}"))

            panneDeH3 = null
            demanderLaCapture()
            ecarts.checkThat("$panne, guérie", unity.last(), equalTo("6:FAIT"))
        }
    }

    // ─── La reprise ───────────────────────────────────────────────────────────────────────────

    @Test
    fun par_le_systeme_la_partie_gardee_ne_repart_qu_en_cours_avec_session_et_toujours_autoriser() {
        class Cas(val nom: String, val attendu: Boolean, val session: Boolean = true, val dureeMs: Long? = HEURE, val autorisee: Localisation = Localisation.Toujours)
        val cas = listOf(
            Cas("tout y est", true),
            Cas("pendant l'utilisation", false, autorisee = Localisation.PendantLUtilisation),
            Cas("refusée", false, autorisee = Localisation.Refusee),
            Cas("sans session", false, session = false),
            Cas("sans partie", false, dureeMs = null),
            Cas("finie", false, dureeMs = 0),
        )
        for (c in cas) {
            dossier.root.listFiles()?.forEach { it.delete() }
            lancer()
            if (c.session) connecter()
            c.dureeMs?.let { garderUnePartie(it) }
            localisation = c.autorisee

            ecarts.checkThat(c.nom, reprendreParLeSysteme(), equalTo(c.attendu))
            ecarts.checkThat(c.nom, service, equalTo(if (c.attendu) listOf("demandé") else emptyList()))
            ecarts.checkThat("${c.nom} : le moteur ne se construit que pour repartir", constructions, equalTo(if (c.attendu) 1 else 0))
            ecarts.checkThat("${c.nom} : seule la fin efface la partie", partieGardee, equalTo((c.dureeMs ?: 0) > 0))
        }
    }

    @Test
    fun le_journal_de_la_reprise_ne_porte_pas_la_partie() {
        connecter()
        garderUnePartie()
        reprendreParLeSysteme()

        assertEquals(listOf("reprise : oui, session true, localisation Toujours"), journal)
    }

    @Test
    fun une_session_illisible_vaut_une_session_absente() {
        garderUnePartie()
        panneDuDisque = IOException("secret")

        assertFalse(reprendreParLeSysteme())
        assertEquals("reprise : session illisible, java.io.IOException", journal.first())
    }

    @Test
    fun au_premier_plan_une_partie_gardee_repart_des_pendant_l_utilisation() {
        connecter()
        garderUnePartie()
        localisation = Localisation.PendantLUtilisation

        premierPlan(false)
        assertEquals("à l'arrière-plan, rien ne repart", emptyList<String>(), service)
        premierPlan(true)

        assertEquals(listOf("demandé"), service)
        assertEquals("au premier plan", 1_000L, telephone.reglages.last())
    }

    // :capture tué app ouverte : le système relance le service, qui n'a pas le droit de reprendre, et Unity
    // se relie. L'ordre des deux n'est pas garanti.
    @Test
    fun tuee_app_ouverte_pendant_l_utilisation_la_capture_reprend_quel_que_soit_l_ordre() {
        connecter()
        garderUnePartie()
        localisation = Localisation.PendantLUtilisation
        val relance = {
            vie.demarre()
            avancer()
        }
        val premierPlan = { premierPlan(true) }
        for ((cas, ordre) in mapOf("relance d'abord" to listOf(relance, premierPlan), "premier plan d'abord" to listOf(premierPlan, relance))) {
            lancer()

            ordre.forEach { it() }
            // Le système démarre le service demandé.
            if ("demandé" in service) vie.demarre()
            avancer()

            ecarts.checkThat(cas, service.last(), equalTo("au premier plan"))
            ecarts.checkThat(cas, telephone.reglages.last(), equalTo(1_000L))
            ecarts.checkThat(cas, telephone.arrets, equalTo(0))
        }
    }

    @Test
    fun la_capture_en_cours_n_est_pas_rejouee_au_retour_au_premier_plan() {
        connecter()
        demanderLaCapture()
        vie.demarre()

        premierPlan(true)

        assertEquals(listOf("demandé", "au premier plan"), service)
        assertEquals(1, constructions)
        assertEquals(0, telephone.arrets)
    }

    // Sa fin se lit à l'heure du serveur, que le moteur connaît : celle du téléphone l'effacerait à tort.
    @Test
    fun un_telephone_en_avance_n_efface_pas_la_partie_en_cours() {
        connecter()
        demanderLaCapture()
        val datee = ReponseAuthentifiee.Recue(Echange(Issue.ErreurServeur, raison = "panne", dateServeurMs = telephone.vraieHeureMs))
        moteur.recevoir(Lot(listOf(fabriquee(telephone.maintenantMs))), datee)
        telephone.avanceMs = 2 * HEURE

        premierPlan(true)

        assertTrue(partieGardee)
        assertEquals("la capture continue", 0, telephone.arrets)
    }

    @Test
    fun le_service_relance_par_le_systeme_reprend_ou_s_arrete() {
        connecter()
        vie.demarre()
        avancer()
        assertEquals("sans partie", listOf("arrêté"), service)

        garderUnePartie()
        service.clear()
        vie.demarre()
        avancer()
        assertEquals("avec sa partie", listOf("au premier plan"), service)
    }

    @Test
    fun le_reveil_constate_la_fin_et_rend_le_recepteur() {
        connecter()
        demander(Courrier(Nature.DEMANDE_ABONNEMENT))
        demanderLaCapture()
        telephone.maintenantMs += HEURE
        val faits = mutableListOf<String>()

        regie.reveiller { faits += unity.last() }
        avancer()

        assertEquals("l'arrêt d'abord", listOf("CAPTURE_ARRETEE(Fin)"), faits)
    }

    // ─── La fin de la session ─────────────────────────────────────────────────────────────────

    @Test
    fun la_deconnexion_arrete_la_capture_efface_la_partie_et_le_dit() {
        connecter()
        demander(Courrier(Nature.DEMANDE_ABONNEMENT))
        demanderLaCapture()
        vie.demarre()

        demander(Courrier(Nature.DEMANDE_DECONNEXION))

        assertEquals("CAPTURE_ARRETEE(Session)", unity.single { it.startsWith("CAPTURE_ARRETEE") })
        assertEquals("arrêté", service.last())
        assertFalse(partieGardee)
        assertFalse("rien ne repart", reprendreParLeSysteme())
    }

    @Test
    fun une_session_illisible_au_lancement_efface_la_partie_sans_construire_le_moteur() {
        connecter()
        garderUnePartie()
        File(dossier.root, "session").writeBytes(ByteArray(64))

        assertFalse(reprendreParLeSysteme())

        assertFalse(partieGardee)
        assertEquals(0, constructions)
    }

    // ─── Le réseau, la liaison ────────────────────────────────────────────────────────────────

    @Test
    fun le_reseau_revenu_leve_l_attente_de_la_session_avant_de_renvoyer_le_lot() {
        connecter()
        demanderLaCapture()
        serveur.reponse = ReponseScriptee(503)
        moteur.position(fabriquee(telephone.maintenantMs))
        avancer()
        assertEquals("le jeton manque, le lot attend", listOf("/v1/auth/refresh"), serveur.requetes.map { it.chemin })

        serveur.suivantes += ReponseScriptee(200, """{"access_token":"jeton","expires_in":900}""")
        serveur.suivantes += ReponseScriptee(200, """{"captures":[],"trop_rapide":false,"tuiles":1,"score":100}""")
        regie.reseauRevenu()
        avancer()

        assertEquals(listOf("/v1/auth/refresh", "/v1/positions"), serveur.requetes.drop(1).map { it.chemin })
    }

    @Test
    fun delie_unity_ne_recoit_plus_rien_et_l_app_n_est_plus_au_premier_plan() {
        connecter()
        demander(Courrier(Nature.DEMANDE_ABONNEMENT))
        premierPlan(true)
        demanderLaCapture()
        unity.clear()

        regie.delier()
        avancer()
        regie.sessionFinie()
        val reglage = telephone.reglages.last()
        avancer()

        assertEquals(30_000L, reglage)
        assertEquals(emptyList<String>(), unity)
    }

    @Test
    fun sans_moteur_ni_le_reseau_ni_la_deliaison_n_en_construit_un() {
        regie.reseauRevenu()
        regie.delier()
        regie.serviceRefuse()
        var rendu = false
        regie.reveiller { rendu = true }
        avancer()

        assertTrue("le récepteur du réveil est rendu", rendu)
        assertEquals(0, constructions)
        assertEquals(0, serveur.requetes.size)
    }

    private companion object {
        const val HEURE = 3_600_000L
        val TUILES = Tuiles(H3Core.newInstance())
        val VEILLE = object : Veille {
            override fun prendre() = Unit
            override fun rendre() = Unit
        }
    }
}
