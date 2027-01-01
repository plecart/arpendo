using System;
using System.Globalization;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// Une réponse du relais de session à un appel du C# (ADR backend-11, « Décision », point 3) :
    /// une classe par rappel de <c>Pont</c>. Ce sont des classes simples, que l'on distingue par leur
    /// type.
    /// </summary>
    /// <remarks>
    /// Leur texte (<see cref="ToString"/>) est celui que le journal peut porter : le nom du rappel et
    /// ce que la réponse porte hors du jeton — <c>reseau(PasDeReseau)</c>, <c>jeton(exp=…)</c>. Jamais
    /// le jeton d'accès, qui ne va ni au journal ni au disque (point 2), ni l'adresse du compte
    /// Google.
    /// </remarks>
    public abstract class ReponseDuRelais
    {
        readonly string texte;

        private protected ReponseDuRelais(string rappel, string detail = null)
        {
            texte = detail == null ? rappel : rappel + "(" + detail + ")";
        }

        /// <summary>Le nom du rappel, et ce qu'il porte hors du jeton et de l'adresse.</summary>
        /// <returns><c>sessionPerdue(session_remplacee)</c>, <c>fait</c>…</returns>
        public override string ToString() => texte;

        /// <summary>
        /// Lit un rappel de <c>Pont</c>, tel que <c>AndroidJavaProxy</c> le livre au C# : le nom de la
        /// méthode de <c>Rappel</c> (<see cref="NomsDuPont.Rappels"/>) et ses arguments, une chaîne Java
        /// en <c>string</c>, un <c>Long</c> en <c>long</c>, un <c>null</c> Java en <c>null</c>.
        /// </summary>
        /// <param name="rappel">Le nom de la méthode appelée.</param>
        /// <param name="arguments">Ses arguments, dans l'ordre de <c>Rappel.kt</c>.</param>
        /// <returns>
        /// La réponse du rappel ; <see cref="Echec"/> de code <see cref="NomsDuPont.CodesDuPont.Interne"/>
        /// si ses arguments ne se lisent pas — d'une autre signature que la sienne
        /// (<see cref="NomsDuPont.Rappels.Parametres"/>) : un argument manquant, de trop ou d'un autre
        /// type ; ou une issue qu'<see cref="IssueDEchange"/> ne nomme pas ; <c>null</c> si
        /// <paramref name="rappel"/> n'est pas un rappel : <c>toString</c>, que Java appelle sur tout
        /// objet, par exemple. Ne lève sur aucun argument illisible.
        /// </returns>
        public static ReponseDuRelais DuRappel(string rappel, object[] arguments)
        {
            if (rappel == null || !NomsDuPont.Rappels.Parametres.TryGetValue(rappel, out var signature))
                return null;
            if (!NomsDuPont.Convient(signature, arguments))
                return new Echec(NomsDuPont.CodesDuPont.Interne);
            return rappel switch
            {
                NomsDuPont.Rappels.SessionOuverte => new SessionOuverte(
                    (string)arguments[0], (long)arguments[1], (string)arguments[2], (string)arguments[3], (string)arguments[4]),
                NomsDuPont.Rappels.Annule => new Annule(),
                NomsDuPont.Rappels.Echec => new Echec((string)arguments[0]),
                NomsDuPont.Rappels.Jeton => new Jeton((string)arguments[0], (long)arguments[1]),
                NomsDuPont.Rappels.AucuneSession => new AucuneSession(),
                NomsDuPont.Rappels.SessionPerdue => new SessionPerdue((string)arguments[0]),
                NomsDuPont.Rappels.Reseau => IssueNommee((string)arguments[0]) is IssueDEchange issue
                    ? new JetonIndisponible(issue)
                    : new Echec(NomsDuPont.CodesDuPont.Interne),
                NomsDuPont.Rappels.MiseAJourRequise => new MiseAJourRequise(),
                NomsDuPont.Rappels.Fait => new Fait(),
                _ => null,
            };
        }

        // L'issue de ce nom exact, ou null : Enum.Parse accepterait aussi un numéro.
        static IssueDEchange? IssueNommee(string nom) =>
            nom != null && Enum.IsDefined(typeof(IssueDEchange), nom)
                ? (IssueDEchange)Enum.Parse(typeof(IssueDEchange), nom)
                : (IssueDEchange?)null;
    }

    /// <summary>La session ouverte par la connexion : rappel <c>sessionOuverte</c>.</summary>
    public sealed class SessionOuverte : ReponseDuRelais
    {
        /// <summary>Une session ouverte.</summary>
        /// <param name="jeton">Le jeton d'accès, à garder en mémoire seulement.</param>
        /// <param name="exp">Son échéance, en secondes depuis l'epoch.</param>
        /// <param name="compteId">L'identifiant du compte.</param>
        /// <param name="pseudo">Son pseudo, <c>null</c> tant que le joueur n'en a pas choisi.</param>
        /// <param name="adresse">L'adresse du compte Google, ou <c>null</c>.</param>
        public SessionOuverte(string jeton, long exp, string compteId, string pseudo, string adresse)
            : base(NomsDuPont.Rappels.SessionOuverte, "compte=" + compteId + ", pseudo=" + (pseudo ?? "aucun"))
        {
            Jeton = jeton;
            Exp = exp;
            CompteId = compteId;
            Pseudo = pseudo;
            Adresse = adresse;
        }

        /// <summary>Le jeton d'accès : en mémoire seulement, ni disque ni journal (ADR backend-11, point 2).</summary>
        public string Jeton { get; }

        /// <summary>L'échéance du jeton, en secondes depuis l'epoch.</summary>
        public long Exp { get; }

        /// <summary>L'identifiant du compte.</summary>
        public string CompteId { get; }

        /// <summary>Le pseudo du compte, <c>null</c> tant que le joueur n'en a pas choisi.</summary>
        public string Pseudo { get; }

        /// <summary>
        /// L'adresse du compte Google, pour les Paramètres (story 31) ; <c>null</c> si Credential Manager ne
        /// l'a pas donnée. Le C# ne l'envoie à aucun serveur ; le jeton de Google la porte jusqu'à l'api, qui
        /// ne la garde pas (issue #155, décision 16).
        /// </summary>
        public string Adresse { get; }
    }

    /// <summary>Le joueur a fermé la feuille de Credential Manager : rappel <c>annule</c>.</summary>
    public sealed class Annule : ReponseDuRelais
    {
        /// <summary>Une connexion annulée.</summary>
        public Annule() : base(NomsDuPont.Rappels.Annule)
        {
        }
    }

    /// <summary>Un échec : rappel <c>echec</c>.</summary>
    public sealed class Echec : ReponseDuRelais
    {
        /// <summary>Un échec.</summary>
        /// <param name="code">Un code du serveur, un nom d'issue d'échange, ou l'un de
        /// <see cref="NomsDuPont.Codes"/> et <see cref="NomsDuPont.CodesDuPont"/>.</param>
        public Echec(string code) : base(NomsDuPont.Rappels.Echec, code)
        {
            Code = code;
        }

        /// <summary>Le code de l'échec.</summary>
        public string Code { get; }
    }

    /// <summary>Le jeton d'accès de la session : rappel <c>jeton</c>.</summary>
    public sealed class Jeton : ReponseDuRelais
    {
        /// <summary>Un jeton d'accès.</summary>
        /// <param name="valeur">Le jeton, à garder en mémoire seulement.</param>
        /// <param name="exp">Son échéance, en secondes depuis l'epoch.</param>
        public Jeton(string valeur, long exp) : base(NomsDuPont.Rappels.Jeton, "exp=" + exp.ToString(CultureInfo.InvariantCulture))
        {
            Valeur = valeur;
            Exp = exp;
        }

        /// <summary>Le jeton d'accès : en mémoire seulement, ni disque ni journal (ADR backend-11, point 2).</summary>
        public string Valeur { get; }

        /// <summary>Son échéance, en secondes depuis l'epoch.</summary>
        public long Exp { get; }
    }

    /// <summary>
    /// Ni session ni perte notée : le joueur ne s'est jamais connecté, ou s'est déconnecté. Rappel
    /// <c>aucuneSession</c>.
    /// </summary>
    public sealed class AucuneSession : ReponseDuRelais
    {
        /// <summary>Aucune session.</summary>
        public AucuneSession() : base(NomsDuPont.Rappels.AucuneSession)
        {
        }
    }

    /// <summary>
    /// Ce que le joueur apprend d'une session perdue (ADR backend-11, « Décision », point 7) : le
    /// message de son bandeau ou de sa modale. La clé du texte du bandeau se lit par
    /// <see cref="Interface.Bandeau.TexteDeSessionPerdue"/>.
    /// </summary>
    public enum CauseDePerte
    {
        /// <summary>Le compte s'est connecté sur un autre téléphone : « Ton compte est connecté sur un autre téléphone. »</summary>
        AutreTelephone,

        /// <summary>Le compte est banni : la modale de la spec UX §4.</summary>
        Banni,

        /// <summary>Toute autre raison, connue ou non : le message générique.</summary>
        Generique,
    }

    /// <summary>La session perdue : rappel <c>sessionPerdue</c>.</summary>
    public sealed class SessionPerdue : ReponseDuRelais
    {
        /// <summary>Une session perdue.</summary>
        /// <param name="raison">L'une de <see cref="NomsDuPont.Raisons"/>.</param>
        public SessionPerdue(string raison) : base(NomsDuPont.Rappels.SessionPerdue, raison)
        {
            Raison = raison;
        }

        /// <summary>La raison de la perte : l'une de <see cref="NomsDuPont.Raisons"/>.</summary>
        public string Raison { get; }

        /// <summary>
        /// Ce que le joueur en apprend : <see cref="CauseDePerte.AutreTelephone"/> pour
        /// <c>session_remplacee</c>, <see cref="CauseDePerte.Banni"/> pour <c>compte_banni</c>,
        /// <see cref="CauseDePerte.Generique"/> pour toute autre, connue ou non.
        /// </summary>
        public CauseDePerte Cause => Raison switch
        {
            NomsDuPont.Raisons.SessionRemplacee => CauseDePerte.AutreTelephone,
            NomsDuPont.Raisons.CompteBanni => CauseDePerte.Banni,
            _ => CauseDePerte.Generique,
        };
    }

    /// <summary>
    /// Pas de jeton pour l'instant, la session gardée : le rafraîchissement a échoué sans perdre la
    /// session, ou attend son espacement (ADR backend-11, point 4). Rappel <c>reseau</c>.
    /// </summary>
    /// <remarks>
    /// L'ADR, <c>contrats/pont.json</c> et <c>:capture</c> la nomment <c>Reseau</c> ; le domaine la
    /// nomme par ce qu'elle laisse au joueur, car son <see cref="Issue"/> n'est pas toujours une panne
    /// réseau : un 5xx, un 429, un 403, une réponse illisible la rendent aussi.
    /// </remarks>
    public sealed class JetonIndisponible : ReponseDuRelais
    {
        /// <summary>Un jeton indisponible.</summary>
        /// <param name="issue">L'issue de l'échange qui l'explique.</param>
        public JetonIndisponible(IssueDEchange issue) : base(NomsDuPont.Rappels.Reseau, issue.ToString())
        {
            Issue = issue;
        }

        /// <summary>L'issue de l'échange : <see cref="IssueDEchange.PasDeReseau"/>,
        /// <see cref="IssueDEchange.ErreurServeur"/>, <see cref="IssueDEchange.TropDeRequetes"/>…</summary>
        public IssueDEchange Issue { get; }
    }

    /// <summary>Cette version n'est plus acceptée ; la session est gardée. Rappel <c>miseAJourRequise</c>.</summary>
    public sealed class MiseAJourRequise : ReponseDuRelais
    {
        /// <summary>Une mise à jour requise.</summary>
        public MiseAJourRequise() : base(NomsDuPont.Rappels.MiseAJourRequise)
        {
        }
    }

    /// <summary>La déconnexion ou la suppression du compte, faite : rappel <c>fait</c>.</summary>
    public sealed class Fait : ReponseDuRelais
    {
        /// <summary>Une déconnexion ou une suppression faite.</summary>
        public Fait() : base(NomsDuPont.Rappels.Fait)
        {
        }
    }
}
