package com.arpendo.pont

/**
 * Les enchaînements de la façade, hors d'Android (ADR backend-11, « Décision », points 1 et 3) : chaque
 * demande de [Pont] passée à `:capture` par le [Relais], et la [ConnexionGoogle] entre deux. [Pont]
 * ne fait que les construire et les appeler sur le fil principal, le seul où tout ceci tourne.
 *
 * Chaque méthode prévient son [Rappel] une seule fois, de la façon que dit sa méthode de [Pont].
 *
 * @param relais le relais vers `:capture`.
 * @param google la connexion Google.
 */
internal class Demarches(private val relais: Relais, private val google: ConnexionGoogle) {

    /**
     * La connexion : un nonce de `:capture`, [ConnexionGoogle.obtenir] sous ce nonce, puis la
     * connexion de `:capture` par le jeton de Google, dont la réponse porte l'adresse du compte. Une
     * réponse au nonce qui n'en porte pas est rendue telle quelle, sans Credential Manager ; une
     * feuille fermée ou en échec, sans connexion.
     */
    fun seConnecter(clientWeb: String, racine: String, rappel: Rappel) {
        relais.demander(Courrier(Nature.DEMANDE_NONCE, mapOf(Cle.RACINE to racine))) { reponse ->
            val nonce = reponse.valeurs[Cle.VALEUR] as? String
            if (reponse.what != Nature.NONCE.what || nonce == null) return@demander rappel.recevoir(reponse)
            google.obtenir(clientWeb, nonce, rappel) { idToken, adresse ->
                val connexion = Courrier(Nature.DEMANDE_CONNEXION, mapOf(Cle.RACINE to racine, Cle.ID_TOKEN to idToken))
                relais.demander(connexion) { rappel.recevoir(it, adresse) }
            }
        }
    }

    /** Le jeton d'accès : la demande de `:capture`, et sa réponse. */
    fun jetonAcces(forcer: Boolean, rappel: Rappel) {
        relais.demander(Courrier(Nature.DEMANDE_JETON_ACCES, mapOf(Cle.FORCER to forcer))) { rappel.recevoir(it) }
    }

    /** La déconnexion : la demande de `:capture`, puis, sur [Nature.FAIT], l'oubli de Google. */
    fun seDeconnecter(rappel: Rappel) = puisOublierGoogle(Nature.DEMANDE_DECONNEXION, rappel)

    /** La suppression du compte : la demande de `:capture`, puis, sur [Nature.FAIT], l'oubli de Google. */
    fun supprimerCompte(rappel: Rappel) = puisOublierGoogle(Nature.DEMANDE_SUPPRESSION, rappel)

    // Une demande sans valeur : sur FAIT, l'état de Credential Manager est effacé, et fait() n'est
    // appelé qu'à la fin de l'effacement ; toute autre réponse est rendue telle quelle.
    private fun puisOublierGoogle(demande: Nature, rappel: Rappel) {
        relais.demander(Courrier(demande)) { reponse ->
            if (reponse.what == Nature.FAIT.what) google.effacer(rappel::fait) else rappel.recevoir(reponse)
        }
    }
}
