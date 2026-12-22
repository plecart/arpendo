using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Ce que l'écran Connexion fait d'une réponse de <see cref="IRelaisDeSession.SeConnecter"/> (spec UX
    /// §4, « États du bouton de connexion »).
    /// </summary>
    public enum IssueDeConnexion
    {
        /// <summary>La session est ouverte : la séquence de démarrage reprend.</summary>
        Ouverte,

        /// <summary>Le joueur a fermé la feuille de Google : l'état normal, sans message.</summary>
        Annulee,

        /// <summary>Le réseau est absent : le bandeau de priorité 6.</summary>
        PasDeReseau,

        /// <summary>Le serveur, ou Google derrière lui, ne répond pas ou se dit surchargé.</summary>
        ServeurInjoignable,

        /// <summary>Le compte est banni : la modale.</summary>
        CompteBanni,

        /// <summary>Cette version n'est plus acceptée : l'écran bloquant.</summary>
        MiseAJourRequise,

        /// <summary>Tout autre échec, connu ou non.</summary>
        Echec,
    }

    /// <summary>La lecture d'une réponse de <see cref="IRelaisDeSession.SeConnecter"/>.</summary>
    public static class LectureDeLaConnexion
    {
        // Les codes du serveur que seule la connexion distingue, sur un 503 et un 429.
        const string GoogleInjoignable = "google_injoignable";
        const string TropDeRequetes = "trop_de_requetes";

        /// <summary>
        /// L'issue de <paramref name="reponse"/>. Une réponse hors du contrat de <c>SeConnecter</c>, comme
        /// un code inconnu, est un <see cref="IssueDeConnexion.Echec"/> : cette fonction ne lève jamais.
        /// </summary>
        /// <remarks>
        /// Une panne arrive ici en <see cref="Echec"/>, jamais en <see cref="JetonIndisponible"/> : son code
        /// est celui du serveur s'il en a donné un, sinon le nom de l'issue de l'échange, le même que dans
        /// <see cref="IssueDEchange"/>, sinon un code de <c>:capture</c> ou de <c>Pont</c>.
        /// </remarks>
        /// <param name="reponse">La réponse du relais, ou <c>null</c>.</param>
        /// <returns>L'issue.</returns>
        public static IssueDeConnexion Lire(ReponseDuRelais reponse) => reponse switch
        {
            SessionOuverte _ => IssueDeConnexion.Ouverte,
            Annule _ => IssueDeConnexion.Annulee,
            Echec echec => DuCode(echec.Code),
            _ => IssueDeConnexion.Echec,
        };

        static IssueDeConnexion DuCode(string code) => code switch
        {
            nameof(IssueDEchange.PasDeReseau) => IssueDeConnexion.PasDeReseau,
            NomsDuPont.Raisons.CompteBanni => IssueDeConnexion.CompteBanni,
            nameof(IssueDEchange.CompteBanni) => IssueDeConnexion.CompteBanni,
            NomsDuPont.Codes.MiseAJourRequise => IssueDeConnexion.MiseAJourRequise,
            nameof(IssueDEchange.MiseAJourRequise) => IssueDeConnexion.MiseAJourRequise,
            GoogleInjoignable => IssueDeConnexion.ServeurInjoignable,
            TropDeRequetes => IssueDeConnexion.ServeurInjoignable,
            nameof(IssueDEchange.TropDeRequetes) => IssueDeConnexion.ServeurInjoignable,
            nameof(IssueDEchange.ErreurServeur) => IssueDeConnexion.ServeurInjoignable,
            nameof(IssueDEchange.DelaiDepasse) => IssueDeConnexion.ServeurInjoignable,
            nameof(IssueDEchange.ServeurInjoignable) => IssueDeConnexion.ServeurInjoignable,
            _ => IssueDeConnexion.Echec,
        };
    }
}
