using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Un point de la carte en Web Mercator, en mètres, là où la caméra calcule.</summary>
    internal readonly struct PointMercator
    {
        /// <summary>La circonférence de la terre, 40 075 016,686 m : le côté du carré de Mercator.</summary>
        public const double Circonference = 2 * Math.PI * Rayon;

        const double Rayon = 6378137;

        // Les bords du carré de Mercator : ±85,05° de latitude, ±180° de longitude.
        static readonly double LatitudeMaximale = Math.Atan(Math.Sinh(Math.PI)) * Angles.DegresParRadian;
        const double LongitudeMaximale = 180;

        readonly double est;
        readonly double nord;

        PointMercator(double est, double nord)
        {
            this.est = est;
            this.nord = nord;
        }

        public static PointMercator De(PointDeCarte point) => new PointMercator(
            Rayon * point.Longitude / Angles.DegresParRadian,
            Rayon * Math.Log(Math.Tan(Math.PI / 4 + point.Latitude / Angles.DegresParRadian / 2)));

        /// <summary>Le point lui-même, ou le plus proche sur le bord du carré de Mercator.</summary>
        public static PointDeCarte DansLeCarre(PointDeCarte point) => new PointDeCarte(
            Math.Clamp(point.Latitude, -LatitudeMaximale, LatitudeMaximale),
            Math.Clamp(point.Longitude, -LongitudeMaximale, LongitudeMaximale));

        /// <summary>Le point à cette part du chemin, en ligne droite sur la carte.</summary>
        public static PointDeCarte Entre(PointDeCarte depart, PointDeCarte arrivee, double part)
        {
            // Sans chemin à faire, le point exact, que l'aller-retour en Mercator arrondirait.
            if (depart.Equals(arrivee))
                return depart;
            var (de, vers) = (De(depart), De(arrivee));
            return de.Decaler((vers.est - de.est) * part, (vers.nord - de.nord) * part).EnDegres();
        }

        public PointMercator Decaler(double versEst, double versNord) =>
            new PointMercator(est + versEst, nord + versNord);

        /// <summary>Le chemin d'ici à l'autre point, le plus court en longitude : il traverse l'antiméridien s'il le
        /// faut.</summary>
        public (double Est, double Nord) Vers(PointMercator autre) =>
            (Math.IEEERemainder(autre.est - est, Circonference), autre.nord - nord);

        public PointDeCarte EnDegres() => new PointDeCarte(
            (2 * Math.Atan(Math.Exp(nord / Rayon)) - Math.PI / 2) * Angles.DegresParRadian,
            est / Rayon * Angles.DegresParRadian);
    }
}
