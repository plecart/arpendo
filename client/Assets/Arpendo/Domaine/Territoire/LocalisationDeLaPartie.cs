using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Partie;

namespace Arpendo.Domaine.Territoire
{
    /// <summary>
    /// Quand suivre le joueur (issue #228, décision 13) : dans la partie que trouve la séquence de démarrage, et
    /// de nouveau à chaque retour au premier plan, où une autorisation a pu être accordée ; plus du tout une
    /// fois sur l'Accueil.
    /// </summary>
    /// <remarks>
    /// La partie est oubliée, et le retour au premier plan ne la redémarre plus, quand elle est finie, quand la
    /// session est perdue, et à l'arrivée sur l'Accueil ou sur Connexion. Une autorisation manquante ou une mise
    /// à jour requise ne la fait pas oublier.
    /// </remarks>
    public sealed class LocalisationDeLaPartie
    {
        readonly ILocationProvider localisation;
        PartieActive partie;

        /// <summary>Une localisation sans partie.</summary>
        /// <param name="localisation">La localisation du joueur, pas encore démarrée.</param>
        public LocalisationDeLaPartie(ILocationProvider localisation)
        {
            this.localisation = localisation;
            localisation.Recu += Recevoir;
        }

        /// <summary>La séquence de démarrage a trouvé le joueur dans une partie : le suit.</summary>
        /// <param name="trouvee">La partie active.</param>
        public void EntrerEnPartie(PartieActive trouvee)
        {
            partie = trouvee;
            RevenirAuPremierPlan();
        }

        /// <summary>L'application revient au premier plan : suit de nouveau le joueur, s'il a une partie.</summary>
        public void RevenirAuPremierPlan()
        {
            if (partie != null)
                localisation.Demarrer(partie.Id, partie.EndsAt);
        }

        /// <summary>La séquence de démarrage s'arrête sur un écran.</summary>
        /// <param name="ecran">L'écran où arrive le joueur.</param>
        public void Arriver(EcranDeDemarrage ecran)
        {
            if (ecran == EcranDeDemarrage.Accueil || ecran == EcranDeDemarrage.Connexion)
                partie = null;
            if (ecran == EcranDeDemarrage.Accueil)
                localisation.Arreter();
        }

        void Recevoir(EvenementDeLocalisation evenement)
        {
            if (evenement is LocalisationArretee { Raison: RaisonDArret.Fin or RaisonDArret.Session })
                partie = null;
        }
    }
}
