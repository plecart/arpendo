package com.arpendo.pont

import org.json.JSONArray
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Test
import java.io.File
import java.lang.reflect.Modifier

/**
 * La table `contrats/pont.json`, appliquée aux constantes de `Pont`. `Capture` applique les groupes
 * du relais aux siennes, le domaine C# ceux qu'il appelle : un nom renommé ou retiré d'un seul côté
 * rougit (ADR client-06, « Décision », point 4). Les noms que le C# appelle se lisent ici par
 * réflexion, sur la classe et l'interface elles-mêmes.
 */
class PontContratTest {

    private val contrat = contratDuPont()

    @Test
    fun les_messages_du_pont_sont_les_natures_du_relais() {
        val messages = paires("messages").mapValues { (_, what) -> what as Int }

        assertEquals(NOMBRE_DE_MESSAGES, messages.size)
        assertEquals(messages, Nature.entries.associate { it.nom to it.what })
    }

    @Test
    fun les_cles_du_pont_sont_celles_du_relais() {
        val cles = liste("cles")

        assertEquals(NOMBRE_DE_CLES, cles.size)
        assertEquals(
            cles.toSet(),
            setOf(Cle.RACINE, Cle.ID_TOKEN, Cle.FORCER, Cle.VALEUR, Cle.JETON, Cle.EXP, Cle.COMPTE_ID, Cle.PSEUDO, Cle.RAISON, Cle.ISSUE, Cle.CODE),
        )
    }

    @Test
    fun le_service_du_pont_est_celui_auquel_pont_se_lie() {
        assertEquals(contrat.getString("service"), SERVICE_CAPTURE)
    }

    @Test
    fun les_classes_du_pont_sont_la_facade_et_le_rappel() {
        val classes = paires("classes")

        assertEquals(NOMBRE_DE_CLASSES, classes.size)
        assertEquals(classes, mapOf("pont" to Pont::class.java.name, "rappel" to Rappel::class.java.name))
    }

    @Test
    fun les_methodes_du_pont_sont_les_methodes_publiques_de_la_facade() {
        val methodes = liste("methodes")

        assertEquals(NOMBRE_DE_METHODES, methodes.size)
        assertEquals(methodes.toSet(), publiques(Pont::class.java))
    }

    @Test
    fun les_rappels_du_pont_sont_les_methodes_du_rappel() {
        val rappels = liste("rappels")

        assertEquals(NOMBRE_DE_RAPPELS, rappels.size)
        assertEquals(rappels.toSet(), publiques(Rappel::class.java))
    }

    @Test
    fun les_codes_de_pont_sont_ceux_qu_il_rend_lui_meme() {
        val codes = liste("codes_pont")

        assertEquals(NOMBRE_DE_CODES_DE_PONT, codes.size)
        assertEquals(codes.toSet(), setOf(INTERNE, ConnexionGoogle.CREDENTIAL_MANAGER, ConnexionGoogle.AUCUN_COMPTE_GOOGLE))
    }

    private fun liste(nom: String): List<String> {
        val tableau: JSONArray = contrat.getJSONArray(nom)
        return List(tableau.length()) { tableau.getString(it) }
    }

    private fun paires(nom: String): Map<String, Any> {
        val objet: JSONObject = contrat.getJSONObject(nom)
        return objet.keys().asSequence().associateWith { objet.get(it) }
    }

    // Les noms des méthodes publiques qu'une classe déclare elle-même, hors celles que Kotlin
    // engendre (synthétiques).
    private fun publiques(classe: Class<*>) =
        classe.declaredMethods.filter { Modifier.isPublic(it.modifiers) && !it.isSynthetic }.map { it.name }.toSet()

    private companion object {
        // Épinglés : un nom retiré des deux côtés passerait sans eux.
        const val NOMBRE_DE_MESSAGES = 14
        const val NOMBRE_DE_CLES = 11
        const val NOMBRE_DE_CLASSES = 2
        const val NOMBRE_DE_METHODES = 5
        const val NOMBRE_DE_RAPPELS = 9
        const val NOMBRE_DE_CODES_DE_PONT = 3

        // La table, lue à la racine du dépôt : le premier dossier qui porte contrats/ et client/, en
        // remontant depuis le dossier du module, répertoire courant des tests sous Gradle.
        fun contratDuPont(): JSONObject {
            val depart = File("").absoluteFile
            val racine = generateSequence(depart) { it.parentFile }
                .firstOrNull { File(it, "contrats").isDirectory && File(it, "client").isDirectory }
                ?: error("Aucun dossier, de $depart à la racine du disque, ne porte contrats/ et client/.")
            return JSONObject(File(racine, "contrats/pont.json").readText(Charsets.UTF_8))
        }
    }
}
