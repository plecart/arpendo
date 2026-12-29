package com.arpendo.capture

import org.json.JSONObject
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Rule
import org.junit.Test
import org.junit.rules.TemporaryFolder
import java.io.IOException

/** L'envoi d'un lot, du fil du moteur à celui des envois, et retour. */
class EnvoisTest {

    @get:Rule
    val dossier = TemporaryFolder()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    private val filDesEnvois = Fil()
    private val filDuMoteur = Fil()
    private val journal = mutableListOf<String>()

    // Ce qui se passe, dans l'ordre : la veille prise et rendue, la réponse reçue.
    private val faits = mutableListOf<String>()
    private val veille = object : Veille {
        override fun prendre() {
            faits += "veille prise"
        }

        override fun rendre() {
            faits += "veille rendue"
        }
    }

    private val lot = Lot(listOf(fabriquee(1_000)))

    private fun envois(session: () -> Session) = Envois(
        filDesEnvois, filDuMoteur, session,
        maintenantMs = { 61_000 }, heureMs = { 1_798_500_061_000 },
        veille, journal::add,
    ) { recu, reponse ->
        assertEquals(lot, recu)
        faits += (reponse as? ReponseAuthentifiee.Recue)?.echange?.issue?.name ?: "sans jeton"
    }

    private fun session(): Session {
        val magasin = Magasin(dossier.root, ChiffreFactice()).apply { ecrire(SessionStockee(serveur.racine, "rafraichissement")) }
        return Session(magasin, { ClientHttp(it, 1, { true }) }, { 0L })
    }

    @Test
    fun le_lot_part_sur_le_fil_des_envois_et_sa_reponse_revient_sur_celui_du_moteur() {
        serveur.suivantes += ReponseScriptee(200, """{"access_token":"jeton","expires_in":900}""")
        val session = session()

        envois { session }.envoyer(lot)
        assertEquals("rien avant le fil des envois", 0, serveur.requetes.size)
        filDesEnvois.avancer()
        assertEquals("la réponse attend le moteur", listOf("veille prise"), faits)
        filDuMoteur.avancer()

        assertEquals(listOf("veille prise", "Succes", "veille rendue"), faits)
        val requete = serveur.requetes.last()
        assertEquals("POST /v1/positions", "${requete.methode} ${requete.chemin}")
        assertEquals("2026-12-28T23:21:01.000Z", JSONObject(requete.corps.toString(Charsets.UTF_8)).getString("sent_at"))
    }

    @Test
    fun toute_exception_de_l_envoi_rend_serveur_injoignable_et_se_dit_par_sa_classe() {
        for (exception in listOf(IOException("secret"), IllegalStateException("secret"))) {
            faits.clear()
            journal.clear()

            envois { throw exception }.envoyer(lot)
            Fil.toutAvancer(filDesEnvois, filDuMoteur)

            assertEquals(listOf("veille prise", "ServeurInjoignable", "veille rendue"), faits)
            assertEquals(listOf("lot non envoyé : ${exception.javaClass.name}"), journal)
            assertFalse(journal.any { "secret" in it })
        }
    }
}
