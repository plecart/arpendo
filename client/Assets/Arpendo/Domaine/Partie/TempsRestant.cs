using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>
    /// Le temps qui reste jusqu'à la fin d'une partie, au format adaptatif de la spec UX §7.1, « Le timer »,
    /// arrondi vers le bas.
    /// </summary>
    public sealed class TempsRestant
    {
        static readonly Unite Jour = new Unite(TimeSpan.FromDays(1), "tempsLuJour");
        static readonly Unite Heure = new Unite(TimeSpan.FromHours(1), "tempsLuHeure");
        static readonly Unite Minute = new Unite(TimeSpan.FromMinutes(1), "tempsLuMinute");
        static readonly Unite Seconde = new Unite(TimeSpan.FromSeconds(1), "tempsLuSeconde");

        static readonly TimeSpan DixMinutes = TimeSpan.FromMinutes(10);
        static readonly TimeSpan UnRien = TimeSpan.FromTicks(1);

        // Du plus long au plus court : le premier dont le temps restant atteint le minimum.
        static readonly Format[] Formats =
        {
            new Format(TimeSpan.FromDays(7) + UnRien, "tempsJours", Jour),
            new Format(TimeSpan.FromHours(48), "tempsJoursEtHeures", Jour, Heure),
            new Format(TimeSpan.FromHours(2), "tempsHeures", Heure),
            new Format(TimeSpan.FromHours(1), "tempsHeuresEtMinutes", Heure, Minute),
            new Format(DixMinutes, "tempsMinutes", Minute),
            new Format(UnRien, "tempsMinutesEtSecondes", Minute, Seconde),
        };

        TempsRestant(string texte, string lecture, bool sousDixMinutes, DateTimeOffset? prochainChangement)
        {
            Texte = texte;
            Lecture = lecture;
            SousDixMinutes = sousDixMinutes;
            ProchainChangement = prochainChangement;
        }

        /// <summary>Le texte affiché : « 2 j 04 h », ou « Terminée » une fois la partie écoulée.</summary>
        public string Texte { get; }

        /// <summary>
        /// Ce que dit le lecteur d'écran, en toutes lettres et au grain de <see cref="Texte"/>, sans ses zéros :
        /// « Temps restant : 2 jours et 4 heures », ou « Terminée ». La dernière seconde entamée se lit « 0 seconde ».
        /// </summary>
        public string Lecture { get; }

        /// <summary>Vrai à moins de 10 minutes de la fin, où le temps change de couleur ; faux une fois la partie
        /// écoulée.</summary>
        public bool SousDixMinutes { get; }

        /// <summary>Le premier instant où <see cref="Texte"/> ne sera plus le même ; <c>null</c> une fois la partie
        /// écoulée.</summary>
        public DateTimeOffset? ProchainChangement { get; }

        /// <summary>Le temps qui reste à un instant donné.</summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="fin">La fin de la partie, son <c>ends_at</c>.</param>
        /// <param name="maintenant">L'instant présent.</param>
        /// <returns>Le temps restant, composé.</returns>
        public static TempsRestant Lire(IReadOnlyDictionary<string, string> textes, DateTimeOffset fin, DateTimeOffset maintenant)
        {
            var reste = fin - maintenant;
            var format = Formats.FirstOrDefault(candidat => reste >= candidat.Minimum);
            if (format == null)
                return new TempsRestant(textes["tempsEcoule"], textes["tempsEcoule"], sousDixMinutes: false, prochainChangement: null);

            var quantites = format.Quantites(reste);
            return new TempsRestant(
                Composer(textes[format.Cle], quantites.Cast<object>().ToArray()),
                EnToutesLettres(textes, format.Unites.Zip(quantites, (unite, nombre) => (unite, nombre)).ToList()),
                reste < DixMinutes,
                fin - format.ResteAuChangement(reste));
        }

        /// <summary>
        /// Les textes les plus larges : un par format, au plus long temps qu'il affiche. Ils réservent la place du temps
        /// restant, que le passage d'un format à l'autre ne change donc pas.
        /// </summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <returns>Les textes, « Terminée » comprise.</returns>
        public static IEnumerable<string> LesPlusLarges(IReadOnlyDictionary<string, string> textes) =>
            // Juste sous le minimum d'un format commence le suivant ; sous celui du dernier, la fin.
            Formats.Select(format => format.Minimum - UnRien)
                .Append(TimeSpan.FromSeconds(DureeDePartie.Toutes.Max(duree => duree.Secondes)))
                .Select(reste => Lire(textes, DateTimeOffset.UnixEpoch + reste, DateTimeOffset.UnixEpoch).Texte);

        static string EnToutesLettres(IReadOnlyDictionary<string, string> textes, IReadOnlyList<(Unite unite, long nombre)> quantites)
        {
            var lus = quantites.Where(lu => lu.nombre > 0).DefaultIfEmpty(quantites.Last())
                .Select(lu => Composer(textes[lu.unite.Cle + (lu.nombre > 1 ? "s" : "")], lu.nombre));
            return Composer(textes["tempsLu"], lus.Aggregate((grand, petit) => Composer(textes["tempsLuEt"], grand, petit)));
        }

        static string Composer(string texte, params object[] valeurs) => string.Format(CultureInfo.InvariantCulture, texte, valeurs);

        // Le texte lu d'une quantité : la clé au singulier, suivie d'un « s » au pluriel.
        sealed class Unite
        {
            public readonly long Duree;
            public readonly string Cle;

            public Unite(TimeSpan duree, string cle)
            {
                Duree = duree.Ticks;
                Cle = cle;
            }
        }

        // Un format et ses unités, de la plus grande à la plus petite.
        sealed class Format
        {
            public readonly TimeSpan Minimum;
            public readonly string Cle;
            public readonly Unite[] Unites;

            public Format(TimeSpan minimum, string cle, params Unite[] unites)
            {
                Minimum = minimum;
                Cle = cle;
                Unites = unites;
            }

            public long[] Quantites(TimeSpan reste)
            {
                var ticks = reste.Ticks;
                var quantites = new long[Unites.Length];
                for (var rang = 0; rang < Unites.Length; rang++)
                {
                    quantites[rang] = ticks / Unites[rang].Duree;
                    ticks %= Unites[rang].Duree;
                }
                return quantites;
            }

            // L'affichage tient tant que ni la plus petite unité ni le format ne changent.
            public TimeSpan ResteAuChangement(TimeSpan reste)
            {
                var plancher = reste.Ticks - reste.Ticks % Unites.Last().Duree;
                return TimeSpan.FromTicks(Math.Max(plancher, Minimum.Ticks)) - UnRien;
            }
        }
    }
}
