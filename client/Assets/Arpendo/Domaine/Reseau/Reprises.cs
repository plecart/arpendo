using System;
using System.Threading.Tasks;

namespace Arpendo.Domaine.Reseau
{
    /// <summary>
    /// Les reprises d'un échange que le réseau absent empêche (cadrage §10.2, « Reconnexion avec
    /// espacement progressif » ; ADR backend-11, « Décision », point 4) : la tentative est rejouée
    /// après un espacement de 1 s, doublé à chaque coupure consécutive et plafonné à 30 s, jusqu'à ce
    /// qu'elle passe. Une instance par processus, partagée par tout ce qui reprend un échange : la
    /// vue y lit le réseau absent, pour le bandeau de priorité 6 (spec UX §2.4).
    /// </summary>
    /// <remarks>
    /// Seuls le réseau absent et un 429 à court délai sont repris. Le serveur injoignable, le délai
    /// dépassé et le 5xx sont rendus à l'appelant dès la première tentative : au démarrage, ils
    /// mènent à « Réessayer » (spec UX §2.1 ; décision 4 de l'issue #188).
    /// </remarks>
    public sealed class Reprises
    {
        // Cadrage §10.2 : « 1 s, 2 s, 4 s… plafonné à ~30 s » ; ADR backend-11, point 4 : « de 1 s à 30 s ».
        const int PremierEspacementSecondes = 1;
        const int PlafondSecondes = 30;

        // Spec UX §2.1 : l'écran d'attente est muet pendant ces pauses, 10 s au plus en tout, en plus
        // de la durée des tentatives.
        const int AttenteDes429Secondes = 10;

        readonly Func<TimeSpan, Task> attendre;

        /// <summary>Des reprises.</summary>
        /// <param name="attendre">L'attente d'un délai : <c>Task.Delay</c>, ou une fausse horloge
        /// dans les tests.</param>
        /// <exception cref="ArgumentNullException"><paramref name="attendre"/> est <c>null</c>.</exception>
        public Reprises(Func<TimeSpan, Task> attendre)
        {
            this.attendre = attendre ?? throw new ArgumentNullException(nameof(attendre));
        }

        /// <summary>
        /// Vrai pendant les attentes qui suivent une tentative sans réseau, faux dès qu'une tentative
        /// passe ou que la reprise finit sur une exception — et pendant l'attente d'un 429, qui a
        /// trouvé le réseau.
        /// </summary>
        public bool ReseauAbsent { get; private set; }

        /// <summary>Signalé à chaque bascule de <see cref="ReseauAbsent"/>, jamais sans elle.</summary>
        public event Action ReseauAbsentChange;

        /// <summary>L'espacement qui suit la n-ième coupure consécutive : 1 s, 2 s, 4 s… jusqu'à 30 s.</summary>
        /// <param name="coupures">Le nombre de coupures consécutives, 1 ou plus.</param>
        /// <returns>Le délai avant la tentative suivante.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="coupures"/> est sous 1.</exception>
        public static TimeSpan Espacement(int coupures)
        {
            if (coupures < 1)
                throw new ArgumentOutOfRangeException(nameof(coupures), coupures, "Un espacement suit au moins une coupure.");
            var secondes = PremierEspacementSecondes;
            for (var coupure = 1; coupure < coupures && secondes < PlafondSecondes; coupure++)
                secondes = Math.Min(secondes * 2, PlafondSecondes);
            return TimeSpan.FromSeconds(secondes);
        }

        /// <summary>
        /// Mène une tentative jusqu'à ce qu'elle passe :
        /// <list type="bullet">
        /// <item><description><see cref="IssueDEchange.PasDeReseau"/> : une coupure, et
        /// <see cref="ReseauAbsent"/> ; l'espacement de cette coupure, puis une nouvelle
        /// tentative ;</description></item>
        /// <item><description><see cref="IssueDEchange.TropDeRequetes"/> : l'attente de son
        /// <c>Retry-After</c>, 1 s au moins, qui ne compte pas comme une coupure : l'espacement
        /// suivant est celui qu'il aurait été sans lui ; puis une nouvelle tentative. Ces attentes
        /// tiennent ensemble en 10 s : au démarrage, rien ne les dit à l'écran (spec UX §2.1). Un 429
        /// qui les dépasserait, ou sans <c>Retry-After</c> lisible, est rendu : l'appelant n'attend
        /// jamais moins que ce que le serveur demande ;</description></item>
        /// <item><description>toute autre issue, ou aucun échange : la tentative passe, et elle est
        /// rendue.</description></item>
        /// </list>
        /// Le compte des coupures et les 10 s sont propres à cet appel : le suivant repart de zéro.
        /// Une exception de la tentative, de <paramref name="echangeDe"/> ou de l'attente remonte telle
        /// quelle, et <see cref="ReseauAbsent"/> redevient faux : plus rien ne reprend.
        /// </summary>
        /// <typeparam name="T">Ce que rend la tentative.</typeparam>
        /// <param name="tentative">Une tentative.</param>
        /// <param name="echangeDe">L'échange classé que porte ce qu'elle rend, ou <c>null</c> si elle
        /// n'en porte pas : elle passe alors.</param>
        /// <returns>Ce que rend la première tentative qui passe. Les continuations reprennent sur le
        /// contexte de l'appelant.</returns>
        public async Task<T> Mener<T>(Func<Task<T>> tentative, Func<T, EchangeClasse> echangeDe)
        {
            var coupures = 0;
            var resteDes429 = AttenteDes429Secondes;
            try
            {
                while (true)
                {
                    var resultat = await tentative();
                    var echange = echangeDe(resultat);
                    var issue = echange?.Issue;
                    Signaler(issue == IssueDEchange.PasDeReseau);
                    if (issue == IssueDEchange.PasDeReseau)
                    {
                        await attendre(Espacement(++coupures));
                    }
                    // 1 s au moins : un délai nul, répété, n'entamerait jamais les 10 s.
                    else if (issue == IssueDEchange.TropDeRequetes && echange.DelaiSecondes is int demande
                        && Math.Max(1, demande) is var delai && delai <= resteDes429)
                    {
                        resteDes429 -= delai;
                        await attendre(TimeSpan.FromSeconds(delai));
                    }
                    else
                    {
                        return resultat;
                    }
                }
            }
            finally
            {
                // Plus rien ne reprend : ni le retour, ni une exception ne laissent le réseau absent.
                Signaler(false);
            }
        }

        void Signaler(bool absent)
        {
            if (absent == ReseauAbsent)
                return;
            ReseauAbsent = absent;
            ReseauAbsentChange?.Invoke();
        }
    }
}
