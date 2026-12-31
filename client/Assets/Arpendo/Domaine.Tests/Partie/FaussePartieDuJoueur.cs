using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Partie;

namespace Arpendo.Domaine.Tests.Partie
{
    /// <summary>
    /// Une fausse partie qui retient ses réponses : elle note chaque appel, dans l'ordre, et le test termine
    /// la tâche de l'appel qu'il veut.
    /// </summary>
    sealed class FaussePartieDuJoueur : IPartieDuJoueur
    {
        /// <summary>Les appels reçus : <c>partie</c> (<c>partie+reprises</c> avec elles), <c>code:K7MP2Q</c>,
        /// <c>creer:86400:3</c>, <c>rejoindre:K7MP2Q:3</c>, <c>avertissement</c>.</summary>
        public List<string> Appels { get; } = new List<string>();

        public List<TaskCompletionSource<ReponseDeMaPartie>> Parties { get; } = new List<TaskCompletionSource<ReponseDeMaPartie>>();

        public List<TaskCompletionSource<ReponseDInvitation>> Codes { get; } = new List<TaskCompletionSource<ReponseDInvitation>>();

        public List<TaskCompletionSource<ReponseDeParticipation>> Entrees { get; } = new List<TaskCompletionSource<ReponseDeParticipation>>();

        public List<TaskCompletionSource<IssueAuthentifiee>> Avertissements { get; } = new List<TaskCompletionSource<IssueAuthentifiee>>();

        /// <summary>L'issue que rend aussitôt <see cref="DaterLAvertissement"/>, sans être retenue ; <c>null</c>, elle
        /// l'est.</summary>
        public IssueAuthentifiee AvertissementImmediat { get; set; }

        public Task<ReponseDeMaPartie> MaPartie(bool avecReprises) => Retenir(avecReprises ? "partie+reprises" : "partie", Parties);

        public Task<ReponseDInvitation> VerifierLeCode(string code) => Retenir("code:" + code, Codes);

        public Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId) => Retenir($"creer:{duree.Secondes}:{colorId}", Entrees);

        public Task<ReponseDeParticipation> Rejoindre(string code, int colorId) => Retenir($"rejoindre:{code}:{colorId}", Entrees);

        public Task<IssueAuthentifiee> DaterLAvertissement()
        {
            var date = Retenir("avertissement", Avertissements);
            if (AvertissementImmediat != null)
                Avertissements.Last().SetResult(AvertissementImmediat);
            return date;
        }

        Task<T> Retenir<T>(string appel, List<TaskCompletionSource<T>> retenues)
        {
            Appels.Add(appel);
            var reponse = new TaskCompletionSource<T>();
            retenues.Add(reponse);
            return reponse.Task;
        }
    }
}
