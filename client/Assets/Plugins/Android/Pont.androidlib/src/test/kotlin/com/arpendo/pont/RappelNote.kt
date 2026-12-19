package com.arpendo.pont

/**
 * Un [Rappel] qui note chacun de ses appels, en texte, dans [appels] : `sessionOuverte(acces, 1000900,
 * c-1, Lou, lou@example.org)`, `fait()`… Un journal partagé y mêle ceux d'autres factices, dans
 * l'ordre où ils arrivent.
 */
internal class RappelNote(val appels: MutableList<String> = mutableListOf()) : Rappel {
    override fun sessionOuverte(jeton: String, exp: Long, compteId: String, pseudo: String?, adresse: String?) {
        appels += "sessionOuverte($jeton, $exp, $compteId, $pseudo, $adresse)"
    }

    override fun annule() {
        appels += "annule()"
    }

    override fun echec(code: String) {
        appels += "echec($code)"
    }

    override fun jeton(valeur: String, exp: Long) {
        appels += "jeton($valeur, $exp)"
    }

    override fun aucuneSession() {
        appels += "aucuneSession()"
    }

    override fun sessionPerdue(raison: String) {
        appels += "sessionPerdue($raison)"
    }

    override fun reseau(issue: String) {
        appels += "reseau($issue)"
    }

    override fun miseAJourRequise() {
        appels += "miseAJourRequise()"
    }

    override fun fait() {
        appels += "fait()"
    }
}
