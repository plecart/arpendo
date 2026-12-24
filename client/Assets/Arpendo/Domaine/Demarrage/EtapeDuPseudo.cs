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

        /// <inheritdoc/>
        /// <returns><c>null</c> si le compte a un pseudo ; l'arrêt sur le choix du pseudo s'il n'en a pas ;
        /// sans jeton d'accès, ce qu'en fait l'étape de session, reprise faute de réseau comprise
        /// (<see cref="JetonManquant"/>) ; sinon, la modale du compte banni, la mise à jour, ou le serveur
        /// injoignable, celui aussi d'un compte illisible.</returns>
        public async Task<ArretDuDemarrage> Executer()
        {
            // Le réseau absent et un 429 de l'échange lui-même, ClientHttp les a déjà repris.
            var lu = await reprises.Mener(() => compte.MonCompte(), rendu => JetonManquant.AReprendre(rendu.Issue.SansJeton));
            if (lu.Pseudo != null)
                return null;
            if (lu.Id != null)
                return ArretDuDemarrage.ChoixDuPseudo;
            if (lu.Issue.SansJeton != null)
                return JetonManquant.Arret(lu.Issue.SansJeton);
            return lu.Issue.Echange.Issue switch
            {
                IssueDEchange.CompteBanni => ArretDuDemarrage.ApresUnePerte(CauseDePerte.Banni),
                IssueDEchange.MiseAJourRequise => ArretDuDemarrage.MiseAJour,
                _ => ArretDuDemarrage.ServeurInjoignable,
            };
        }
    }
}
