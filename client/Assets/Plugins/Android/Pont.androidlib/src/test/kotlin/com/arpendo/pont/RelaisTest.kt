package com.arpendo.pont

import org.junit.Assert.assertEquals
import org.junit.Test

/**
 * Le relais vers `:capture`, hors d'Android : les identifiants des demandes, leur attente, leur
 * renvoi après une mort de `:capture`, et chaque réponse à son rappel.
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
}
