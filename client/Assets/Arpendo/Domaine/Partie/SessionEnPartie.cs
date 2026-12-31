using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// Ce que l'écran Jeu fait de l'issue d'un échange authentifié, quel que soit l'appel (spec UX §2.4, priorité 4 ;
    /// ADR backend-11, « Décision », point 7) : il dit une session perdue et attend le joueur, rend la main à la séquence
    /// de démarrage, ou, sur toute autre issue, ne change rien.
    /// </summary>
    public static class SessionEnPartie
    {
        /// <summary>
        /// La clé, dans <see cref="Textes"/>, du texte à montrer sous <see cref="ConditionDuBandeau.SessionPerdueEnPartie"/>.
        /// </summary>
        /// <param name="issue">L'issue d'un échange fait en partie.</param>
        /// <returns>Le texte de la cause d'une session perdue (<see cref="Bandeau.TexteDeSessionPerdue"/>) ;
        /// <c>null</c> : l'issue n'a pas ce bandeau, le compte banni compris.</returns>
        public static string TexteDuBandeau(IssueAuthentifiee issue) =>
            issue.SansJeton is SessionPerdue perdue ? Bandeau.TexteDeSessionPerdue(perdue.Cause) : null;

        /// <summary>
        /// Vrai si la séquence de démarrage est à relancer sans attendre le joueur, faute d'un bandeau qui le dise : elle
        /// retrouve la cause, et mène à la modale du compte banni, à l'écran Connexion sans session, ou à la mise à jour.
        /// </summary>
        /// <param name="issue">L'issue d'un échange fait en partie.</param>
        public static bool RendLaMain(IssueAuthentifiee issue) => issue.EstALaSequence && TexteDuBandeau(issue) == null;
    }
}
