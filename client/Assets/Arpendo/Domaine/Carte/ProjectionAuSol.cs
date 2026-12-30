using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Le sol sous un point de l'écran, pour une caméra inclinée dont tout l'écran est sous l'horizon.
    /// </summary>
    internal static class ProjectionAuSol
    {
        /// <summary>
        /// La distance de la caméra au centre de la vue, en mètres Mercator : deux largeurs d'une tuile web
        /// de ce zoom, comme la caméra du SDK Mapbox 3.2.0.
        /// </summary>
        public static double Distance(double zoom) => 2 * PointMercator.Circonference / Math.Pow(2, zoom);

        /// <summary>Les mètres Mercator que couvre un dp au centre de la vue, dans le sens de la largeur.</summary>
        /// <param name="zoom">Le zoom de Mapbox.</param>
        /// <param name="champVertical">Le champ de vision vertical, en degrés.</param>
        /// <param name="hauteur">La hauteur de la vue, en dp.</param>
        public static double MetresParDp(double zoom, double champVertical, double hauteur) =>
            Distance(zoom) / Focale(champVertical, hauteur);

        /// <summary>Le décalage au sol d'un point de l'écran, en mètres Mercator depuis le centre.</summary>
        /// <param name="ecran">Le point, en dp depuis le centre de la vue, y vers le bas.</param>
        /// <param name="vue">La vue, dont seuls le zoom et l'orientation comptent.</param>
        /// <param name="inclinaison">L'angle de la caméra sous l'horizon, en degrés.</param>
        /// <param name="champVertical">Le champ de vision vertical, en degrés.</param>
        /// <param name="hauteur">La hauteur de la vue, en dp.</param>
        public static (double Est, double Nord) Decalage(
            (double X, double Y) ecran, VueDeCarte vue, double inclinaison, double champVertical, double hauteur)
        {
            var (sinus, cosinus) = Angles.SinusCosinus(inclinaison);
            var (sinusDuCap, cosinusDuCap) = Angles.SinusCosinus(vue.Orientation);
            var distance = Distance(vue.Zoom);
            var focale = Focale(champVertical, hauteur);
            var versLeHaut = -ecran.Y;

            // Le rayon de l'œil au point de l'écran, allongé jusqu'au sol.
            var allongement = distance * sinus / (focale * sinus - versLeHaut * cosinus);
            var droite = ecran.X * allongement;
            var devant = allongement * (versLeHaut * sinus + focale * cosinus) - distance * cosinus;

            return (droite * cosinusDuCap + devant * sinusDuCap, devant * cosinusDuCap - droite * sinusDuCap);
        }

        // La distance de l'œil à l'écran, en dp.
        static double Focale(double champVertical, double hauteur) =>
            hauteur / 2 / Math.Tan(champVertical / 2 / Angles.DegresParRadian);
    }
}
