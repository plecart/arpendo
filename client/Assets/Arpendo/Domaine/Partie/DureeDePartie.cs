using System;
using System.Collections.Generic;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// L'une des huit durées d'une partie, et le verrou de vol qu'elle fixe (cadrage §4.2) : leur seule
    /// table en C#, que <c>contrats/durees-partie.json</c> épingle. Le serveur a la sienne.
    /// </summary>
    public sealed class DureeDePartie
    {
        const int Minute = 60;
        const int Heure = 60 * Minute;
        const int Jour = 24 * Heure;

        // Le verrou de vol jusqu'à 4 h, puis au-delà (cadrage §4.2).
        const int VerrouCourt = 3 * Minute;
        const int VerrouLong = 5 * Minute;

        /// <summary>24 h, la durée présélectionnée (spec UX §5.1).</summary>
        public static readonly DureeDePartie Preselection = new DureeDePartie(Jour, VerrouLong);

        /// <summary>Les huit durées, dans l'ordre du sélecteur : 30 min, 1 h, 2 h, 4 h, 24 h, 48 h,
        /// 1 semaine, 1 mois — 30 jours (spec UX §5.1).</summary>
        public static readonly IReadOnlyList<DureeDePartie> Toutes = Array.AsReadOnly(new[]
        {
            new DureeDePartie(30 * Minute, VerrouCourt),
            new DureeDePartie(Heure, VerrouCourt),
            new DureeDePartie(2 * Heure, VerrouCourt),
            new DureeDePartie(4 * Heure, VerrouCourt),
            Preselection,
            new DureeDePartie(2 * Jour, VerrouLong),
            new DureeDePartie(7 * Jour, VerrouLong),
            new DureeDePartie(30 * Jour, VerrouLong),
        });

        DureeDePartie(int secondes, int verrouSecondes)
        {
            Secondes = secondes;
            VerrouSecondes = verrouSecondes;
        }

        /// <summary>La durée de la partie, en secondes : <c>duration_seconds</c>.</summary>
        public int Secondes { get; }

        /// <summary>Le verrou de vol de la partie, en secondes : <c>steal_cooldown_seconds</c>.</summary>
        public int VerrouSecondes { get; }
    }
}
