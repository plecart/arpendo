package com.arpendo.capture

import android.app.ActivityManager
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.content.ServiceConnection
import android.os.Handler
import android.os.IBinder
import android.os.Looper
import android.os.Message
import android.os.Messenger
import android.os.Process
import androidx.test.platform.app.InstrumentationRegistry
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.util.concurrent.LinkedBlockingQueue
import java.util.concurrent.TimeUnit

/**
 * Le service du relais sur l'appareil, dans son processus `:capture` : il lit la session du magasin
 * à chaque démarrage du processus, et une liaison `BIND_AUTO_CREATE` le relance après sa mort,
 * comme `Pont` s'y attend (ADR backend-11, « Décision », point 6).
 *
 * La session écrite vise une racine injoignable : le HTTP en clair y est refusé, ou le port fermé ;
 * l'un et l'autre rendent `reseau`, et non `aucune_session`, qui dirait le magasin non lu.
 */
class ServiceCaptureTest {

    private val contexte: Context = InstrumentationRegistry.getInstrumentation().targetContext

    private val magasin = Magasin(contexte.noBackupFilesDir, ChiffreKeystore())

    @After
    fun effacer() = magasin.effacer()

    @Test
    fun capture_tue_puis_relance_relit_sa_session() {
        // Un :capture laissé par un autre test garderait sa session en mémoire.
        tuerCapture()
        magasin.ecrire(SessionStockee(RACINE_INJOIGNABLE, "rafraichissement"))

        ClientDeTest(contexte).use { client ->
            client.attendreLaLiaison()
            assertEquals(Nature.RESEAU.what, client.jetonAcces(1).what)

            tuerCapture()
            client.attendreLaDeconnexion()
            client.attendreLaLiaison()
            assertEquals(Nature.RESEAU.what, client.jetonAcces(2).what)
        }
    }

    @Test
    fun sans_autorisation_de_localisation_la_capture_ne_demarre_pas_le_dit_et_capture_vit_encore() {
        // Une autorisation accordée se retire hors du test : `pm revoke` tuerait son processus.
        assumeTrue("la localisation est accordée au paquet de test", localisation(contexte) == Localisation.Refusee)
        tuerCapture()

        ClientDeTest(contexte).use { client ->
            client.attendreLaLiaison()
            client.envoyer(1, Courrier(Nature.DEMANDE_ABONNEMENT))
            client.envoyer(2, Courrier(Nature.DEMANDE_CAPTURE, mapOf(Cle.PARTIE to "partie", Cle.FIN to System.currentTimeMillis() + UNE_HEURE_MS)))

            val arret = client.attendre { it.what == Nature.CAPTURE_ARRETEE.what }
            assertEquals(RaisonDArret.Autorisation.name, valeurs(arret.data)[Cle.RAISON])
            assertEquals(Nature.AUCUNE_SESSION.what, client.jetonAcces(3).what)
            assertTrue("le processus :capture est mort", client.toujoursLie)

            // Oublie la partie gardée.
            client.envoyer(4, Courrier(Nature.DEMANDE_ARRET))
            assertEquals(Nature.FAIT.what, client.attendre { it.arg1 == 4 }.what)
        }
    }

    // Tue le processus :capture de l'application, s'il tourne : un processus peut tuer ceux de son uid.
    private fun tuerCapture() {
        contexte.getSystemService(ActivityManager::class.java).runningAppProcesses
            .orEmpty()
            .filter { it.processName.endsWith(":capture") }
            .forEach { Process.killProcess(it.pid) }
    }

    /**
     * Un petit client `Messenger` du service, lié en `BIND_AUTO_CREATE` jusqu'à [close] : chaque
     * liaison et chaque déconnexion entre dans une file, les réponses et les événements dans une autre,
     * depuis le fil principal.
     */
    private class ClientDeTest(private val contexte: Context) : ServiceConnection, AutoCloseable {

        private val liaisons = LinkedBlockingQueue<Messenger>()
        private val deconnexions = LinkedBlockingQueue<ComponentName>()
        private val reponses = LinkedBlockingQueue<Message>()

        // Le Message reçu est recyclé au retour du Handler : la file en garde une copie.
        private val messager = Messenger(Handler(Looper.getMainLooper()) { reponses.add(Message.obtain(it)) })

        private var service: Messenger? = null

        init {
            check(contexte.bindService(Intent(contexte, ServiceCapture::class.java), this, Context.BIND_AUTO_CREATE)) { "ServiceCapture introuvable" }
        }

        override fun onServiceConnected(nom: ComponentName, binder: IBinder) {
            liaisons.add(Messenger(binder))
        }

        override fun onServiceDisconnected(nom: ComponentName) {
            deconnexions.add(nom)
        }

        fun attendreLaLiaison() {
            service = checkNotNull(liaisons.poll(ATTENTE_S, TimeUnit.SECONDS)) { "aucune liaison en $ATTENTE_S s" }
        }

        fun attendreLaDeconnexion() {
            checkNotNull(deconnexions.poll(ATTENTE_S, TimeUnit.SECONDS)) { "aucune déconnexion en $ATTENTE_S s" }
        }

        val toujoursLie get() = deconnexions.isEmpty()

        fun envoyer(id: Int, demande: Courrier) =
            checkNotNull(service) { "pas lié" }.send(message(demande, id).apply { replyTo = messager })

        // Le premier message que [voulu] accepte ; ceux d'avant se jettent.
        fun attendre(voulu: (Message) -> Boolean): Message {
            while (true) {
                val recu = checkNotNull(reponses.poll(ATTENTE_S, TimeUnit.SECONDS)) { "aucun message en $ATTENTE_S s" }
                if (voulu(recu)) return recu
            }
        }

        // La réponse à demande_jeton_acces, non forcé, sous l'identifiant [id].
        fun jetonAcces(id: Int): Message {
            envoyer(id, Courrier(Nature.DEMANDE_JETON_ACCES, mapOf(Cle.FORCER to false)))
            return attendre { it.arg1 == id }
        }

        override fun close() = contexte.unbindService(this)
    }

    private companion object {
        // Le port 1 de la boucle locale, où rien n'écoute.
        const val RACINE_INJOIGNABLE = "http://127.0.0.1:1"

        const val UNE_HEURE_MS = 3_600_000L

        // Large devant les délais du client HTTP, 5 s pour la connexion et 5 s pour la lecture ; la
        // relance d'un service mort par le système n'est pas mesurée.
        const val ATTENTE_S = 30L
    }
}
