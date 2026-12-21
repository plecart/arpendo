using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>
    /// Un faux relais de session : ses réponses à <c>JetonAcces</c>, dans l'ordre, en tâches déjà
    /// terminées, et la valeur de <c>forcer</c> à chaque appel. Les autres appels lèvent.
    /// </summary>
    sealed class FauxRelais : IRelaisDeSession
    {
        readonly Queue<ReponseDuRelais> jetons;

        public FauxRelais(params ReponseDuRelais[] jetons)
        {
            this.jetons = new Queue<ReponseDuRelais>(jetons);
        }

        /// <summary>La valeur de <c>forcer</c> à chaque appel de <c>JetonAcces</c>.</summary>
        public List<bool> Forces { get; } = new List<bool>();

        /// <summary>Appelée au début de chaque <c>JetonAcces</c>, si elle est posée.</summary>
        public Action AuJeton { get; set; }

        public Task<ReponseDuRelais> JetonAcces(bool forcer)
        {
            AuJeton?.Invoke();
            Forces.Add(forcer);
            return Task.FromResult(jetons.Dequeue());
        }

        public Task<ReponseDuRelais> SeConnecter() => throw new NotSupportedException();

        public Task<ReponseDuRelais> SeDeconnecter() => throw new NotSupportedException();

        public Task<ReponseDuRelais> SupprimerCompte() => throw new NotSupportedException();
    }
}
