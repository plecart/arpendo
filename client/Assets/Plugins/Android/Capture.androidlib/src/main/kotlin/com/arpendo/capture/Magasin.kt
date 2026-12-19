package com.arpendo.capture

import org.json.JSONObject
import java.io.File
import java.io.FileOutputStream
import java.nio.file.Files
import java.nio.file.StandardCopyOption

/**
 * Une session gardée sur le téléphone : la racine de l'api, qu'elle connaît sans Unity après un
 * redémarrage, et le jeton de rafraîchissement.
 *
 * Son texte (`toString`) ne porte que la racine : un journal qui la cite ne recopie pas le jeton.
 */
class SessionStockee(val racine: String, val jetonDeRafraichissement: String) {
    override fun toString() = "SessionStockee(racine=$racine)"
}

/** Ce que [Magasin.lire] trouve. */
sealed interface Lecture {
    /** Aucune session écrite, ou plus depuis [Magasin.perdre] et [Magasin.effacer]. */
    object Aucune : Lecture

    /** La session écrite. */
    class Presente(val session: SessionStockee) : Lecture

    /**
     * Une session écrite qui ne se lit plus : texte abîmé, clé perdue, contenu incomplet. C'est une
     * session perdue, de raison `stockage` (ADR backend-11, « Décision », point 6).
     */
    object Illisible : Lecture
}

/**
 * Le magasin du jeton de rafraîchissement de `:capture` (ADR backend-11, « Décision », points 5
 * et 6). Seule classe à le garder, elle n'existe que dans ce module : le processus Unity ne le voit
 * jamais (ADR client-06, point 1).
 *
 * Deux fichiers dans [dossier] :
 * - `session` : la session, un objet JSON `{"racine": …, "jeton": …}` en UTF-8, chiffré par
 *   [chiffre] ;
 * - `perte` : en clair, le code de la dernière session perdue, sans secret. Il survit à la mort du
 *   processus, et se lit sans la clé : la raison `stockage` se note justement quand elle ne sert
 *   plus.
 *
 * Chaque écriture passe par un temporaire du même dossier, vidé sur le disque, puis renommé
 * atomiquement : une session ne se lit jamais à moitié écrite, et une écriture qui échoue laisse
 * la précédente intacte. Les noms des fichiers et les clés du JSON sont un format persistant :
 * les changer ferait perdre à un téléphone mis à jour la session ou la raison qu'il garde.
 * ponytail: le dossier n'est pas vidé sur le disque après le renommage — `FileChannel.open` d'un
 * dossier lève `AccessDeniedException` sous Windows, où tournent les tests du poste (mesuré le
 * 16 décembre 2026, JDK 17.0.21). La fenêtre est acceptée : sans rotation du jeton de
 * rafraîchissement (ADR backend-09), une coupure juste après une écriture ou un effacement ne peut
 * ramener que l'état précédent, que le serveur refuse au rafraîchissement suivant. Après une
 * connexion, l'ancienne session revient, remplacée : `401 session_remplacee`, puis une nouvelle
 * connexion. Après une déconnexion, une suppression du compte ou une perte, la session effacée
 * revient, et un 401 la reperd.
 *
 * Aucun verrou : l'appelant, la session de `:capture`, sérialise ses appels. Deux magasins sur un
 * même dossier ne doivent pas écrire en même temps : leur temporaire est le même.
 *
 * @param dossier le dossier des deux fichiers, `noBackupFilesDir` dans l'application : exclu de la
 *   sauvegarde, un nouveau téléphone demande une nouvelle connexion.
 * @param chiffre le chiffrement de la session.
 */
class Magasin(dossier: File, private val chiffre: Chiffre) {

    private val fichierSession = File(dossier, "session")
    private val fichierPerte = File(dossier, "perte")

