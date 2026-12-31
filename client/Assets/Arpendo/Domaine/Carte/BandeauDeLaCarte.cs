using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Ce que dit le bandeau de la carte (spec UX §2.4, et §3.2, « États ») : tant qu'elle n'est pas ouverte,
    /// faute de jeton, puis une fois ouverte.
    /// </summary>
    public static class BandeauDeLaCarte
    {
        /// <summary>La condition à montrer avant l'ouverture, du constat le plus récent au plus ancien.</summary>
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
        /// réseau ni au serveur (<see cref="IssueAuthentifiee.EstALaSequence"/>) ;</description></item>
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
            if (dernierEchec == null || dernierEchec.EstALaSequence || dernierEchec.Echange?.Issue == IssueDEchange.Succes)
                return null;
            return dernierEchec.EstHorsLigne ? ConditionDuBandeau.PasDeReseau : ConditionDuBandeau.ServeurInjoignable;
        }

        /// <summary>La condition à montrer carte ouverte : elle reste sous le bandeau, avec les tuiles déjà
        /// reçues.</summary>
        /// <param name="enRefus">Mapbox refuse les tuiles (<see cref="AccesAuxTuiles.EnRefus"/>).</param>
        /// <returns><see cref="ConditionDuBandeau.ServeurInjoignable"/> pendant un refus ; <c>null</c> sinon, le
        /// réseau ou notre serveur absents compris.</returns>
        public static ConditionDuBandeau? ConditionCarteOuverte(bool enRefus) =>
            enRefus ? ConditionDuBandeau.ServeurInjoignable : (ConditionDuBandeau?)null;
    }
}
