using System.Collections.Generic;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Les chaînes que le C# échange avec <c>Pont.androidlib</c> (ADR client-06, « Décision », point
    /// 4) : les classes qu'il nomme à <c>AndroidJavaObject</c> et <c>AndroidJavaProxy</c>, les méthodes
    /// qu'il appelle, les rappels qu'il reçoit, et ce que ces rappels portent — codes d'échec et
    /// raisons d'une session perdue. Ce sont des chaînes : sans table, une faute de frappe ne se
    /// verrait que sur le téléphone. <c>contrats/pont.json</c> les épingle, une classe imbriquée par
    /// groupe, au même nom ; <c>Capture</c> et <c>Pont</c> y comparent les leurs.
    /// </summary>
    public static class NomsDuPont
    {
        /// <summary>Les noms complets des classes de <c>Pont</c> que le C# nomme : groupe <c>classes</c>.</summary>
        public static class Classes
        {
            /// <summary>La façade que le C# crée par <c>AndroidJavaObject</c>, avec l'activité d'Unity.</summary>
            public const string Pont = "com.arpendo.pont.Pont";

            /// <summary>L'interface des réponses de la façade, que le C# implémente par <c>AndroidJavaProxy</c>.</summary>
            public const string Rappel = "com.arpendo.pont.Rappel";
        }

        /// <summary>Les méthodes publiques de la façade : groupe <c>methodes</c>.</summary>
        public static class Methodes
        {
            /// <summary><c>seConnecter(clientWeb, racine, rappel)</c> : la connexion Google.</summary>
            public const string SeConnecter = "seConnecter";

            /// <summary><c>jetonAcces(forcer, rappel)</c> : le jeton d'accès, rafraîchi si <c>forcer</c>.</summary>
            public const string JetonAcces = "jetonAcces";

            /// <summary><c>seDeconnecter(rappel)</c> : la déconnexion.</summary>
            public const string SeDeconnecter = "seDeconnecter";

            /// <summary><c>supprimerCompte(rappel)</c> : la suppression du compte.</summary>
            public const string SupprimerCompte = "supprimerCompte";

            /// <summary><c>numeroDeBuild()</c> : le <c>versionCode</c> de l'application, un <c>long</c>.</summary>
            public const string NumeroDeBuild = "numeroDeBuild";
        }

        /// <summary>
        /// Les méthodes de l'interface <c>Rappel</c>, une par réponse : groupe <c>rappels</c>. Chacune
        /// a sa <see cref="ReponseDuRelais"/>, de même nom, sauf <c>reseau</c> :
        /// <see cref="JetonIndisponible"/>.
        /// </summary>
        public static class Rappels
        {
            /// <summary><c>sessionOuverte(jeton, exp, compteId, pseudo, adresse)</c>.</summary>
            public const string SessionOuverte = "sessionOuverte";

            /// <summary><c>annule()</c>.</summary>
            public const string Annule = "annule";

            /// <summary><c>echec(code)</c>.</summary>
            public const string Echec = "echec";

            /// <summary><c>jeton(valeur, exp)</c>.</summary>
            public const string Jeton = "jeton";

            /// <summary><c>aucuneSession()</c>.</summary>
            public const string AucuneSession = "aucuneSession";

            /// <summary><c>sessionPerdue(raison)</c>.</summary>
            public const string SessionPerdue = "sessionPerdue";

            /// <summary><c>reseau(issue)</c>.</summary>
            public const string Reseau = "reseau";

            /// <summary><c>miseAJourRequise()</c>.</summary>
            public const string MiseAJourRequise = "miseAJourRequise";

            /// <summary><c>fait()</c>.</summary>
            public const string Fait = "fait";
        }

        /// <summary>
        /// Les codes d'un <c>echec</c> que <c>:capture</c> rend lui-même : groupe <c>codes</c>. Les codes
        /// d'erreur du serveur passent, eux, tels quels.
        /// </summary>
        public static class Codes
        {
            /// <summary>Une demande qui exige une session, sans session.</summary>
            public const string AucuneSession = "aucune_session";

            /// <summary>Le serveur refuse cette version (426).</summary>
            public const string MiseAJourRequise = "mise_a_jour_requise";

            /// <summary>Le magasin de la session n'a pas pu être écrit.</summary>
            public const string Stockage = "stockage";

            /// <summary>Une demande que <c>:capture</c> n'a pas su traiter.</summary>
            public const string Interne = "interne";
        }

        /// <summary>Les codes d'un <c>echec</c> que <c>Pont</c> rend lui-même : groupe <c>codes_pont</c>.</summary>
        public static class CodesDuPont
        {
            /// <summary>
            /// Une réponse illisible : <c>Pont</c> le rend sur une réponse de <c>:capture</c> qu'il ne
            /// sait pas lire, et le C# sur un rappel qu'il ne sait pas lire
            /// (<see cref="ReponseDuRelais.DuRappel"/>).
            /// </summary>
            public const string Interne = "interne";

            /// <summary>Credential Manager a échoué, hors annulation.</summary>
            public const string CredentialManager = "credential_manager";

            /// <summary>Aucun compte Google sur le téléphone.</summary>
            public const string AucunCompteGoogle = "aucun_compte_google";
        }

        /// <summary>
        /// Les raisons d'une session perdue, que porte <c>sessionPerdue</c> : les cinq codes du
        /// serveur et <c>stockage</c> (ADR backend-11, « Décision », points 6 et 7) ; groupe
        /// <c>raisons</c>.
        /// </summary>
        public static class Raisons
        {
            /// <summary>Le compte s'est connecté sur un autre téléphone.</summary>
            public const string SessionRemplacee = "session_remplacee";

            /// <summary>
            /// Le serveur ne connaît plus la session : compte supprimé depuis le web, base restaurée.
            /// C'est aussi la raison d'un second 401 sans code (<see cref="EchangeAuthentifie"/>).
            /// </summary>
            public const string SessionInconnue = "session_inconnue";

            /// <summary>90 jours sans rafraîchissement.</summary>
            public const string SessionExpiree = "session_expiree";

            /// <summary>La session a été fermée côté serveur.</summary>
            public const string SessionFermee = "session_fermee";

            /// <summary>Le compte est banni.</summary>
            public const string CompteBanni = "compte_banni";

            /// <summary>Le fichier ou la clé de la session perdus, au démarrage de <c>:capture</c>.</summary>
            public const string Stockage = "stockage";

            // Les six, celles que porte une SessionPerdue : EchangeAuthentifie y range le code d'un 401.
            internal static readonly IReadOnlyList<string> Toutes = new[] { SessionRemplacee, SessionInconnue, SessionExpiree, SessionFermee, CompteBanni, Stockage };
        }
    }
}
