package com.arpendo.capture

import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Test
import java.io.File

/**
 * La table `contrats/pont.json`, appliquée aux constantes de `Capture`. `Pont` et le domaine C#
 * l'appliquent aux leurs (`PontContratTest.kt` de `Pont.androidlib`,
 * `client/dotnet/Domaine.Tests/Depot/PontContratTests.cs`) : un nom renommé ou retiré d'un seul côté
 * rougit (ADR client-06, « Décision », point 4).
 */
class PontContratTest {

    @Test
    fun les_issues_du_pont_sont_celles_de_capture() {
        val issues = groupe("issues")

        assertEquals(NOMBRE_D_ISSUES, issues.size)
        assertEquals(issues.toSet(), Issue.values().map { it.name }.toSet())
    }

    @Test
    fun les_raisons_du_pont_sont_celles_de_la_session() {
        val raisons = groupe("raisons")

        assertEquals(NOMBRE_DE_RAISONS, raisons.size)
        assertEquals(raisons.toSet(), Session.RAISONS_DE_PERTE)
    }

    @Test
    fun les_etats_du_reseau_du_pont_sont_ceux_de_l_expedition() {
        val etats = groupe("etats_reseau")

        assertEquals(NOMBRE_D_ETATS_DU_RESEAU, etats.size)
        assertEquals(etats.toSet(), EtatReseau.entries.map { it.name }.toSet())
    }

    @Test
    fun les_raisons_d_arret_du_pont_sont_celles_du_moteur() {
        val raisons = groupe("raisons_arret")

        assertEquals(NOMBRE_DE_RAISONS_D_ARRET, raisons.size)
        assertEquals(raisons.toSet(), RaisonDArret.entries.map { it.name }.toSet())
    }

    @Test
    fun les_messages_du_pont_sont_les_natures_du_relais() {
        val objet = contratDuPont().getJSONObject("messages")
        val messages = objet.keys().asSequence().associateWith { objet.getInt(it) }

        assertEquals(NOMBRE_DE_MESSAGES, messages.size)
        assertEquals(messages, Nature.entries.associate { it.nom to it.what })
    }

    @Test
    fun les_cles_du_pont_sont_celles_du_relais() {
        val cles = groupe("cles")

        assertEquals(NOMBRE_DE_CLES, cles.size)
        // Par réflexion : une constante ajoutée ici seulement rougit aussi.
        assertEquals(cles.toSet(), Cle::class.java.declaredFields.filter { it.type == String::class.java }.map { it.get(null) }.toSet())
    }

    @Test
    fun le_service_du_pont_est_celui_du_relais() {
        assertEquals(contratDuPont().getString("service"), ServiceCapture::class.java.name)
    }

    @Test
    fun les_codes_du_pont_sont_ceux_que_capture_rend_lui_meme() {
        val codes = groupe("codes")

        assertEquals(NOMBRE_DE_CODES, codes.size)
        assertEquals(codes.toSet(), setOf(Session.AUCUNE_SESSION, Session.MISE_A_JOUR_REQUISE, Session.STOCKAGE, Guichet.INTERNE))
    }

    private fun groupe(nom: String): List<String> {
        val tableau = contratDuPont().getJSONArray(nom)
        return List(tableau.length()) { tableau.getString(it) }
    }

    // La table, lue à la racine du dépôt : le premier dossier qui porte contrats/ et client/, en
    // remontant depuis le dossier du module, répertoire courant des tests sous Gradle.
    private fun contratDuPont(): JSONObject {
        val depart = File("").absoluteFile
        val racine = generateSequence(depart) { it.parentFile }
            .firstOrNull { File(it, "contrats").isDirectory && File(it, "client").isDirectory }
            ?: error("Aucun dossier, de $depart à la racine du disque, ne porte contrats/ et client/.")
        return JSONObject(File(racine, "contrats/pont.json").readText(Charsets.UTF_8))
    }

    private companion object {
        // Épinglés : un nom retiré des deux côtés passerait sans eux.
        const val NOMBRE_D_ISSUES = 12
        const val NOMBRE_DE_RAISONS = 6
        const val NOMBRE_D_ETATS_DU_RESEAU = 3
        const val NOMBRE_DE_RAISONS_D_ARRET = 4
        const val NOMBRE_DE_MESSAGES = 26
        const val NOMBRE_DE_CLES = 23
        const val NOMBRE_DE_CODES = 4
    }
}
