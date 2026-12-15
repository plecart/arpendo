using System;

namespace Arpendo.Client.Flux
{
    /// <summary>
    /// Une connexion au flux SSE, ouverte une fois à la fois : un candidat de transport par
    /// implémentation (ADR client-05, prototype 1). Elle relaie les octets du corps, sans les
    /// interpréter ; <see cref="FluxSse"/> fait le reste.
    /// </summary>
    public interface IConnexionSse
    {
        /// <summary>Ouvre la connexion : un GET de <paramref name="url"/>.</summary>
        /// <param name="url">La route du flux.</param>
        /// <param name="jeton">Le jeton d'accès, envoyé en <c>Authorization: Bearer</c>.</param>
        /// <param name="dernierId">Envoyé en <c>Last-Event-ID</c> s'il n'est ni <c>null</c> ni vide
        /// (spécification WHATWG HTML, « Server-sent events »).</param>
        /// <param name="recu">Reçoit les octets du corps — un tampon et le nombre d'octets lus à son
        /// début —, seulement sur une réponse 200. Le tampon peut être réutilisé après l'appel.</param>
        /// <param name="fermee">Appelé une fois par ouverture, quand la connexion se termine d'elle-même,
        /// avec le code HTTP de la réponse, 0 sur une erreur réseau ; jamais après
        /// <see cref="Fermer"/>.</param>
        /// <remarks>Les deux rappels arrivent sur le thread principal.</remarks>
        void Ouvrir(string url, string jeton, string dernierId, Action<byte[], int> recu, Action<long> fermee);

        /// <summary>Ferme la connexion ouverte, sans rappel ; sans effet s'il n'y en a pas.</summary>
        void Fermer();
    }
}
