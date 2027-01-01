using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Demarrage
{
    /// <summary>
    /// L'étape du pseudo de la séquence de démarrage, après la session (spec UX §4.1 ; issue #189) : lit
    /// le compte, et s'arrête sur l'écran du choix du pseudo s'il n'en a pas. Une application fermée avant
    /// le choix y revient au lancement suivant.
    /// </summary>
    public sealed class EtapeDuPseudo : IEtapeDeDemarrage
    {
        readonly ICompteDuJoueur compte;
        readonly Reprises reprises;

        /// <summary>Une étape du pseudo.</summary>
        /// <param name="compte">Le compte du joueur.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        public EtapeDuPseudo(ICompteDuJoueur compte, Reprises reprises)
        {
            this.compte = compte;
            this.reprises = reprises;
        }

        /// <summary>Le pseudo du compte à sa dernière lecture ; <c>null</c> avant elle, ou si elle n'en a pas
        /// rendu.</summary>
        public string Pseudo { get; private set; }

        /// <inheritdoc/>
        /// <returns><c>null</c> si le compte a un pseudo ; l'arrêt sur le choix du pseudo s'il n'en a pas ;
        /// sinon, l'arrêt d'une route à jeton non lue, reprise faute de réseau comprise
        /// (<see cref="EchecDEtape"/>).</returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            // Le réseau absent et un 429 de l'échange lui-même, ClientHttp les a déjà repris.
            var lu = await reprises.Mener(() => compte.MonCompte(), rendu => EchecDEtape.AReprendre(rendu.Issue.SansJeton));
            Pseudo = lu.Pseudo;
            if (Pseudo != null)
                return null;
            return lu.Id != null ? ArretDuDemarrage.ChoixDuPseudo : EchecDEtape.Arret(lu.Issue);
        }
    }
}
