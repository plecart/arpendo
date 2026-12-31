using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// L'attente entre deux essais manqués de suite : 30 s, puis 1, 2, 4, 8 et 15 min aux suivants. Il ne tient
    /// ni minuterie ni horloge.
    /// </summary>
    sealed class Espacement
    {
        // L'attente après le n-ième essai manqué de suite ; la dernière est le plafond.
        static readonly TimeSpan[] Attentes =
        {
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(2),
            TimeSpan.FromMinutes(4),
            TimeSpan.FromMinutes(8),
            TimeSpan.FromMinutes(15),
        };

        int manques;
        TimeSpan attente;

        // null : à dater au prochain EnCours.
        DateTimeOffset? debut;

        /// <summary>Un essai de plus est manqué : l'attente suivante commence.</summary>
        /// <param name="maintenant">Son début ; <c>null</c> pour le prochain <see cref="EnCours"/>.</param>
        /// <param name="delai">Le délai à attendre à sa place ; <c>null</c> pour la suivante.</param>
        public void Manquer(DateTimeOffset? maintenant = null, TimeSpan? delai = null)
        {
            attente = delai ?? Attentes[Math.Min(manques, Attentes.Length - 1)];
            manques++;
            debut = maintenant;
        }

        /// <summary>Un essai n'a rien dit : la même attente recommence. Sans effet hors d'une suite d'essais manqués.</summary>
        /// <param name="maintenant">Son début.</param>
        public void Recommencer(DateTimeOffset maintenant) => debut = maintenant;

        /// <summary>Allonge l'attente à ce délai, si elle est plus courte ; hors d'une suite d'essais manqués, elle en
        /// commence une.</summary>
        public void AttendreAuMoins(TimeSpan delai)
        {
            manques = Math.Max(1, manques);
            if (delai > attente)
                attente = delai;
        }

        /// <summary>Un essai a réussi : plus d'attente, et la suivante sera la première.</summary>
        public void RemettreAZero() => manques = 0;

        /// <summary>Vrai tant que l'essai suivant doit attendre.</summary>
        public bool EnCours(DateTimeOffset maintenant)
        {
            if (manques == 0)
                return false;
            // Une horloge corrigée en arrière fait repartir l'attente, au lieu de la geler jusqu'à ce
            // qu'elle rattrape son début.
            if (debut == null || maintenant < debut)
                debut = maintenant;
            return maintenant - debut < attente;
        }
    }
}
