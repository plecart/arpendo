using System;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Compte
{
    /// <summary>
    /// L'issue d'un échange authentifié : l'échange, ou l'état de la session quand aucun jeton n'a
    /// permis de le mener. Exactement l'une de ses deux propriétés est renseignée.
    /// </summary>
    public sealed class IssueAuthentifiee
    {
        internal IssueAuthentifiee(EchangeClasse echange)
        {
            Echange = echange;
        }

        internal IssueAuthentifiee(ReponseDuRelais sansJeton)
        {
            SansJeton = sansJeton;
        }

        /// <summary>
        /// Le dernier échange, sur toute issue autre qu'un second 401 : un succès, un refus, une
        /// panne ; <c>null</c> si <see cref="SansJeton"/> est renseignée.
        /// </summary>
        public EchangeClasse Echange { get; }

        /// <summary>
        /// La réponse du relais qui n'a pas donné de jeton — <see cref="AucuneSession"/>,
        /// <see cref="SessionPerdue"/>, <see cref="JetonIndisponible"/>, <see cref="MiseAJourRequise"/>,
        /// <see cref="Echec"/> —, ou la <see cref="SessionPerdue"/> d'un second 401 ; <c>null</c> si
        /// <see cref="Echange"/> est renseigné.
        /// </summary>
        public ReponseDuRelais SansJeton { get; }

        /// <summary>
        /// Vrai si l'issue ne tient ni au réseau ni au serveur, et que la séquence de démarrage sait seule
        /// la traiter : aucune session, session perdue, compte banni, mise à jour requise.
        /// </summary>
        internal bool EstALaSequence =>
            SansJeton is AucuneSession || SansJeton is SessionPerdue || SansJeton is MiseAJourRequise
            || Echange?.Issue is IssueDEchange.CompteBanni or IssueDEchange.MiseAJourRequise;

        /// <summary>Vrai si le téléphone n'avait pas de réseau, au client comme à <c>:capture</c>, qui rend
        /// le jeton.</summary>
        internal bool EstHorsLigne =>
            Echange?.Issue == IssueDEchange.PasDeReseau || SansJeton is JetonIndisponible { Issue: IssueDEchange.PasDeReseau };
    }

    /// <summary>
    /// L'échange avec une route à jeton d'accès (ADR backend-11, « Décision », point 3) : le jeton du
    /// relais, puis la requête ; sur un 401, un jeton forcé et la requête rejouée une seule fois.
    /// </summary>
    public static class EchangeAuthentifie
    {
        /// <summary>
        /// Mène un échange authentifié :
        /// <list type="number">
        /// <item><description><c>JetonAcces(false)</c> ;</description></item>
        /// <item><description>la requête, avec ce jeton ;</description></item>
        /// <item><description>sur <see cref="IssueDEchange.NonAuthentifie"/>, <c>JetonAcces(true)</c>,
        /// puis la requête rejouée une seule fois ;</description></item>
        /// <item><description>sur un second <see cref="IssueDEchange.NonAuthentifie"/>, la session
        /// perdue, de la raison de ce second échange si c'en est une de
        /// <see cref="NomsDuPont.Raisons"/>, de <c>session_inconnue</c> sinon — la règle de
        /// <c>:capture</c> pour un refus du rafraîchissement.</description></item>
        /// </list>
        /// Une réponse du relais qui n'est pas un <see cref="Jeton"/> est rendue telle quelle, sans
        /// requête.
        /// </summary>
        /// <param name="relais">Le relais de la session.</param>
        /// <param name="requete">La requête : elle reçoit le jeton d'accès, à porter en
        /// <c>Authorization: Bearer</c>, et rend son échange classé.</param>
        /// <returns>L'issue de l'échange. Les continuations reprennent sur le contexte de
        /// l'appelant : le fil d'Unity, d'où <c>UnityWebRequest</c> doit partir.</returns>
        public static async Task<IssueAuthentifiee> Echanger(IRelaisDeSession relais, Func<string, Task<EchangeClasse>> requete)
        {
            var reponse = await relais.JetonAcces(forcer: false);
            if (!(reponse is Jeton jeton))
                return new IssueAuthentifiee(reponse);
            var echange = await requete(jeton.Valeur);
            if (echange.Issue != IssueDEchange.NonAuthentifie)
                return new IssueAuthentifiee(echange);

            reponse = await relais.JetonAcces(forcer: true);
            if (!(reponse is Jeton force))
                return new IssueAuthentifiee(reponse);
            echange = await requete(force.Valeur);
            return echange.Issue == IssueDEchange.NonAuthentifie
                ? new IssueAuthentifiee(new SessionPerdue(RaisonDePerte(echange.Raison)))
                : new IssueAuthentifiee(echange);
        }

        static string RaisonDePerte(string code) =>
            NomsDuPont.Raisons.Toutes.Contains(code) ? code : NomsDuPont.Raisons.SessionInconnue;
    }
}
