using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Tests.Reseau
{
    /// <summary>
    /// Un faux serveur derrière <see cref="ITentativeHttp"/> : il rend, dans l'ordre, les échanges
    /// nommés par leur mot (<see cref="Echanges.De"/>), chacun au corps <c>{ 1 }</c>, et note chaque
    /// tentative reçue.
    /// </summary>
    sealed class FauxServeur : ITentativeHttp
    {
        /// <summary>Une tentative reçue.</summary>
        public sealed class Tentative
        {
            public string Methode;
            public string Url;
            public Dictionary<string, string> Entetes;
            public byte[] Corps;
            public int DelaiSecondes;
        }

        readonly Queue<EchangeHttp> echanges;

        public FauxServeur(params string[] mots)
        {
            echanges = new Queue<EchangeHttp>(mots.Select(mot => new EchangeHttp(Echanges.De(mot), new byte[] { 1 })));
        }

        /// <summary>Les tentatives reçues, dans l'ordre.</summary>
        public List<Tentative> Tentatives { get; } = new List<Tentative>();

        public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes) =>
            Repondre("GET", url, entetes, null, delaiSecondes);

        public Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes) =>
            Repondre(methode, url, entetes, corps, delaiSecondes);

        Task<EchangeHttp> Repondre(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes)
        {
            Tentatives.Add(new Tentative
            {
                Methode = methode,
                Url = url,
                Entetes = entetes.ToDictionary(e => e.Key, e => e.Value),
                Corps = corps,
                DelaiSecondes = delaiSecondes,
            });
            return Task.FromResult(echanges.Dequeue());
        }
    }
}
