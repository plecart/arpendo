using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'étape de session de la séquence de démarrage (spec UX §2.1, étape 2) : le jeton d'accès du
    /// relais, <c>JetonAcces(false)</c>, ou l'écran où mène son absence.
    /// </summary>
    public sealed class EtapeDeSession : IEtapeDeDemarrage
    {
        readonly IRelaisDeSession relais;
        readonly Reprises reprises;

        /// <summary>Une étape de session.</summary>
        /// <param name="relais">Le relais de la session.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        public EtapeDeSession(IRelaisDeSession relais, Reprises reprises)
        {
            this.relais = relais;
            this.reprises = reprises;
        }

        /// <inheritdoc/>
        /// <returns><c>null</c> avec un <see cref="Jeton"/> : l'étape suivante ; l'arrêt d'une réponse sans
        /// jeton sinon (<see cref="EchecDEtape.Arret(ReponseDuRelais)"/>). Un jeton indisponible faute de réseau est
        /// repris par <see cref="Reprises"/>, jusqu'à une autre réponse.</returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            var reponse = await reprises.Mener(() => relais.JetonAcces(forcer: false), EchecDEtape.AReprendre);
            return reponse is Jeton ? null : EchecDEtape.Arret(reponse);
        }
    }
}
