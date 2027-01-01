using System.Linq;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Ce que l'application fait d'une réponse de <see cref="IRelaisDeSession.SupprimerCompte"/> : elle
    /// quitte la boîte de confirmation pour un écran, ou y écrit un message. L'un des deux, jamais les deux.
    /// </summary>
    public sealed class IssueDeSuppression
    {
        internal IssueDeSuppression(ArretDuDemarrage arret)
        {
            Arret = arret;
        }

        internal IssueDeSuppression(string message)
        {
            Message = message;
        }

        /// <summary>L'écran où aller, et ce qu'il porte ; <c>null</c> : la boîte reste ouverte.</summary>
        public ArretDuDemarrage Arret { get; }

        /// <summary>La clé, dans <see cref="Textes"/>, du message à écrire dans la boîte ; <c>null</c> avec un
        /// <see cref="Arret"/>.</summary>
        public string Message { get; }
    }

    /// <summary>La lecture d'une réponse de <see cref="IRelaisDeSession.SupprimerCompte"/>.</summary>
    public static class LectureDeLaSuppression
    {
        /// <summary>
        /// Où mène <paramref name="reponse"/> (issue #191, décisions 3, 4 et 15) : une réponse hors du contrat
        /// de <c>SupprimerCompte</c>, comme un code inconnu, dit que le serveur ne répond pas. Ne lève jamais.
        /// </summary>
        /// <param name="reponse">La réponse du relais, ou <c>null</c>.</param>
        /// <returns>L'issue.</returns>
        public static IssueDeSuppression Lire(ReponseDuRelais reponse) =>
            EstFaite(reponse) ? new IssueDeSuppression(ArretDuDemarrage.CompteSupprime) : DuCode((reponse as Echec)?.Code);

        /// <summary>
        /// Vrai si le compte n'existe plus : <see cref="Fait"/>, ou un serveur qui ne connaît plus la session —
        /// la réponse d'une première demande s'est perdue, ou la page web a supprimé le compte (issue #191,
        /// décision 3 ; ADR backend-10, « La suppression, de bout en bout », point 6).
        /// </summary>
        /// <param name="reponse">La réponse du relais, ou <c>null</c>.</param>
        /// <returns>Faux pour toute autre réponse.</returns>
        public static bool EstFaite(ReponseDuRelais reponse) =>
            reponse is Fait || reponse is Echec { Code: NomsDuPont.Raisons.SessionInconnue };

        static IssueDeSuppression DuCode(string code) => code switch
        {
            NomsDuPont.Codes.AucuneSession => new IssueDeSuppression(ArretDuDemarrage.Connexion),
            NomsDuPont.Codes.MiseAJourRequise => new IssueDeSuppression(ArretDuDemarrage.MiseAJour),
            nameof(IssueDEchange.MiseAJourRequise) => new IssueDeSuppression(ArretDuDemarrage.MiseAJour),
            nameof(IssueDEchange.CompteBanni) => ApresUnePerte(NomsDuPont.Raisons.CompteBanni),
            nameof(IssueDEchange.PasDeReseau) => new IssueDeSuppression("confirmationPasDeReseau"),
            _ when NomsDuPont.Raisons.Toutes.Contains(code) => ApresUnePerte(code),
            _ => new IssueDeSuppression("attenteServeurInjoignable"),
        };

        static IssueDeSuppression ApresUnePerte(string raison) =>
            new IssueDeSuppression(ArretDuDemarrage.ApresUnePerte(new SessionPerdue(raison).Cause));
    }
}
