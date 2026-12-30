package com.arpendo.capture

import org.json.JSONException
import org.json.JSONObject
import java.io.File
import java.io.IOException
import java.nio.file.Files

/**
 * La partie que `:capture` garde sur le disque pour reprendre sans Unity (issue #228, décision 2) :
 * ni position, ni tuile, ni secret. Son texte ne porte pas [id].
 *
 * @property id l'identifiant de la partie.
 * @property finMs sa fin, `ends_at`, en millisecondes depuis l'epoch.
 * @property tuiles le dernier nombre de tuiles connu du joueur, pour la notification ; `null`
 *   tant qu'aucun lot n'a été appliqué.
 * @property perteADire des positions ont été perdues, et le joueur ne le sait pas encore.
 */
internal data class PartieGardee(val id: String, val finMs: Long, val tuiles: Int? = null, val perteADire: Boolean = false) {

    /**
     * La capture peut-elle démarrer ou reprendre ?
     *
     * @param heureMs l'heure, en millisecondes depuis l'epoch.
     * @param parLeSysteme vrai sans Unity : démarrage du téléphone, mise à jour de l'app, relance du
     *   service. Android exige alors « Toujours autoriser » (cadrage §9.2).
     */
    fun peutRepartir(heureMs: Long, sessionPresente: Boolean, localisation: Localisation, parLeSysteme: Boolean): Boolean {
        val permise = if (parLeSysteme) localisation == Localisation.Toujours else localisation != Localisation.Refusee
        return !finie(heureMs) && sessionPresente && permise
    }

    /** La partie est-elle finie à [heureMs] ? À sa fin même, l'api n'accepte plus de lot. */
    fun finie(heureMs: Long): Boolean = heureMs >= finMs

    override fun toString() = "PartieGardee(finMs=$finMs, tuiles=$tuiles, perteADire=$perteADire)"
}

/** L'autorisation de localisation que le joueur a donnée. */
internal enum class Localisation { Refusee, PendantLUtilisation, Toujours }

/**
 * Le magasin de la partie gardée : le fichier `partie` de [dossier], en clair, un objet JSON
 * `{"id": …, "fin": …, "tuiles": …, "perte": …}`, `tuiles` absent quand il est inconnu. Son nom et ses
 * clés sont un format persistant : les changer ferait perdre sa partie à un téléphone mis à jour.
 *
 * Aucune méthode ne lève pour une panne du disque, qui ne doit pas arrêter une capture en cours : une
 * ligne de journal la dit. Au pire, la capture ne reprend pas seule au redémarrage ; un effacement
 * manqué laisse une partie que sa fin, la session absente ou le `409` de l'api arrêtent.
 *
 * Pas de verrou : l'appelant sérialise.
 *
 * @param dossier `noBackupFilesDir` dans l'application.
 */
internal class MagasinDePartie(dossier: File, private val journal: (String) -> Unit) {

    private val fichier = File(dossier, "partie")

    /** Écrit [partie] à la place de la précédente. */
    fun ecrire(partie: PartieGardee) = tenter("partie non gardée") {
        val json = JSONObject()
            .put(CLE_ID, partie.id)
            .put(CLE_FIN, partie.finMs)
            .putOpt(CLE_TUILES, partie.tuiles)
            .put(CLE_PERTE, partie.perteADire)
        ecrireAtomiquement(fichier, json.toString().toByteArray(Charsets.UTF_8))
    }

    /** La partie gardée, ou `null`. Illisible, incomplète ou d'une autre forme, elle s'efface. */
    fun lire(): PartieGardee? {
        val partie = try {
            decoder(JSONObject(fichier.readText()))
        } catch (e: IOException) {
            // Sans fichier, ou une panne du disque.
            null
        } catch (e: JSONException) {
            null
        }
        if (partie == null) effacer()
        return partie
    }

    /** Efface la partie : rien ne repart plus. */
    fun effacer() = tenter("partie non effacée") { Files.deleteIfExists(fichier.toPath()) }

    private fun decoder(json: JSONObject): PartieGardee? {
        val id = (json.opt(CLE_ID) as? String)?.takeIf { it.isNotEmpty() } ?: return null
        val finMs = json.opt(CLE_FIN) as? Long ?: return null
        val perteADire = json.opt(CLE_PERTE) as? Boolean ?: return null
        val tuiles = json.opt(CLE_TUILES)
        if (tuiles != null && (tuiles !is Int || tuiles < 0)) return null
        return PartieGardee(id, finMs, tuiles as Int?, perteADire)
    }

    private fun tenter(echec: String, geste: () -> Unit) {
        try {
            geste()
        } catch (e: IOException) {
            journal("$echec : ${e.javaClass.simpleName}")
        }
    }

    private companion object {
        const val CLE_ID = "id"
        const val CLE_FIN = "fin"
        const val CLE_TUILES = "tuiles"
        const val CLE_PERTE = "perte"
    }
}
