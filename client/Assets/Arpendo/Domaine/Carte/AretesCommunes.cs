using System;
using System.Collections.Generic;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Apparie les côtés que deux tuiles partagent, sans la bibliothèque H3 (ADR client-10, « Décision », point 2).
    /// </summary>
    /// <remarks>
    /// Un côté se reconnaît à son milieu. Deux tuiles n'écrivent pas leurs sommets communs au bit près : quelques
    /// nanomètres les séparent, et, sur l'antiméridien, +180° et -180°. Le milieu se range donc dans une case d'un
    /// quadrillage, et se cherche aussi dans la case voisine quand il est à moins de <see cref="Tolerance"/> d'elle.
    /// </remarks>
    /// <typeparam name="T">Ce qui désigne un côté pour l'appelant.</typeparam>
    public sealed class AretesCommunes<T>
    {
        // Des cases de 1,2 m à l'équateur, quand les milieux de deux côtés sont à des dizaines de mètres.
        const int CasesParTour = 1 << 25;

        // En cases : un millimètre à l'équateur.
        const double Tolerance = 1e-3;

        static readonly double[] Decalages = { -Tolerance, Tolerance };

        // Les côtés vus d'une seule tuile, par case.
        readonly Dictionary<(int Colonne, int Rangee), T> seuls = new Dictionary<(int, int), T>();

        /// <summary>Cherche l'autre tuile de ce côté. Sans elle, le côté l'attend.</summary>
        /// <param name="debut">Un bout du côté.</param>
        /// <param name="fin">L'autre bout ; l'ordre des deux ne compte pas.</param>
        /// <param name="cote">Le côté, vu de sa tuile. À ne donner qu'une fois par tuile.</param>
        /// <param name="autre">Le même côté, vu de l'autre tuile, donné plus tôt.</param>
        /// <returns>Vrai si l'autre tuile l'avait donné.</returns>
        public bool Apparier(PointDeCarte debut, PointDeCarte fin, T cote, out T autre)
        {
            var est = EnCases(debut.Longitude + Angles.Normaliser(fin.Longitude - debut.Longitude) / 2);
            var nord = EnCases((debut.Latitude + fin.Latitude) / 2);
            foreach (var decalageEst in Decalages)
            {
                foreach (var decalageNord in Decalages)
                {
                    if (seuls.Remove(Case(est + decalageEst, nord + decalageNord), out autre))
                        return true;
                }
            }
            seuls.Add(Case(est, nord), cote);
            autre = default;
            return false;
        }

        static double EnCases(double degres) => degres / 360 * CasesParTour;

        // Un tour ramène à la même colonne.
        static (int, int) Case(double est, double nord)
        {
            var colonne = (int)Math.Floor(est) % CasesParTour;
            return (colonne < 0 ? colonne + CasesParTour : colonne, (int)Math.Floor(nord));
        }
    }
}
