using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>Un relais de session dont chaque appel rend aussitôt la réponse que le test lui donne.</summary>
    sealed class FauxRelais : IRelaisDeSession
    {
        public ReponseDuRelais Reponse { get; set; }

        public Task<ReponseDuRelais> SeConnecter() => Task.FromResult(Reponse);

        public Task<ReponseDuRelais> JetonAcces(bool forcer) => Task.FromResult(Reponse);

        public Task<ReponseDuRelais> SeDeconnecter() => Task.FromResult(Reponse);

        public Task<ReponseDuRelais> SupprimerCompte() => Task.FromResult(Reponse);
    }
}
