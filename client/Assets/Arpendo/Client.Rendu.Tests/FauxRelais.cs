using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un relais de session dont chaque appel rend aussitôt la réponse que le test lui donne ;
    /// <see cref="Connexion"/> remplace celle de <c>SeConnecter</c>, et <see cref="Deconnexion"/> celle de
    /// <c>SeDeconnecter</c>.
    /// </summary>
    public sealed class FauxRelais : IRelaisDeSession
    {
        public ReponseDuRelais Reponse { get; set; }

        /// <summary>Celle que lève <c>JetonAcces</c>, ou <c>null</c>.</summary>
        public Exception Exception { get; set; }

        public TaskCompletionSource<ReponseDuRelais> Connexion { get; set; }

        /// <summary>La réponse de <c>SeDeconnecter</c> ; <c>null</c> : <see cref="Reponse"/>.</summary>
        public ReponseDuRelais Deconnexion { get; set; }

        /// <summary>Le nombre d'appels de <c>SeDeconnecter</c>.</summary>
        public int Deconnexions { get; private set; }

        public Task<ReponseDuRelais> SeConnecter() => Connexion?.Task ?? Task.FromResult(Reponse);

        public Task<ReponseDuRelais> JetonAcces(bool forcer) =>
            Exception == null ? Task.FromResult(Reponse) : Task.FromException<ReponseDuRelais>(Exception);

        public Task<ReponseDuRelais> SeDeconnecter()
        {
            Deconnexions++;
            return Task.FromResult(Deconnexion ?? Reponse);
        }

        public Task<ReponseDuRelais> SupprimerCompte() => Task.FromResult(Reponse);
    }
}
