using System;
using System.Globalization;
using System.Runtime.Serialization.Json;
using System.Xml;
using System.Xml.Linq;

namespace Arpendo.Domaine.Reseau
{
    /// <summary>
    /// L'issue d'un échange avec le serveur, une fois classée : ce que le client en fait se décide sur
    /// elle, et sur rien d'autre (ADR backend-11, « Décision », points 3, 4 et 7).
    /// </summary>
    public enum IssueDEchange
    {
        /// <summary>
        /// Une réponse 2xx dont le corps est un objet JSON, ou un 204, qui n'en a pas
        /// (<c>PUT /v1/compte/avertissement</c>).
        /// </summary>
        Succes,

        /// <summary>
        /// Une réponse 2xx, hors 204, dont le corps n'est pas un objet JSON : absent, vide, illisible,
        /// ou d'une autre racine. Le corps d'une réponse est une frontière de confiance.
        /// </summary>
        ReponseInvalide,

        /// <summary>
        /// 401 : le client redemande un jeton d'accès et rejoue la requête une fois (ADR backend-11,
        /// point 3) ; sur la route de rafraîchissement, la session est perdue (point 4).
        /// </summary>
        NonAuthentifie,

        /// <summary>403, hors compte banni : <c>pseudo_requis</c>, par exemple (ADR backend-09, point 4).</summary>
        Interdit,

        /// <summary>
        /// 403 <c>compte_banni</c> : la session est perdue, et le joueur reçoit la modale de la spec UX
        /// §4 (ADR backend-11, points 4 et 7).
        /// </summary>
        CompteBanni,

        /// <summary>
        /// 426, de toute route : cette version n'est plus acceptée, et l'écran bloquant « Mise à jour
        /// nécessaire » remplace tout (cadrage §14.1, spec UX §11.2).
        /// </summary>
        MiseAJourRequise,

        /// <summary>429 : le serveur demande d'attendre ; la session est gardée (ADR backend-11, point 4).</summary>
        TropDeRequetes,

        /// <summary>5xx : le serveur a répondu en panne.</summary>
        ErreurServeur,

        /// <summary>
        /// Tout autre statut : un 4xx sans traitement propre, et ce que le serveur n'émet pas — 1xx,
        /// 3xx, hors de 100 à 599.
        /// </summary>
        AutreStatut,

        /// <summary>Aucune réponse dans le délai d'une tentative, réseau présent.</summary>
        DelaiDepasse,

        /// <summary>Aucune réponse, et le téléphone n'a aucune interface réseau active.</summary>
        PasDeReseau,

        /// <summary>
        /// Aucune réponse, réseau présent : le serveur n'a pas pu être joint — connexion refusée, nom
        /// introuvable, poignée de main TLS d'un portail captif.
        /// </summary>
        ServeurInjoignable,
    }

    /// <summary>Un échange classé : son issue, et ce que le serveur en a dit.</summary>
    public sealed class EchangeClasse
    {
        internal EchangeClasse(IssueDEchange issue, string raison = null, int? delaiSecondes = null)
        {
            Issue = issue;
            Raison = raison;
            DelaiSecondes = delaiSecondes;
        }

        /// <summary>L'issue de l'échange.</summary>
        public IssueDEchange Issue { get; }

        /// <summary>
        /// Le code du corps d'erreur, <c>{"detail": {"code": "…"}}</c> (ADR backend-09, point 4) —
        /// <c>session_remplacee</c>, <c>compte_banni</c>, <c>pseudo_requis</c>… —, sur toute réponse
        /// hors 2xx qui en porte un en chaîne ; <c>null</c> sinon.
        /// </summary>
        public string Raison { get; }

        /// <summary>
        /// Sur 429, l'attente que demande l'en-tête <c>Retry-After</c>, en secondes ; <c>null</c>
        /// sinon, et quand l'en-tête est absent ou illisible.
        /// </summary>
        public int? DelaiSecondes { get; }
    }

    /// <summary>
    /// La classification des échanges avec le serveur (ADR client-07, « Erreurs d'API ») : d'une
    /// réponse ou d'une panne de transport, une <see cref="IssueDEchange"/>. Règle pure et totale,
    /// elle ne lève jamais. Chaque <see cref="ITentativeHttp"/> lui donne les siennes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Elle ne connaît pas la route : une 426 vaut mise à jour requise d'où qu'elle vienne, et
    /// <c>ControleDeVersion</c> s'en tient à cette issue. Elle ne réessaie rien : l'espacement de
    /// 1 s à 30 s (ADR backend-11, point 4) relève de <see cref="Reprises"/>, qui reprend l'absence
    /// de réseau et un 429 à court délai.
    /// </para>
    /// <para>
    /// Le corps se lit par <see cref="JsonReaderWriterFactory"/>, seul analyseur JSON de .NET
    /// Standard 2.1, sans consulter <c>Content-Type</c> : il détecte lui-même UTF-8 et UTF-16
    /// (documentation de <c>CreateJsonReader</c>). Il refuse un corps vide, des octets UTF-8
    /// invalides, un caractère de contrôle brut dans une chaîne, une valeur manquante, un mot
    /// après la racine. Il tolère une virgule finale, un nombre mal formé (<c>01</c>,
    /// <c>NaN</c>), une accolade, un crochet ou un second objet après l'accolade fermante de la
    /// racine, et l'absence de celle-ci après une valeur complète (mesuré sous .NET 10 le
    /// 15 décembre 2026).
    /// </para>
    /// <para>
    /// ponytail: ces tolérances classent en succès un corps presque JSON, que le serveur n'émet
    /// pas ; un corps coupé en route, lui, est à une <see cref="ITentativeHttp"/> une panne, jamais
    /// une réponse. Une validation stricte s'écrira ici le jour où un tel corps passe.
    /// </para>
    /// </remarks>
    public static class ClassificationDesEchanges
    {
        // Le seul code qui change l'issue : sous un 403, il distingue la session perdue d'un refus
        // ordinaire (ADR backend-11, point 4).
        const string CodeCompteBanni = "compte_banni";

