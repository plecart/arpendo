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
 * rougit (ADR client-06, « Décision », point 4). Les signatures que le C# appelle et reçoit se lisent
 * ici par réflexion, sur la classe et l'interface elles-mêmes.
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
        // Par réflexion : une constante ajoutée ici seulement rougit aussi.
        assertEquals(cles.toSet(), Cle::class.java.declaredFields.filter { it.type == String::class.java }.map { it.get(null) }.toSet())
    }

    @Test
    fun le_service_du_pont_est_celui_auquel_pont_se_lie() {
        assertEquals(contrat.getString("service"), SERVICE_CAPTURE)
    }

    @Test
    fun les_classes_du_pont_sont_la_facade_et_ses_rappels() {
        val classes = paires("classes")

        assertEquals(NOMBRE_DE_CLASSES, classes.size)
        assertEquals(classes, mapOf("pont" to Pont::class.java.name, "rappel" to Rappel::class.java.name, "rappel_de_capture" to RappelDeCapture::class.java.name))
    }

    /**
     * Les signatures du constructeur et des méthodes publiques de la façade, puis celles des rappels :
     * un paramètre ajouté, retiré, retypé ou déplacé d'un seul côté rougit, si les deux paramètres
     * déplacés n'ont pas le même type. Le cliquet est dans `PontContratTests.cs`, côté C#.
     */
    @Test
    fun les_methodes_du_pont_sont_les_signatures_publiques_de_la_facade() {
        val methodes = signatures("methodes")

        assertEquals(NOMBRE_DE_METHODES, methodes.size)
        assertEquals(methodes, publiques(Pont::class.java))
    }

    @Test
    fun les_rappels_du_pont_sont_les_signatures_du_rappel() {
        val rappels = signatures("rappels")

        assertEquals(NOMBRE_DE_RAPPELS, rappels.size)
        assertEquals(rappels, publiques(Rappel::class.java))
    }

    @Test
    fun les_rappels_de_capture_du_pont_sont_les_signatures_du_rappel_de_capture() {
        val rappels = signatures("rappels_de_capture")

        assertEquals(NOMBRE_DE_RAPPELS_DE_CAPTURE, rappels.size)
        assertEquals(rappels, publiques(RappelDeCapture::class.java))
    }

    @Test
    fun les_codes_de_pont_sont_ceux_qu_il_rend_lui_meme() {
        val codes = liste("codes_pont")

        assertEquals(NOMBRE_DE_CODES_DE_PONT, codes.size)
        assertEquals(codes.toSet(), setOf(INTERNE, ConnexionGoogle.CREDENTIAL_MANAGER, ConnexionGoogle.AUCUN_COMPTE_GOOGLE))
    }

    private fun liste(nom: String): List<String> = chaines(contrat.getJSONArray(nom))

    private fun paires(nom: String): Map<String, Any> {
        val objet: JSONObject = contrat.getJSONObject(nom)
        return objet.keys().asSequence().associateWith { objet.get(it) }
    }

    // Les signatures d'un groupe en texte, comme le test du C# les écrit : seConnecter(String,
    // String, Rappel).
    private fun signatures(nom: String): Set<String> {
        val objet: JSONObject = contrat.getJSONObject(nom)
        return objet.keys().asSequence().map { signature(it, chaines(objet.getJSONArray(it))) }.toSet()
    }

    private fun chaines(tableau: JSONArray): List<String> = List(tableau.length()) { tableau.getString(it) }

    // Les signatures publiques qu'une classe déclare elle-même : ses constructeurs, sous le nom que
    // JNI leur donne, et ses méthodes, hors ceux et celles que Kotlin engendre (synthétiques). Les
    // types sont ceux de Java, sous leur nom simple : String, long, double, boolean, Activity, Rappel,
    // RappelDeCapture.
    private fun publiques(classe: Class<*>): Set<String> {
        val constructeurs = classe.constructors.filter { !it.isSynthetic }
            .map { signature(CONSTRUCTEUR, it.parameterTypes.map(Class<*>::getSimpleName)) }
        val methodes = classe.declaredMethods.filter { Modifier.isPublic(it.modifiers) && !it.isSynthetic }
            .map { signature(it.name, it.parameterTypes.map(Class<*>::getSimpleName)) }
        return (constructeurs + methodes).toSet()
    }

    private fun signature(nom: String, types: List<String>) = "$nom(${types.joinToString(", ")})"

    private companion object {
        // Épinglés : un nom retiré des deux côtés passerait sans eux.
        const val NOMBRE_DE_MESSAGES = 26
        const val NOMBRE_DE_CLES = 23
        const val NOMBRE_DE_CLASSES = 3
        const val NOMBRE_DE_METHODES = 11
        const val NOMBRE_DE_RAPPELS = 9
        const val NOMBRE_DE_RAPPELS_DE_CAPTURE = 6
        const val NOMBRE_DE_CODES_DE_PONT = 3

        // Le nom que JNI donne à un constructeur, celui du groupe methodes.
        const val CONSTRUCTEUR = "<init>"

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
