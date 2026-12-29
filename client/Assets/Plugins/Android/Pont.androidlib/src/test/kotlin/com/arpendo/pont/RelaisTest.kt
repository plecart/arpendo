package com.arpendo.pont

import org.junit.Assert.assertEquals
import org.junit.Test

/**
 * Le relais vers `:capture`, hors d'Android : les identifiants des demandes, leur attente, leur
 * renvoi après une mort de `:capture`, chaque réponse à son rappel ; l'abonnement et l'annonce, redits
 * à chaque liaison, et chaque événement à l'abonné.
 */
class RelaisTest {

    private val relais = Relais()

    // Ce qui part vers :capture, « id:what », et ce que reçoit chaque rappel, « demande ← what ».
    private val envois = mutableListOf<String>()
    private val recus = mutableListOf<String>()

    private fun relier() = relais.relier { id, courrier -> envois += "$id:${courrier.what}" }

    private fun demander(nom: String, what: Int) = relais.demander(Courrier(what)) { recus += "$nom ← ${it.what}" }

    @Test
    fun deux_demandes_en_vol_recoivent_chacune_sa_reponse_quel_qu_en_soit_l_ordre() {
        relier()
        demander("nonce", 1)
        demander("jeton", 3)

        relais.recevoir(2, Courrier(103))
        relais.recevoir(1, Courrier(101))

        assertEquals(listOf("1:1", "2:3"), envois)
        assertEquals(listOf("jeton ← 103", "nonce ← 101"), recus)
    }

    @Test
    fun une_reponse_d_identifiant_inconnu_ou_deja_servi_est_ignoree() {
        relier()
        demander("jeton", 3)

        relais.recevoir(7, Courrier(109))
        relais.recevoir(1, Courrier(103))
        relais.recevoir(1, Courrier(104))

        assertEquals(listOf("jeton ← 103"), recus)
    }

    @Test
    fun les_demandes_faites_avant_la_liaison_partent_des_la_liaison() {
        demander("nonce", 1)
        demander("jeton", 3)
        assertEquals(emptyList<String>(), envois)

        relier()

        assertEquals(listOf("1:1", "2:3"), envois)
    }

    @Test
    fun aucune_demande_ne_part_entre_la_deliaison_et_la_liaison_suivante() {
        relier()
        relais.delier()

        demander("jeton", 3)
        assertEquals(emptyList<String>(), envois)

        relier()
        assertEquals(listOf("1:3"), envois)
    }

    @Test
    fun les_demandes_sans_reponse_sont_renvoyees_a_la_reconnexion_sous_leur_identifiant() {
        relier()
        demander("nonce", 1)
        demander("jeton", 3)
        relais.recevoir(1, Courrier(101))

        relais.delier()
        demander("deconnexion", 4)
        envois.clear()
        relier()
        relais.recevoir(2, Courrier(106))
        relais.recevoir(3, Courrier(108))

        assertEquals(listOf("2:3", "3:4"), envois)
        assertEquals(listOf("nonce ← 101", "jeton ← 106", "deconnexion ← 108"), recus)
    }

    // ─── L'abonnement, l'annonce et les événements ───────────────────────────────────────────

    private val natures get() = envois.map { it.substringAfter(':').toInt() }

    private fun abonner(nom: String) = relais.abonner { recus += "$nom ← ${it.what}" }

    @Test
    fun l_abonnement_et_l_annonce_partent_aussitot_si_le_relais_est_lie_a_la_liaison_sinon() {
        relais.annoncer(Courrier(11))
        abonner("unity")
        assertEquals(emptyList<String>(), envois)

        relier()
        assertEquals("l'abonnement d'abord", listOf(10, 11), natures)

        envois.clear()
        relais.annoncer(Courrier(11))
        abonner("unity")
        assertEquals(listOf(11, 10), natures)
    }

    @Test
    fun a_chaque_liaison_l_abonnement_puis_l_annonce_precedent_les_demandes_en_attente() {
        relier()
        demander("capture", 6)
        demander("jeton", 3)
        relais.annoncer(Courrier(11))
        abonner("unity")

        repeat(2) {
            relais.delier()
            envois.clear()
            relier()

            assertEquals("liaison $it", listOf(10, 11, 6, 3), natures)
        }
        assertEquals("aucun identifiant n'est celui d'un événement ni d'un autre", 4, envois.map { it.substringBefore(':') }.filter { it != "0" }.toSet().size)
    }

    @Test
    fun seule_la_derniere_annonce_se_redit() {
        val annonces = mutableListOf<Any?>()
        for (oui in listOf(true, false)) relais.annoncer(Courrier(11, mapOf("premier_plan" to oui)))

        relais.relier { _, courrier -> annonces += courrier.valeurs["premier_plan"] }

        assertEquals(listOf<Any?>(false), annonces)
    }

    @Test
    fun la_reponse_a_un_abonnement_ou_a_une_annonce_est_ignoree() {
        relier()
        abonner("unity")
        relais.annoncer(Courrier(11))
        demander("jeton", 3)

        envois.forEach { relais.recevoir(it.substringBefore(':').toInt(), Courrier(108)) }

        assertEquals(listOf("jeton ← 108"), recus)
    }

    @Test
    fun chaque_evenement_va_au_dernier_abonne_a_travers_les_liaisons_et_a_lui_seul() {
        relier()
        demander("jeton", 3)
        relais.recevoir(0, Courrier(201))
        assertEquals("sans abonné, rien", emptyList<String>(), recus)

        abonner("premier")
        relais.recevoir(0, Courrier(201))
        abonner("second")
        relais.recevoir(0, Courrier(202))
        relais.delier()
        relier()
        relais.recevoir(0, Courrier(205))

        assertEquals(listOf("premier ← 201", "second ← 202", "second ← 205"), recus)
    }
}
