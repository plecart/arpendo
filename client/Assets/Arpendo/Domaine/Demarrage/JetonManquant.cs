using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// Ce qu'une étape de la séquence de démarrage fait d'une réponse du relais sans jeton d'accès : la
    /// même règle pour l'étape de session et pour toute étape qui appelle une route à jeton.
    /// </summary>
    static class JetonManquant
    {
        // Ce que les reprises lisent d'un jeton indisponible faute de réseau. Un 429 n'y est pas :
        // :capture attend déjà son Retry-After (ADR backend-11, « Décision », point 4).
        static readonly EchangeClasse SansReseau = ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false);

        /// <summary>L'échange que <see cref="Reprises"/> reprend : le jeton indisponible faute de réseau.</summary>
        /// <param name="reponse">Une réponse du relais, ou <c>null</c>.</param>
        /// <returns>L'absence de réseau, ou <c>null</c> : la réponse passe.</returns>
        public static EchangeClasse AReprendre(ReponseDuRelais reponse) =>
            reponse is JetonIndisponible { Issue: IssueDEchange.PasDeReseau } ? SansReseau : null;

        /// <summary>L'écran où mène une réponse sans jeton.</summary>
        /// <param name="reponse">Une réponse du relais autre que <see cref="Jeton"/>.</param>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><see cref="AucuneSession"/> : l'écran Connexion, sans bandeau — la
        /// déconnexion volontaire en est une ;</description></item>
        /// <item><description><see cref="SessionPerdue"/> : l'écran Connexion, avec la modale du
        /// compte banni ou le bandeau de priorité 4 de sa cause
        /// (<see cref="ArretDuDemarrage.ApresUnePerte"/>) ;</description></item>
        /// <item><description><see cref="MiseAJourRequise"/> : l'écran de mise à jour ;</description></item>
        /// <item><description>toute autre réponse — <see cref="JetonIndisponible"/> d'une issue autre que
        /// l'absence de réseau, <see cref="Echec"/>, une réponse hors du contrat de <c>JetonAcces</c> — : le
        /// serveur injoignable et « Réessayer » (décision 4 de l'issue #188).</description></item>
        /// </list>
        /// </returns>
        public static ArretDuDemarrage Arret(ReponseDuRelais reponse) => reponse switch
        {
            AucuneSession _ => ArretDuDemarrage.Connexion,
            SessionPerdue perdue => ArretDuDemarrage.ApresUnePerte(perdue.Cause),
            MiseAJourRequise _ => ArretDuDemarrage.MiseAJour,
            _ => ArretDuDemarrage.ServeurInjoignable,
        };
    }
}
