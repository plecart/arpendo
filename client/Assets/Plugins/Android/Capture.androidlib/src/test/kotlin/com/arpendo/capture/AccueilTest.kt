package com.arpendo.capture

import org.junit.Assert.assertEquals
import org.junit.Test
import java.util.concurrent.Executor

/** L'aiguillage des demandes, sur deux fils que le test fait avancer lui-même. */
class AccueilTest {

    /** Un fil dont rien ne s'exécute avant [avancer] : bloqué, comme la session sur le réseau. */
    private class Fil : Executor {
        private val taches = ArrayDeque<Runnable>()

        override fun execute(tache: Runnable) {
            taches += tache
        }

        fun avancer() {
            while (true) (taches.removeFirstOrNull() ?: return).run()
        }
    }

    private val filSession = Fil()
    private val filDuMoteur = Fil()

    // Chaque courrier parti, « id:nature ».
    private val envois = mutableListOf<String>()
    private val demandeur = Demandeur { id, courrier -> envois.add("$id:${Nature.de(courrier.what)}") }

    private val accueil = Accueil(
        filSession,
        session = { Courrier(Nature.JETON) },
        filDuMoteur,
        capture = { _, abonne -> Courrier(Nature.FAIT).also { abonne.envoyer(SANS_DEMANDE, Courrier(Nature.PERTE)) } },
    )

    @Test
    fun les_demandes_du_moteur_n_attendent_pas_une_session_bloquee() {
        val demandes = Nature.entries.filter { it.what < 100 }
        demandes.forEach { accueil.recevoir(it.what, Courrier(it), demandeur) }
        accueil.recevoir(42, Courrier(42), demandeur)
        assertEquals("rien avant le fil du guichet", emptyList<String>(), envois)

        filDuMoteur.avancer()
        assertEquals((6..11).flatMap { listOf("0:PERTE", "$it:FAIT") }, envois)

        envois.clear()
        filSession.avancer()
        assertEquals(listOf(1, 2, 3, 4, 5, 42).map { "$it:JETON" }, envois)
    }
}
