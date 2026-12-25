using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Ce que dit le bandeau tant que la carte n'est pas ouverte, faute de jeton (spec UX §2.4, et
    /// §3.2, « États »).
    /// </summary>
    public static class BandeauDeLaCarte
    {
        /// <summary>La condition à montrer, du constat le plus récent au plus ancien.</summary>
        /// <param name="reseauAbsent">Une demande attend le réseau (<see cref="Reprises.ReseauAbsent"/>).
        /// Le client la reprend sans fin : elle reste en vol, et n'a pas d'échec à rendre.</param>
        /// <param name="demandeEnException">La dernière demande a fini par une exception
        /// (<see cref="JetonDeCarte.DemandeEnException"/>).</param>
        /// <param name="dernierEchec">Le dernier échec rendu (<see cref="JetonDeCarte.DernierEchec"/>),
        /// ou <c>null</c>.</param>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><see cref="ConditionDuBandeau.PasDeReseau"/> : le réseau manque, au client
        /// comme à <c>:capture</c> ;</description></item>
        /// <item><description><c>null</c>, aucun bandeau : rien n'a échoué, ou l'issue ne tient ni au
        /// réseau ni au serveur — aucune session, session perdue, compte banni, mise à jour
        /// requise ;</description></item>
        /// <item><description><see cref="ConditionDuBandeau.ServeurInjoignable"/> : tout autre échec,
        /// comme au démarrage.</description></item>
        /// </list>
        /// </returns>
        public static ConditionDuBandeau? Condition(bool reseauAbsent, bool demandeEnException, IssueAuthentifiee dernierEchec)
        {
            if (reseauAbsent)
                return ConditionDuBandeau.PasDeReseau;
            if (demandeEnException)
                return ConditionDuBandeau.ServeurInjoignable;
            return dernierEchec?.SansJeton is ReponseDuRelais reponse ? Apres(reponse) : Apres(dernierEchec?.Echange?.Issue);
        }

        static ConditionDuBandeau? Apres(ReponseDuRelais sansJeton) => sansJeton switch
        {
            AucuneSession _ => null,
            SessionPerdue _ => null,
            MiseAJourRequise _ => null,
            JetonIndisponible { Issue: IssueDEchange.PasDeReseau } => ConditionDuBandeau.PasDeReseau,
            _ => ConditionDuBandeau.ServeurInjoignable,
        };

        static ConditionDuBandeau? Apres(IssueDEchange? issue) => issue switch
        {
            null => null,
            IssueDEchange.Succes => null,
            IssueDEchange.CompteBanni => null,
            IssueDEchange.MiseAJourRequise => null,
            IssueDEchange.PasDeReseau => ConditionDuBandeau.PasDeReseau,
            _ => ConditionDuBandeau.ServeurInjoignable,
        };
    }
}
