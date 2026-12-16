package com.arpendo.capture

import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Test
import java.io.File

/**
 * La table `contrats/pont.json`, appliquée aux constantes de `Capture`. Le domaine C# l'applique
 * aux siennes (`client/dotnet/Domaine.Tests/Depot/PontContratTests.cs`) : un nom renommé ou
 * retiré d'un seul côté rougit (ADR client-06, « Décision », point 4).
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

    private fun groupe(nom: String): List<String> {
        val tableau = contratDuPont().getJSONArray(nom)
        return List(tableau.length()) { tableau.getString(it) }
    }

    // La table, lue à la racine du dépôt : le premier dossier qui porte contrats/ et client/, en
    // remontant depuis le dossier du module, répertoire courant des tests sous Gradle.
    private fun contratDuPont(): JSONObject {
        val depart = File(System.getProperty("user.dir")).absoluteFile
        val racine = generateSequence(depart) { it.parentFile }
            .firstOrNull { File(it, "contrats").isDirectory && File(it, "client").isDirectory }
            ?: error("Aucun dossier, de $depart à la racine du disque, ne porte contrats/ et client/.")
        return JSONObject(File(racine, "contrats/pont.json").readText(Charsets.UTF_8))
    }

    private companion object {
        // Épinglés : un nom retiré des deux côtés passerait sans eux.
        const val NOMBRE_D_ISSUES = 12
        const val NOMBRE_DE_RAISONS = 6
    }
}