        /// <summary>Classe une réponse du serveur.</summary>
        /// <param name="statut">Le statut HTTP.</param>
        /// <param name="retryAfter">La valeur de l'en-tête <c>Retry-After</c>, ou <c>null</c>.
        /// Seule la forme en secondes se lit (RFC 9110, §10.2.3) : la seule que le serveur émet
        /// (<c>core/rate_limit.py</c>).</param>
        /// <param name="corps">Les octets du corps, ou <c>null</c> s'il n'y en a pas.</param>
        /// <returns>L'échange classé.</returns>
        public static EchangeClasse ClasserLaReponse(int statut, string retryAfter, byte[] corps)
        {
            var racine = RacineObjet(corps);
            if (statut >= 200 && statut < 300)
            {
                return new EchangeClasse(racine == null && statut != 204 ? IssueDEchange.ReponseInvalide : IssueDEchange.Succes);
            }
            var raison = CodeDErreur(racine);
            var issue = statut switch
            {
                401 => IssueDEchange.NonAuthentifie,
                403 => raison == CodeCompteBanni ? IssueDEchange.CompteBanni : IssueDEchange.Interdit,
                426 => IssueDEchange.MiseAJourRequise,
                429 => IssueDEchange.TropDeRequetes,
                >= 500 and < 600 => IssueDEchange.ErreurServeur,
                _ => IssueDEchange.AutreStatut,
            };
            var delai = issue == IssueDEchange.TropDeRequetes ? Secondes(retryAfter) : null;
            return new EchangeClasse(issue, raison, delai);
        }

        /// <summary>
        /// Classe un échange resté sans réponse. Sans réseau, toute panne laisse hors ligne : l'état
        /// du réseau, lu au moment de l'échec, distingue « pas de réseau » de « serveur injoignable »
        /// (cadrage §10.3).
        /// </summary>
        /// <param name="delaiDepasse">Vrai si la tentative a expiré, faux si elle a échoué avant.</param>
        /// <param name="reseauPresent">Vrai si le téléphone a une interface réseau active.</param>
        /// <returns>L'échange classé, sans raison ni délai.</returns>
        public static EchangeClasse ClasserLaPanne(bool delaiDepasse, bool reseauPresent) =>
            new EchangeClasse(
                !reseauPresent ? IssueDEchange.PasDeReseau
                : delaiDepasse ? IssueDEchange.DelaiDepasse
                : IssueDEchange.ServeurInjoignable);

        // La racine du corps si c'est un objet JSON, `null` sinon : une exception de lecture, quelle
        // qu'elle soit, dit un corps illisible. Les quotas sont levés : ceux par défaut — 8 192
        // caractères par chaîne, 32 niveaux — rendraient invalide une réponse légitime.
        static XElement RacineObjet(byte[] corps)
        {
            try
            {
                using (var lecteur = JsonReaderWriterFactory.CreateJsonReader(corps, XmlDictionaryReaderQuotas.Max))
                {
                    var racine = XElement.Load(lecteur);
                    return EstDeType(racine, "object") ? racine : null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        // `detail.code`, s'il est une chaîne. Un membre d'objet devient un élément de son nom, et son
        // type JSON l'attribut `type` (« Mapping Between JSON and XML », documentation .NET).
        static string CodeDErreur(XElement racine)
        {
            var code = racine?.Element("detail")?.Element("code");
            return EstDeType(code, "string") ? code.Value : null;
        }

        static bool EstDeType(XElement element, string type) => (string)element?.Attribute("type") == type;

        /// <summary>Lit une durée en secondes, <c>delay-seconds</c> de la RFC 9110, §10.2.3.</summary>
        /// <param name="valeur">La valeur de l'en-tête, ou <c>null</c>.</param>
        /// <returns>La durée ; <c>null</c> si elle est absente, ou autre chose que des chiffres ASCII, sans blanc ni
        /// signe.</returns>
        public static int? Secondes(string valeur) =>
            int.TryParse(valeur, NumberStyles.None, CultureInfo.InvariantCulture, out var secondes)
                ? secondes
                : (int?)null;
    }
}
