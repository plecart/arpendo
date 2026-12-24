using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Un faux compte qui retient ses réponses : il note chaque appel, dans l'ordre, et le test termine
    /// la tâche de l'appel qu'il veut.
    /// </summary>
    sealed class FauxCompte : ICompteDuJoueur
    {
        /// <summary>Les appels reçus : <c>compte</c>, <c>disponibilite:Alex</c>, <c>pseudo:Alex</c>.</summary>
        public List<string> Appels { get; } = new List<string>();

        public List<TaskCompletionSource<ReponseDuCompte>> Comptes { get; } = new List<TaskCompletionSource<ReponseDuCompte>>();

        public List<TaskCompletionSource<ReponseDeDisponibilite>> Disponibilites { get; } = new List<TaskCompletionSource<ReponseDeDisponibilite>>();

        public List<TaskCompletionSource<IssueAuthentifiee>> Envois { get; } = new List<TaskCompletionSource<IssueAuthentifiee>>();

        public Task<ReponseDuCompte> MonCompte() => Retenir("compte", Comptes);

        public Task<ReponseDeDisponibilite> Disponibilite(string pseudo) => Retenir("disponibilite:" + pseudo, Disponibilites);

        public Task<IssueAuthentifiee> ChoisirLePseudo(string pseudo) => Retenir("pseudo:" + pseudo, Envois);

        Task<T> Retenir<T>(string appel, List<TaskCompletionSource<T>> retenues)
        {
            Appels.Add(appel);
            var reponse = new TaskCompletionSource<T>();
            retenues.Add(reponse);
            return reponse.Task;
        }
    }
}
