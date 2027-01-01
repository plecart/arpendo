using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un relais de session dont chaque appel rend aussitôt la réponse que le test lui donne,
    /// <see cref="Reponse"/>, sauf celles que les propriétés suivantes remplacent ou retardent.
    /// </summary>
    public sealed class FauxRelais : IRelaisDeSession
    {
        public ReponseDuRelais Reponse { get; set; }

        /// <summary>Celle que lève <c>JetonAcces</c>, ou <c>null</c>.</summary>
        public Exception Exception { get; set; }

        /// <summary>La réponse de <c>SeConnecter</c>, à donner plus tard ; <c>null</c> : aussitôt.</summary>
        public TaskCompletionSource<ReponseDuRelais> Connexion { get; set; }

        /// <summary>La réponse de <c>JetonAcces</c>, à donner plus tard ; <c>null</c> : aussitôt.</summary>
        public TaskCompletionSource<ReponseDuRelais> Attente { get; set; }

        /// <summary>La réponse de <c>SeDeconnecter</c> ; <c>null</c> : <see cref="Reponse"/>.</summary>
        public ReponseDuRelais Deconnexion { get; set; }

        /// <summary>La réponse de <c>SeDeconnecter</c> et de <c>SupprimerCompte</c>, à donner plus tard ; <c>null</c> :
        /// aussitôt.</summary>
        public TaskCompletionSource<ReponseDuRelais> Sortie { get; set; }

        /// <summary>Le nombre d'appels de <c>SeDeconnecter</c>.</summary>
        public int Deconnexions { get; private set; }

        /// <summary>Le nombre d'appels de <c>SupprimerCompte</c>.</summary>
        public int Suppressions { get; private set; }

        public Task<ReponseDuRelais> SeConnecter() => Connexion?.Task ?? Task.FromResult(Reponse);

        public Task<ReponseDuRelais> JetonAcces(bool forcer) =>
            Attente != null ? Attente.Task : Exception == null ? Task.FromResult(Reponse) : Task.FromException<ReponseDuRelais>(Exception);

        public Task<ReponseDuRelais> SeDeconnecter()
        {
            Deconnexions++;
            return Sortie?.Task ?? Task.FromResult(Deconnexion ?? Reponse);
        }

        public Task<ReponseDuRelais> SupprimerCompte()
        {
            Suppressions++;
            return Sortie?.Task ?? Task.FromResult(Reponse);
        }
    }
}
