package com.arpendo.capture

import java.io.File
import java.io.FileOutputStream
import java.nio.file.Files
import java.nio.file.StandardCopyOption

/**
 * Écrit [octets] à la place de [cible] par un temporaire du même dossier, vidé sur le disque puis
 * renommé : [cible] ne se lit jamais à moitié écrite, et un échec laisse la précédente intacte.
 *
 * @throws java.io.IOException si l'écriture ou le renommage échoue ; aucun temporaire ne reste.
 */
internal fun ecrireAtomiquement(cible: File, octets: ByteArray) {
    // Le temporaire est vidé sur le disque avant le renommage : sans quoi un arrêt brutal pourrait
    // laisser, sous le nom définitif, un fichier vide. Lu seulement : cet ordre ne se voit qu'après
    // une coupure de courant, qu'aucun test JVM ne simule. ATOMIC_MOVE remplace la cible (rename(2)
    // sous Android) ; REPLACE_EXISTING dit l'intention, ignoré à côté de lui (javadoc de
    // Files.move). Le temporaire, de nom fixe, est retiré quoi qu'il arrive.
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
