package com.arpendo.capture

import android.app.Notification
import android.app.NotificationManager
import android.content.Context
import androidx.test.platform.app.InstrumentationRegistry
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/** Le canal et la notification permanente, tels qu'Android les garde (UX §10.1). */
class AfficheDeCaptureTest {

    private val contexte: Context = InstrumentationRegistry.getInstrumentation().targetContext
    private val affiche = AfficheDeCapture(contexte)

    @Test
    fun le_canal_de_la_capture_ne_sonne_ni_ne_vibre() {
        val canal = contexte.getSystemService(NotificationManager::class.java).getNotificationChannel("capture")

        assertEquals("Capture en cours", canal.name)
        assertEquals(NotificationManager.IMPORTANCE_LOW, canal.importance)
    }

    @Test
    fun la_notification_est_permanente_sans_heure_ni_nouvelle_alerte_et_visible_verrouillee() {
        val notification = affiche.notification("124 hex · 2 j 04 h restantes")

        val attendus = Notification.FLAG_ONGOING_EVENT or Notification.FLAG_ONLY_ALERT_ONCE
        assertEquals(attendus, notification.flags and attendus)
        assertEquals(Notification.VISIBILITY_PUBLIC, notification.visibility)
        assertNull("aucun bouton", notification.actions)
        with(notification.extras) {
            assertEquals("Arpendo", getString(Notification.EXTRA_TITLE))
            assertEquals("124 hex · 2 j 04 h restantes", getString(Notification.EXTRA_TEXT))
            assertFalse("l'heure est masquée", getBoolean(Notification.EXTRA_SHOW_WHEN, true))
        }
    }

    @Test
    fun l_icone_se_charge() {
        assertEquals("ic_capture", contexte.resources.getResourceEntryName(affiche.notification("").smallIcon.resId))
        assertTrue(checkNotNull(contexte.getDrawable(R.drawable.ic_capture)).intrinsicWidth > 0)
    }
}
