package com.arpendo.pont

import android.app.Activity
import android.os.CancellationSignal
import androidx.credentials.ClearCredentialStateRequest
import androidx.credentials.CredentialManager
import androidx.credentials.CredentialManagerCallback
import androidx.credentials.CustomCredential
import androidx.credentials.GetCredentialRequest
import androidx.credentials.GetCredentialResponse
import androidx.credentials.exceptions.ClearCredentialException
import androidx.credentials.exceptions.GetCredentialCancellationException
import androidx.credentials.exceptions.GetCredentialException
import androidx.credentials.exceptions.NoCredentialException
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential
import com.google.android.libraries.identity.googleid.GoogleIdTokenParsingException
import java.util.concurrent.Executor

/**
 * La connexion Google (ADR backend-11, « Décision », points 1.2 et 3), telle que [Demarches] s'en
 * sert : le compte du joueur sous un nonce, puis l'oubli de son état. [ConnexionCredentialManager]
 * la porte sur le téléphone ; les tests JVM en jouent une factice.
 */
internal interface ConnexionGoogle {

    /**
     * Demande au joueur son compte Google, sous le client Web de l'api et le [nonce] de `:capture`.
     *
     * @param suite appelée sur le jeton d'identité de Google et l'adresse du compte.
     * @param rappel prévenu de tout autre résultat : [Rappel.annule] si le joueur ferme la feuille ;
     *   [Rappel.echec] de [AUCUN_COMPTE_GOOGLE] si le téléphone n'en porte aucun, de
     *   [CREDENTIAL_MANAGER] pour toute autre erreur ou un résultat qui n'est pas un jeton de Google.
     */
    fun obtenir(clientWeb: String, nonce: String, rappel: Rappel, suite: (idToken: String, adresse: String?) -> Unit)

    /**
     * Efface l'état de Credential Manager, à la déconnexion et à la suppression du compte (point 3),
     * puis appelle [fini], que l'effacement réussisse ou non : la session est déjà close dans
     * `:capture`.
     */
    fun effacer(fini: () -> Unit)

    companion object {
        /** Le code d'un échec de Credential Manager, hors annulation et absence de compte. */
        const val CREDENTIAL_MANAGER = "credential_manager"

        /** Le code d'un téléphone qui ne porte aucun compte Google. */
        const val AUCUN_COMPTE_GOOGLE = "aucun_compte_google"
    }
}

/**
 * La connexion Google par Credential Manager : le bouton « Se connecter avec Google », sans connexion
 * automatique. Mince : elle se vérifie sur le téléphone.
 *
 * API d'`androidx.credentials` 1.6.0 et de `googleid` 1.2.0, lues dans leurs classes (`javap`, le
 * 16 décembre 2026) : `getCredentialAsync` et `clearCredentialStateAsync` rendent leur résultat par
 * un `CredentialManagerCallback`, sur [executeur] — chaque suite et chaque rappel de [ConnexionGoogle]
 * y arrive donc.
 *
 * @param activite l'activité d'Unity, qui porte la feuille de Credential Manager.
 * @param executeur l'exécuteur des rappels : le fil principal.
 */
internal class ConnexionCredentialManager(private val activite: Activity, private val executeur: Executor) : ConnexionGoogle {

    private val gestionnaire = CredentialManager.create(activite)

    override fun obtenir(clientWeb: String, nonce: String, rappel: Rappel, suite: (idToken: String, adresse: String?) -> Unit) {
        val option = GetSignInWithGoogleOption.Builder(clientWeb).setNonce(nonce).build()
        val resultat = object : CredentialManagerCallback<GetCredentialResponse, GetCredentialException> {
            override fun onResult(result: GetCredentialResponse) {
                val credential = result.credential
                if (credential !is CustomCredential || credential.type != GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL) {
                    return rappel.echec(ConnexionGoogle.CREDENTIAL_MANAGER)
                }
                val google = try {
                    GoogleIdTokenCredential.createFrom(credential.data)
                } catch (e: GoogleIdTokenParsingException) {
                    return rappel.echec(ConnexionGoogle.CREDENTIAL_MANAGER)
                }
                suite(google.idToken, google.email)
            }

            override fun onError(e: GetCredentialException) = when (e) {
                is GetCredentialCancellationException -> rappel.annule()
                is NoCredentialException -> rappel.echec(ConnexionGoogle.AUCUN_COMPTE_GOOGLE)
                else -> rappel.echec(ConnexionGoogle.CREDENTIAL_MANAGER)
            }
        }
        gestionnaire.getCredentialAsync(activite, GetCredentialRequest(listOf(option)), CancellationSignal(), executeur, resultat)
    }

    override fun effacer(fini: () -> Unit) {
        val resultat = object : CredentialManagerCallback<Void?, ClearCredentialException> {
            override fun onResult(result: Void?) = fini()

            override fun onError(e: ClearCredentialException) = fini()
        }
        gestionnaire.clearCredentialStateAsync(ClearCredentialStateRequest(), CancellationSignal(), executeur, resultat)
    }
}
