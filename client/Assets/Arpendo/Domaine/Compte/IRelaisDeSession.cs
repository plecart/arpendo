using System.Threading.Tasks;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Le relais de la session, vu du C# (ADR backend-11, « Décision », point 3) : <c>Pont</c>, qui
    /// passe chaque appel à <c>:capture</c>. Chaque appel rend une seule
    /// <see cref="ReponseDuRelais"/>. Le C# ne détient que le jeton d'accès, en mémoire (point 2) :
    /// rien de ce relais n'écrit sur le disque.
    /// </summary>
    /// <remarks>
    /// Tout appel peut aussi rendre <see cref="Echec"/> de code <c>interne</c> : une demande que
    /// <c>:capture</c> n'a pas su traiter, ou un rappel que le C# ne sait pas lire
    /// (<see cref="ReponseDuRelais.DuRappel"/>).
    /// </remarks>
    public interface IRelaisDeSession
    {
        /// <summary>La connexion Google (point 1), sous la feuille de Credential Manager.</summary>
        /// <returns><see cref="SessionOuverte"/>, <see cref="Annule"/> si le joueur ferme la
        /// feuille, ou <see cref="Echec"/>.</returns>
        Task<ReponseDuRelais> SeConnecter();

        /// <summary>Le jeton d'accès de la session.</summary>
        /// <param name="forcer">Vrai pour rafraîchir même un jeton frais : après le 401 d'une route à
        /// jeton (<see cref="EchangeAuthentifie"/>).</param>
        /// <returns><see cref="Jeton"/>, <see cref="AucuneSession"/>, <see cref="SessionPerdue"/>,
        /// <see cref="JetonIndisponible"/> ou <see cref="MiseAJourRequise"/>.</returns>
        Task<ReponseDuRelais> JetonAcces(bool forcer);

        /// <summary>La déconnexion : <c>:capture</c> ferme la session, puis l'état de Credential Manager
        /// est effacé.</summary>
        /// <returns><see cref="Fait"/>.</returns>
        Task<ReponseDuRelais> SeDeconnecter();

        /// <summary>La suppression du compte (ADR backend-10), puis la même chose que la
        /// déconnexion.</summary>
        /// <returns><see cref="Fait"/> ou <see cref="Echec"/> ; <see cref="LectureDeLaSuppression"/> dit où
        /// chacun mène.</returns>
        Task<ReponseDuRelais> SupprimerCompte();
    }
}
