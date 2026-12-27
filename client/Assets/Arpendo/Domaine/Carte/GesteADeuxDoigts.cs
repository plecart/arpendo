using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Un pincement : ce dont la carte zoome et tourne d'un mouvement des doigts au suivant. Jamais depuis
    /// le début du geste : passé une butée du zoom, revenir agit aussitôt.
    /// </summary>
    internal sealed class GesteADeuxDoigts
    {
        // En degrés, compté depuis le début du geste.
        const double SeuilDeRotation = 10;

        // En dp : deux doigts confondus n'ont pas d'écart à comparer.
        const double EcartMinimal = 1;

        double ecart;
        double angle;
        double cumul;
        bool tourne;

        /// <summary>Le début du geste, les doigts là où ils sont, en dp.</summary>
        public GesteADeuxDoigts((double X, double Y) premier, (double X, double Y) second)
        {
            (ecart, angle) = Mesurer(premier, second);
        }

        /// <summary>Les doigts ont bougé.</summary>
        /// <returns>Les niveaux de zoom gagnés, et les degrés dont les doigts ont tourné, dans le sens
        /// horaire de l'écran ; 0 tant que le seuil de rotation n'est pas passé, mouvement qui le passe
        /// compris.</returns>
        public (double Zoom, double Rotation) Suivre((double X, double Y) premier, (double X, double Y) second)
        {
            var (ecartPrecedent, anglePrecedent) = (ecart, angle);
            (ecart, angle) = Mesurer(premier, second);
            var rotation = Angles.Normaliser(angle - anglePrecedent);

            var tournait = tourne;
            cumul += rotation;
            tourne |= Math.Abs(cumul) >= SeuilDeRotation;
            return (Math.Log(ecart / ecartPrecedent, 2), tournait ? rotation : 0);
        }

        // L'écran a y vers le bas : l'angle y croît dans le sens horaire.
        static (double Ecart, double Angle) Mesurer((double X, double Y) premier, (double X, double Y) second)
        {
            var (x, y) = (second.X - premier.X, second.Y - premier.Y);
            return (Math.Max(EcartMinimal, Math.Sqrt(x * x + y * y)), Math.Atan2(y, x) * Angles.DegresParRadian);
        }
    }
}
