using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'état où mène le contrôle de version, première étape de la séquence de démarrage (spec UX
    /// §2.1). L'attente, pendant le contrôle, est le déroulé en cours de
    /// <see cref="SequenceDeDemarrage"/>.
    /// </summary>
    public enum EtatDuDemarrage
    {
        /// <summary>
        /// Le contrôle a échoué : « Le serveur ne répond pas. » et « Réessayer » (spec UX §2.1).
        /// </summary>
        Injoignable,

        /// <summary>
        /// Le serveur refuse cette version par la réponse 426 : l'écran bloquant « Mise à jour
        /// nécessaire », sans retour (cadrage §14.1, spec UX §11.2).
        /// </summary>
        MiseAJourRequise,

        /// <summary>
        /// Le serveur accepte cette version : la séquence passe à l'étape suivante, sous le même
        /// écran d'attente (spec UX §2.1).
        /// </summary>
        VersionAcceptee,
    }

    /// <summary>
    /// La machine du contrôle de version (ADR client-07, « Démarrage et version »). Un seul seuil :
    /// la réponse 426, que le serveur rend à une version trop ancienne (cadrage §14.1), et que la
    /// classification des échanges rend en <see cref="IssueDEchange.MiseAJourRequise"/>. Ses
    /// entrées sont des valeurs, que lui donne <see cref="EtapeDeVersion"/>.
    /// </summary>
    public static class ControleDeVersion
    {
        /// <summary>L'état où mène l'issue du contrôle.</summary>
        /// <param name="issue">L'issue de l'échange, classée par
        /// <see cref="ClassificationDesEchanges"/>.</param>
        /// <returns>
        /// <see cref="EtatDuDemarrage.MiseAJourRequise"/> sur une 426 ;
        /// <see cref="EtatDuDemarrage.VersionAcceptee"/> sur un 2xx, quel que soit son corps, que
        /// le contrôle ne lit pas ; <see cref="EtatDuDemarrage.Injoignable"/> sinon : la seule issue
        /// offerte au joueur est « Réessayer », quelle que soit la panne (spec UX §2.1).
        /// </returns>
        public static EtatDuDemarrage ApresLaReponse(IssueDEchange issue) => issue switch
        {
            IssueDEchange.MiseAJourRequise => EtatDuDemarrage.MiseAJourRequise,
            IssueDEchange.Succes or IssueDEchange.ReponseInvalide => EtatDuDemarrage.VersionAcceptee,
            _ => EtatDuDemarrage.Injoignable,
        };
    }
}
