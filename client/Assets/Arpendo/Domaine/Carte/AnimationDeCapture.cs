using System;
using Arpendo.Domaine.Interface;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// L'animation d'une tuile capturée (spec UX §3.3) : elle prend sa couleur en <c>motion-map</c>, et son bord
    /// s'épaissit puis revient.
    /// </summary>
    public static class AnimationDeCapture
    {
        /// <summary>La durée de l'animation entière, en millisecondes.</summary>
        public static int DureeMs => Math.Max(Mouvement.MapMs, Mouvement.PulsationMs);

        /// <summary>Où en est l'animation.</summary>
        /// <param name="ecouleMs">Le temps écoulé depuis la capture, en millisecondes.</param>
        /// <returns>La part de la nouvelle couleur, puis celle de l'épaisseur que prend le bord au plus fort de la
        /// pulsation, de 0 à 1.</returns>
        public static (double Couleur, double Pulsation) A(double ecouleMs)
        {
            // Les deux courbes de la spec §1.6 : ease-out cubic à l'aller ; au retour, ease-in cubic.
            var retour = 2 * Part(ecouleMs, Mouvement.PulsationMs) - 1;
            return (1 - Cube(1 - Part(ecouleMs, Mouvement.MapMs)), 1 - Cube(Math.Abs(retour)));
        }

        static double Part(double ecouleMs, int dureeMs) => Math.Min(1, Math.Max(0, ecouleMs / dureeMs));

        static double Cube(double valeur) => valeur * valeur * valeur;
    }
}
