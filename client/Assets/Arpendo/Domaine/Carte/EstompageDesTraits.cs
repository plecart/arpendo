using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// L'estompage des traits de la couche des tuiles en dézoom (spec UX §3.3) : tous maigrissent ensemble.
    /// </summary>
    public static class EstompageDesTraits
    {
        // La demi-tuile, du centre au milieu d'un côté, sous laquelle les traits maigrissent, en dp. L'hypothèse de
        // l'essai de décembre 2026 : à régler à l'arrêt visuel de #215.
        const double DemiTuileSansEstompage = 24;

        // En mètres au sol : le côté moyen d'une tuile, 75,863783 m (h3-py 4.5.1, average_hexagon_edge_length(10, 'm')),
        // fois √3/2.
        // ponytail: une moyenne du globe, quand elle va de 52 à 72 m aux six positions publiques (h3-py 4.5.1) ; la
        // prendre au contour si l'écart se voit.
        const double DemiTuile = 65.7;

        /// <summary>La part de leur largeur que gardent les traits, au centre de la vue.</summary>
        /// <param name="vue">La vue.</param>
        /// <param name="hauteur">La hauteur de la vue, en dp.</param>
        /// <returns>De 0 à 1.</returns>
        public static double Part(VueDeCarte vue, double hauteur)
        {
            var enMetresMercator = DemiTuile / Angles.SinusCosinus(vue.Centre.Latitude).Cosinus;
            var enDp = enMetresMercator / ProjectionAuSol.MetresParDp(vue.Zoom, CameraDeCarte.ChampVertical, hauteur);
            return Math.Min(1, enDp / DemiTuileSansEstompage);
        }
    }
}
