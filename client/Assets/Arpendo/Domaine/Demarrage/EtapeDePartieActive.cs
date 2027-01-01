using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'étape « ai-je une partie active ? » de la séquence de démarrage (spec UX §2.1, étape 3) : s'arrête
    /// sur l'Accueil si le joueur n'en a pas. Elle n'y mène que sur la réponse du serveur, jamais par
    /// défaut : un joueur dont la partie est en cours croirait sa partie perdue.
    /// </summary>
    public sealed class EtapeDePartieActive : IEtapeDeDemarrage
    {
        readonly IPartieDuJoueur partie;
        readonly Reprises reprises;
        readonly Func<string> pseudo;
        readonly Action<PartieActive> trouvee;

        /// <summary>Une étape de partie active.</summary>
        /// <param name="partie">La partie du joueur.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        /// <param name="pseudo">Le pseudo du joueur, que l'étape met dans son arrêt sur l'Accueil : lu quand elle
        /// s'arrête, car un autre compte a pu se connecter depuis le déroulé précédent.</param>
        /// <param name="trouvee">Reçoit la partie active, avant l'étape suivante ; jamais <c>null</c>.</param>
        public EtapeDePartieActive(IPartieDuJoueur partie, Reprises reprises, Func<string> pseudo, Action<PartieActive> trouvee)
        {
            this.partie = partie;
            this.reprises = reprises;
            this.pseudo = pseudo;
            this.trouvee = trouvee;
        }

        /// <inheritdoc/>
        /// <returns><c>null</c> si le joueur a une partie active ; l'arrêt sur l'Accueil, avec la lecture de
        /// l'avertissement et le pseudo, s'il n'en a pas ; sinon, l'arrêt d'une route à jeton non lue, reprise faute de
        /// réseau comprise (<see cref="EchecDEtape"/>).</returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            var lue = await reprises.Mener(() => partie.MaPartie(avecReprises: true), rendu => EchecDEtape.AReprendre(rendu.Issue.SansJeton));
            if (lue.Partie != null)
            {
                trouvee(lue.Partie);
                return null;
            }
            return lue.Lue ? ArretDuDemarrage.Accueil(lue.AvertissementLu, pseudo()) : EchecDEtape.Arret(lue.Issue);
        }
    }
}
