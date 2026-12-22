using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un relais de session dont chaque appel rend aussitôt la réponse que le test lui donne ;
    /// <see cref="Connexion"/> remplace celle de <c>SeConnecter</c>.
    /// </summary>
    public sealed class FauxRelais : IRelaisDeSession
    {
        public ReponseDuRelais Reponse { get; set; }

        /// <summary>Celle que lève <c>JetonAcces</c>, ou <c>null</c>.</summary>
        public Exception Exception { get; set; }

        public TaskCompletionSource<ReponseDuRelais> Connexion { get; set; }

        public Task<ReponseDuRelais> SeConnecter() => Connexion?.Task ?? Task.FromResult(Reponse);

        public Task<ReponseDuRelais> JetonAcces(bool forcer) =>
            Exception == null ? Task.FromResult(Reponse) : Task.FromException<ReponseDuRelais>(Exception);

        public Task<ReponseDuRelais> SeDeconnecter() => Task.FromResult(Reponse);

        public Task<ReponseDuRelais> SupprimerCompte() => Task.FromResult(Reponse);
    }
}
