using System.Collections.Generic;
using System.Globalization;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Partie
{
    /// <summary>Le score d'un joueur : ses tuiles, et les points qu'elles valent.</summary>
    public sealed class Score
    {
        /// <summary>
        /// Le plus large que le cadre de l'écran Jeu réserve : les 3 000 tuiles de la partie de l'essai (issue #214,
        /// décision 13).
        /// </summary>
        public static readonly Score LePlusLarge = new Score(3000, 300000);

        /// <summary>Un score reçu.</summary>
        /// <param name="tuiles">Le nombre de tuiles possédées.</param>
        /// <param name="points">Les points.</param>
        public Score(int tuiles, long points)
        {
            Tuiles = tuiles;
            Points = points;
        }

        /// <summary>Le nombre de tuiles possédées.</summary>
        public int Tuiles { get; }

        /// <summary>Les points.</summary>
        public long Points { get; }
    }

    /// <summary>Ce que l'écran Jeu montre et dit d'un score, reçu ou non (spec UX §7.1).</summary>
    public sealed class ScoreAffiche
    {
        // Le séparateur des milliers ne coupe pas le nombre en fin de ligne.
        static readonly NumberFormatInfo Nombres = new NumberFormatInfo { NumberGroupSeparator = "\u00A0" };

        ScoreAffiche(string tuiles, string points, string lecture)
        {
            Tuiles = tuiles;
            Points = points;
            Lecture = lecture;
        }

        /// <summary>Le nombre de tuiles, « 124 », ou « — ».</summary>
        public string Tuiles { get; }

        /// <summary>Les points, « 12 400 pts », ou « — pts ».</summary>
        public string Points { get; }

        /// <summary>Ce que dit le lecteur d'écran : « 124 hexagones, 12 400 points ».</summary>
        public string Lecture { get; }

        /// <summary>Le score, composé.</summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        /// <param name="score">Le score, ou <c>null</c> s'il n'est pas encore reçu : il ne s'affiche jamais 0.</param>
        /// <returns>Ce qui s'affiche et ce qui se lit.</returns>
        public static ScoreAffiche Lire(IReadOnlyDictionary<string, string> textes, Score score)
        {
            if (score == null)
                return new ScoreAffiche(textes["scoreInconnu"], string.Format(textes["scorePoints"], textes["scoreInconnu"]), textes["scoreLuInconnu"]);

            var (tuiles, points) = (Separer(score.Tuiles), Separer(score.Points));
            return new ScoreAffiche(
                tuiles,
                string.Format(textes["scorePoints"], points),
                string.Format(textes["scoreLu"], Accorder(textes, "scoreLuTuile", score.Tuiles, tuiles), Accorder(textes, "scoreLuPoint", score.Points, points)));
        }

        static string Separer(long nombre) => nombre.ToString("N0", Nombres);

        // La clé au singulier, suivie d'un « s » à partir de 2, comme dans TempsRestant.
        static string Accorder(IReadOnlyDictionary<string, string> textes, string cle, long nombre, string ecrit) =>
            string.Format(textes[cle + (nombre > 1 ? "s" : "")], ecrit);
    }
}
