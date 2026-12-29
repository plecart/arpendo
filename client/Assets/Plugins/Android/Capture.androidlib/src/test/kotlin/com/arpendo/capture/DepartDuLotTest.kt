package com.arpendo.capture

import org.hamcrest.CoreMatchers.equalTo
import org.junit.After
import org.junit.Rule
import org.junit.Test
import org.junit.rules.ErrorCollector
import org.junit.rules.TemporaryFolder
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit
import kotlin.concurrent.thread

/**
 * Le départ d'un lot : le vrai moteur et la vraie session, sur un faux serveur. Entre le lot pris et sa
 * requête, la session peut attendre ; ce qui arrive alors au moteur décide encore si le lot part.
 */
class DepartDuLotTest {

    /** Ce que la session attend, le lot déjà pris. */
    private enum class Attente { Verrou, PremierRafraichissement, Rejeu }

    /**
     * Ce qui arrive pendant l'attente.
     *
     * @param part le lot part-il encore ?
     * @param entendu ce qu'Unity entend depuis, la réponse du lot rendue au moteur.
     * @param dureeMs ce qui reste de la partie quand le lot est pris.
     */
    private class Cas(
        val nom: String,
        val part: Boolean,
        val entendu: List<String>,
        val dureeMs: Long = 4 * HEURE,
        val survenir: FauxTelephone.() -> Unit,
    )

    private val cas = listOf(
        Cas("rien", part = true, listOf("lot(1)")) { },
        Cas("un arrêt", part = false, emptyList()) { moteur.arreter() },
        Cas("une autre partie", part = false, listOf("Stable")) { moteur.demarrer("partie-2", vraieHeureMs + HEURE) },
        Cas("la fin de la partie", part = false, listOf("arrêt(Fin)"), dureeMs = 2 * MINUTE) { maintenantMs += 2 * MINUTE },
        Cas("une fin avancée, puis passée", part = false, listOf("arrêt(Fin)")) {
            moteur.demarrer("partie-1", vraieHeureMs + MINUTE)
            maintenantMs += MINUTE
        },
        Cas("une fin repoussée, la première passée", part = true, listOf("lot(1)"), dureeMs = 2 * MINUTE) {
            moteur.demarrer("partie-1", vraieHeureMs + HEURE)
            maintenantMs += 3 * MINUTE
        },
        Cas("un lot de moins de 5 min", part = true, listOf("lot(1)")) { maintenantMs += 5 * MINUTE - 1 },
        Cas("un lot de 5 min", part = false, emptyList()) { maintenantMs += 5 * MINUTE },
    )

    @get:Rule
    val dossier = TemporaryFolder()

    @get:Rule
    val ecarts = ErrorCollector()

    private val serveur = FauxServeur()

    @After
    fun fermer() = serveur.close()

    @Test
    fun un_lot_ne_part_que_s_il_a_encore_lieu_d_etre_quoi_que_la_session_ait_attendu() {
        for (attente in Attente.entries) {
            for (cas in cas) {
                // L'heure du JDK, que le faux serveur met dans l'en-tête Date.
                val telephone = FauxTelephone(dossier.newFolder(), allumageMs = System.currentTimeMillis() - ALLUME_DEPUIS_MS, maintenantMs = ALLUME_DEPUIS_MS)
                telephone.serveur = { null }
                telephone.moteur.demarrer("partie-1", telephone.vraieHeureMs + cas.dureeMs)
                telephone.moteur.position(fabriquee(telephone.maintenantMs))
                val lot = telephone.envois.single()
                telephone.entendus.clear()

                val requetes = envoyer(lot, telephone, attente) { cas.survenir(telephone) }

                // Le rejeu suit un premier départ, refusé.
                val departs = (if (attente == Attente.Rejeu) 1 else 0) + (if (cas.part) 1 else 0)
                val nom = "$attente, ${cas.nom}"
                ecarts.checkThat("$nom : les départs", requetes.count { it == "POST $POSITIONS" }, equalTo(departs))
                ecarts.checkThat("$nom : ce qu'entend Unity", telephone.entendus, equalTo(cas.entendu))
                ecarts.checkThat("$nom : aucun autre lot", telephone.envois.size, equalTo(1))
            }
        }
    }

    // L'envoi de [lot], [survenir] pendant l'attente, puis sa réponse au moteur ; rend les requêtes reçues.
    private fun envoyer(lot: Lot, telephone: FauxTelephone, attente: Attente, survenir: () -> Unit): List<String> {
        val magasin = Magasin(dossier.newFolder(), ChiffreFactice()).apply { ecrire(SessionStockee(serveur.racine, "rafraichissement")) }
        val session = Session(magasin, { ClientHttp(it, 1, { true }) }, telephone::heureMs)
        fun envoyer() = session.envoyer("POST", POSITIONS) { lot.corps(telephone.maintenantMs, telephone.heureMs) }
        if (attente != Attente.PremierRafraichissement) {
            serveur.reponse = jeton("premier")
            session.jetonAcces(forcer = false)
        }
        serveur.reponse = ReponseScriptee(200, """{"captures":[],"trop_rapide":false,"tuiles":1,"score":100}""")
        val avant = serveur.requetes.size

        val reponse = when (attente) {
            Attente.Verrou -> derriereLeVerrou(session, survenir) { envoyer() }
            Attente.PremierRafraichissement -> {
                serveur.suivantes += jeton("premier", survenir)
                envoyer()
            }
            Attente.Rejeu -> {
                serveur.suivantes += ReponseScriptee(401, """{"detail":{"code":"jeton_invalide"}}""")
                serveur.suivantes += jeton("second", survenir)
                envoyer()
            }
        }
        telephone.moteur.recevoir(lot, reponse)
        return serveur.requetes.drop(avant).map { "${it.methode} ${it.chemin}" }
    }

    // Une demande de nonce tient le verrou de la session ; [geste] s'y arrête, puis [survenir], puis le nonce.
    private fun derriereLeVerrou(session: Session, survenir: () -> Unit, geste: () -> ReponseAuthentifiee): ReponseAuthentifiee {
        val envoi = Thread.currentThread()
        val pris = CountDownLatch(1)
        serveur.suivantes += ReponseScriptee(200, """{"nonce":"n"}""".toByteArray()) {
            pris.countDown()
            val limiteNs = System.nanoTime() + TimeUnit.SECONDS.toNanos(ATTENTE_S)
            while (envoi.state != Thread.State.BLOCKED && System.nanoTime() < limiteNs) Thread.onSpinWait()
            survenir()
        }
        val nonce = thread { session.demanderNonce(serveur.racine) }
        check(pris.await(ATTENTE_S, TimeUnit.SECONDS)) { "le verrou n'est pas pris" }
        return geste().also { nonce.join() }
    }

    private fun jeton(valeur: String, avant: () -> Unit = {}) =
        ReponseScriptee(200, """{"access_token":"$valeur","expires_in":900}""".toByteArray(), avant = avant)

    private companion object {
        const val POSITIONS = "/v1/positions"
        const val MINUTE = 60_000L
        const val HEURE = 60 * MINUTE

        /** Depuis quand le téléphone est allumé : l'instant de son horloge monotone. */
        const val ALLUME_DEPUIS_MS = 5_000_000L

        // Sous le délai de lecture du client, 5 s.
        const val ATTENTE_S = 3L
    }
}