    /**
     * Écrit [session] à la place de la précédente, puis efface la perte notée : une connexion
     * réussie la remplace. Rend la main une fois la session sur le disque : on peut alors répondre.
     *
     * @throws Exception si le chiffrement ou l'écriture de la session échoue — clé inutilisable,
     *   disque plein : la précédente reste alors intacte et lisible, et aucun temporaire ne reste.
     *   Une `IOException` aussi si la perte ne s'efface pas, la session déjà écrite.
     */
    fun ecrire(session: SessionStockee) {
        val clair = JSONObject().put(CLE_RACINE, session.racine).put(CLE_JETON, session.jetonDeRafraichissement).toString()
        ecrireAtomiquement(fichierSession, chiffre.chiffrer(clair.toByteArray(Charsets.UTF_8)))
        Files.deleteIfExists(fichierPerte.toPath())
    }

    /**
     * Lit la session.
     *
     * @return [Lecture.Aucune] sans fichier ; [Lecture.Illisible] si le déchiffrement lève — quoi
     *   qu'il lève : [Chiffre] n'en fixe pas le type —, si le clair n'est pas un objet JSON, ou si
     *   `racine` ou `jeton` y manque, est vide ou n'est pas une chaîne ; [Lecture.Presente] sinon.
     * @throws java.io.IOException si le fichier existe mais ne se lit pas : une panne du disque n'est
     *   pas une session perdue.
     */
    fun lire(): Lecture {
        if (!fichierSession.exists()) return Lecture.Aucune
        val octets = fichierSession.readBytes()
        val json = try {
            JSONObject(String(chiffre.dechiffrer(octets), Charsets.UTF_8))
        } catch (e: Exception) {
            return Lecture.Illisible
        }
        val racine = json.opt(CLE_RACINE) as? String
        val jeton = json.opt(CLE_JETON) as? String
        if (racine.isNullOrEmpty() || jeton.isNullOrEmpty()) return Lecture.Illisible
        return Lecture.Presente(SessionStockee(racine, jeton))
    }

    /**
     * Note une session perdue : la raison s'écrit d'abord, puis la session s'efface. Un arrêt entre
     * les deux ne perd donc jamais la raison.
     *
     * @param raison le code de la perte : celui du serveur (`session_remplacee`, `compte_banni`…) ou
     *   `stockage`.
     * @throws java.io.IOException si l'un des deux fichiers ne s'écrit ou ne s'efface pas.
     */
    fun perdre(raison: String) {
        ecrireAtomiquement(fichierPerte, raison.toByteArray(Charsets.UTF_8))
        Files.deleteIfExists(fichierSession.toPath())
    }

    /** La raison de la dernière session perdue, ou `null` si aucune n'est notée. */
    fun perte(): String? = if (fichierPerte.exists()) fichierPerte.readText(Charsets.UTF_8) else null

    /**
     * Efface la session et la perte notée : la déconnexion ou la suppression du compte, voulues par
     * le joueur, qui n'ont rien à lui apprendre.
     *
     * @throws java.io.IOException si l'un des deux fichiers ne s'efface pas.
     */
    fun effacer() {
        Files.deleteIfExists(fichierSession.toPath())
        Files.deleteIfExists(fichierPerte.toPath())
    }

    // Le temporaire est vidé sur le disque avant le renommage : sans quoi un arrêt brutal pourrait
    // laisser, sous le nom définitif, un fichier vide. Lu seulement : cet ordre ne se voit qu'après
    // une coupure de courant, qu'aucun test JVM ne simule. ATOMIC_MOVE remplace la cible (rename(2)
    // sous Android) ; REPLACE_EXISTING dit l'intention, ignoré à côté de lui (javadoc de
    // Files.move). Le temporaire, de nom fixe, est retiré quoi qu'il arrive.
    private fun ecrireAtomiquement(cible: File, octets: ByteArray) {
        val temporaire = File(cible.path + ".tmp")
        try {
            FileOutputStream(temporaire).use { flux ->
                flux.write(octets)
                flux.fd.sync()
            }
            Files.move(temporaire.toPath(), cible.toPath(), StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING)
        } finally {
            temporaire.delete()
        }
    }

    private companion object {
        const val CLE_RACINE = "racine"
        const val CLE_JETON = "jeton"
    }
}
