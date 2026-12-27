using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Les angles de la caméra, en degrés.</summary>
    internal static class Angles
    {
        public const double DegresParRadian = 180 / Math.PI;

        /// <summary>Le même angle, dans ]-180, 180].</summary>
        public static double Normaliser(double degres)
        {
            var reste = Math.IEEERemainder(degres, 360);
            return reste <= -180 ? reste + 360 : reste;
        }

        public static (double Sinus, double Cosinus) SinusCosinus(double degres) =>
            (Math.Sin(degres / DegresParRadian), Math.Cos(degres / DegresParRadian));
    }
}
