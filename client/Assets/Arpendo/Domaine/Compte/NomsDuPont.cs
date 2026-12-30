using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Les chaînes que le C# échange avec <c>Pont.androidlib</c> (ADR client-06, « Décision », point
    /// 4) : les classes qu'il nomme à <c>AndroidJavaObject</c> et <c>AndroidJavaProxy</c>, les méthodes
    /// qu'il appelle et les rappels qu'il reçoit, avec leurs signatures, et ce que ces rappels portent
    /// — codes d'échec, raisons d'une session perdue ou d'une capture arrêtée, états du réseau. Ce sont
    /// des chaînes : sans table, une faute de frappe ne se verrait que sur le téléphone.
    /// <c>contrats/pont.json</c> les épingle, une classe imbriquée par groupe, au même nom ;
    /// <c>Capture</c> et <c>Pont</c> y comparent les leurs.
    /// </summary>
    /// <remarks>
    /// Une signature est la liste des types Java des paramètres, dans l'ordre de <c>Pont.kt</c>, sous
    /// leur nom simple : <c>String</c>, <c>long</c>, <c>double</c>, <c>boolean</c>, <c>Activity</c>,
    /// <c>Rappel</c>, <c>RappelDeCapture</c>.
    /// JNI cherche une méthode par son nom et ces types : un paramètre ajouté, retiré ou retypé d'un
    /// côté seulement, ou deux paramètres de types différents échangés, et l'appel ne la trouve plus.
    /// Deux paramètres de même type échangés passent : seul l'ordre des lectures les distingue.
    /// </remarks>
    public static class NomsDuPont
    {
        // Les types Java d'une signature, sous leur nom simple.
        const string TypeChaine = "String";
        const string TypeLong = "long";
        const string TypeDouble = "double";
        const string TypeBooleen = "boolean";
        const string TypeActivite = "Activity";
        const string TypeRappel = "Rappel";
        const string TypeRappelDeCapture = "RappelDeCapture";

        /// <summary>Les noms complets des classes de <c>Pont</c> que le C# nomme : groupe <c>classes</c>.</summary>
        public static class Classes
        {
            /// <summary>La façade que le C# crée par <c>AndroidJavaObject</c>, avec l'activité d'Unity.</summary>
            public const string Pont = "com.arpendo.pont.Pont";

            /// <summary>L'interface des réponses de la façade, que le C# implémente par <c>AndroidJavaProxy</c>.</summary>
            public const string Rappel = "com.arpendo.pont.Rappel";

            /// <summary>L'interface des événements de la capture, que le C# implémente de même.</summary>
            public const string RappelDeCapture = "com.arpendo.pont.RappelDeCapture";
        }

        /// <summary>
        /// Le constructeur et les méthodes publiques de la façade, et leurs signatures : groupe
        /// <c>methodes</c>.
        /// </summary>
        public static class Methodes
        {
            /// <summary>
            /// <c>Pont(activite)</c>, sous le nom que JNI donne à un constructeur : le C# le passe par
            /// <c>new AndroidJavaObject</c>, avec l'activité d'Unity.
            /// </summary>
            public const string Constructeur = "<init>";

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

            /// <summary><c>abonnerCapture(rappel)</c> : les événements de la capture, avant de la démarrer.</summary>
            public const string AbonnerCapture = "abonnerCapture";

            /// <summary><c>demarrerCapture(partie, finMs, rappel)</c> : la capture d'une partie, jusqu'à sa
            /// fin, en millisecondes depuis l'epoch.</summary>
            public const string DemarrerCapture = "demarrerCapture";

            /// <summary><c>arreterCapture(rappel)</c> : l'arrêt de la capture, partie oubliée.</summary>
            public const string ArreterCapture = "arreterCapture";

            /// <summary><c>reessayerCapture(rappel)</c> : l'envoi des positions en attente, aussitôt.</summary>
            public const string ReessayerCapture = "reessayerCapture";

            /// <summary><c>accuserPerte(rappel)</c> : le joueur a vu le message de la perte.</summary>
            public const string AccuserPerte = "accuserPerte";

            /// <summary>La signature de chaque méthode : ce que le C# passe, que <see cref="Arguments"/> vérifie.</summary>
            public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Parametres = new Dictionary<string, IReadOnlyList<string>>
            {
                [Constructeur] = new[] { TypeActivite },
                [SeConnecter] = new[] { TypeChaine, TypeChaine, TypeRappel },
                [JetonAcces] = new[] { TypeBooleen, TypeRappel },
                [SeDeconnecter] = new[] { TypeRappel },
                [SupprimerCompte] = new[] { TypeRappel },
                [NumeroDeBuild] = new string[0],
                [AbonnerCapture] = new[] { TypeRappelDeCapture },
                [DemarrerCapture] = new[] { TypeChaine, TypeLong, TypeRappel },
                [ArreterCapture] = new[] { TypeRappel },
                [ReessayerCapture] = new[] { TypeRappel },
                [AccuserPerte] = new[] { TypeRappel },
            };

            /// <summary>
            /// Les arguments d'un appel de la façade, vérifiés contre la signature de
            /// <paramref name="methode"/> : une dérive entre <c>Pont.kt</c> et le C# lève ici, au
            /// premier appel et sous son nom, plutôt qu'en méthode introuvable de JNI.
            /// </summary>
            /// <param name="methode">L'une des constantes de cette classe.</param>
            /// <param name="arguments">Les arguments, dans l'ordre de la signature : une chaîne ou
            /// <c>null</c> pour <c>String</c>, un <c>long</c> pour <c>long</c>, un <c>bool</c> pour
            /// <c>boolean</c>, tout objet non nul pour <c>Activity</c>, <c>Rappel</c> et
            /// <c>RappelDeCapture</c>, que seul le téléphone sait distinguer.</param>
            /// <returns><paramref name="arguments"/>, tels quels.</returns>
            /// <exception cref="ArgumentException">Leur nombre, ou le type de l'un d'eux, n'est pas celui
            /// de la signature ; <paramref name="arguments"/> est nul.</exception>
            /// <exception cref="KeyNotFoundException"><paramref name="methode"/> n'est pas une méthode de la
            /// façade.</exception>
            public static object[] Arguments(string methode, params object[] arguments)
            {
                var signature = Parametres[methode];
                return Convient(signature, arguments)
                    ? arguments
                    : throw new ArgumentException($"{methode} attend ({string.Join(", ", signature)}) : ses arguments n'en ont pas la signature.", nameof(arguments));
            }
        }

        /// <summary>
        /// Les méthodes de l'interface <c>Rappel</c>, une par réponse, et leurs signatures : groupe
        /// <c>rappels</c>. Chacune a sa <see cref="ReponseDuRelais"/>, de même nom, sauf <c>reseau</c> :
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

            /// <summary>
            /// La signature de chaque rappel : ce que le C# reçoit, que
            /// <see cref="ReponseDuRelais.DuRappel"/> vérifie avant de le lire.
            /// </summary>
            public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Parametres = new Dictionary<string, IReadOnlyList<string>>
            {
                [SessionOuverte] = new[] { TypeChaine, TypeLong, TypeChaine, TypeChaine, TypeChaine },
                [Annule] = new string[0],
                [Echec] = new[] { TypeChaine },
                [Jeton] = new[] { TypeChaine, TypeLong },
                [AucuneSession] = new string[0],
                [SessionPerdue] = new[] { TypeChaine },
                [Reseau] = new[] { TypeChaine },
                [MiseAJourRequise] = new string[0],
                [Fait] = new string[0],
            };
        }

        /// <summary>
        /// Les méthodes de l'interface <c>RappelDeCapture</c>, une par événement de la capture, et leurs
        /// signatures : groupe <c>rappels_de_capture</c>. Un instant est en millisecondes sur l'horloge
        /// monotone du téléphone : il rapproche une position du lot qui la couvre.
        /// </summary>
        public static class RappelsDeCapture
        {
            /// <summary>
            /// <c>position(instantMs, latitude, longitude, margeM, tuile, immobile, simulee)</c> ; <c>tuile</c>
            /// est l'index H3 en hexadécimal, comme l'api l'écrit.
            /// </summary>
            public const string Position = "position";

            /// <summary><c>lotApplique(dernierInstantMs, reponse)</c> ; <c>reponse</c> est le corps JSON de l'api.</summary>
            public const string LotApplique = "lotApplique";

            /// <summary><c>lotAbandonne(dernierInstantMs)</c>.</summary>
            public const string LotAbandonne = "lotAbandonne";

            /// <summary><c>etatReseau(etat, issue)</c> : l'un d'<see cref="EtatsDuReseau"/>, et le nom d'une
            /// <see cref="Reseau.IssueDEchange"/>, <c>null</c> s'il est stable.</summary>
            public const string EtatReseau = "etatReseau";

            /// <summary><c>perte()</c>, redit jusqu'à <see cref="Methodes.AccuserPerte"/>.</summary>
            public const string Perte = "perte";

            /// <summary><c>captureArretee(raison)</c> : l'une de <see cref="RaisonsDArret"/>.</summary>
            public const string CaptureArretee = "captureArretee";

            /// <summary>
            /// La signature de chaque rappel : ce que le C# reçoit, que
            /// <see cref="Territoire.LectureDesRappels.Lire"/> vérifie avant de le lire.
            /// </summary>
            public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Parametres = new Dictionary<string, IReadOnlyList<string>>
            {
                [Position] = new[] { TypeLong, TypeDouble, TypeDouble, TypeDouble, TypeChaine, TypeBooleen, TypeBooleen },
                [LotApplique] = new[] { TypeLong, TypeChaine },
                [LotAbandonne] = new[] { TypeLong },
                [EtatReseau] = new[] { TypeChaine, TypeChaine },
                [Perte] = new string[0],
                [CaptureArretee] = new[] { TypeChaine },
            };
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

        /// <summary>Les états du réseau, que porte <c>etatReseau</c> : groupe <c>etats_reseau</c>.</summary>
        public static class EtatsDuReseau
        {
            /// <summary>Aucun échec constaté.</summary>
            public const string Stable = "Stable";

            /// <summary>Un échec constaté : les positions attendent encore.</summary>
            public const string Instable = "Instable";

            /// <summary>Coupé depuis 5 min : les positions sont perdues, et ne s'empilent plus.</summary>
            public const string Coupe = "Coupe";
        }

        /// <summary>
        /// Les raisons d'une capture qui s'arrête d'elle-même, que porte <c>captureArretee</c> : groupe
        /// <c>raisons_arret</c>.
        /// </summary>
        public static class RaisonsDArret
        {
            /// <summary>La partie est finie.</summary>
            public const string Fin = "Fin";

            /// <summary>Plus de session : perdue, ou fermée par le joueur.</summary>
            public const string Session = "Session";

            /// <summary>Le serveur refuse cette version (426).</summary>
            public const string MiseAJour = "MiseAJour";

            /// <summary>L'autorisation de localisation manque.</summary>
            public const string Autorisation = "Autorisation";
        }

        /// <summary>
        /// Les arguments d'un appel ou d'un rappel ont-ils sa signature : autant que de types, chacun du
        /// sien ? Une classe d'Android ou de <c>Pont</c> n'est vérifiée que non nulle : le C# n'en voit que
        /// le mandataire.
        /// </summary>
        /// <param name="types">Les types Java de la signature, dans l'ordre.</param>
        /// <param name="arguments">Les arguments, tels que JNI les passe ou les livre.</param>
        public static bool Convient(IReadOnlyList<string> types, object[] arguments) =>
            arguments != null && arguments.Length == types.Count && types.Zip(arguments, Convient).All(convient => convient);

        static bool Convient(string type, object argument) => type switch
        {
            TypeChaine => argument == null || argument is string,
            TypeLong => argument is long,
            TypeDouble => argument is double,
            TypeBooleen => argument is bool,
            _ => argument != null,
        };

        // L'issue de ce nom exact, ou null : Enum.Parse accepterait aussi un numéro.
        internal static IssueDEchange? IssueNommee(string nom) =>
            nom != null && Enum.IsDefined(typeof(IssueDEchange), nom)
                ? (IssueDEchange)Enum.Parse(typeof(IssueDEchange), nom)
                : (IssueDEchange?)null;
    }
}
