using System.Threading.Tasks;

namespace Arpendo.Client.Flux
{
    /// <summary>
    /// La source du jeton d'accès du flux : le relais vers le processus <c>:capture</c> (ADR
    /// backend-11, « Décision », point 3), qui le tient et le rafraîchit.
    /// </summary>
    public interface ISourceDeJeton
    {
        /// <summary>Le jeton d'accès.</summary>
        /// <param name="forcer">Vrai pour un jeton frais, même si celui en mémoire est encore valable :
        /// le serveur vient de refuser ce dernier (401).</param>
        /// <returns>Le jeton ; une tâche en échec si le relais n'a pas pu l'obtenir.</returns>
        Task<string> JetonAcces(bool forcer);
    }
}
