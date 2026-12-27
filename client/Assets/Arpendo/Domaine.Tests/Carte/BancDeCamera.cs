using System;
using Arpendo.Domaine.Carte;
using NUnit.Framework;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>
    /// Une caméra au téléphone de référence, 360 × 800 dp, inclinée comme au jeu, et de quoi la juger
    /// sans ses formules : <see cref="AEcran"/> dessine un point du sol par la perspective, dans le sens
    /// inverse du calcul de la caméra, et <see cref="SolSous"/> le retrouve par les angles.
    /// </summary>
    sealed class BancDeCamera
    {
        /// <summary>Le point suivi au départ.</summary>
        public static readonly PointDeCarte Republique = new PointDeCarte(48.86745, 2.36350);

        /// <summary>Un point suivi un peu plus loin.</summary>
        public static readonly PointDeCarte Bastille = new PointDeCarte(48.85319, 2.36920);

        const double Rayon = 6378137;

        public BancDeCamera(double zoom = 16, double inclinaison = 60)
        {
            Camera = new CameraDeCarte(Republique, zoom, inclinaison, () => DureeIllisible ? throw new InvalidOperationException() : DureeDuRetourMs);
            Camera.Changee += () => Changements++;
        }

        public CameraDeCarte Camera { get; }

        /// <summary>Ce que vaut la durée d'un retour, à l'instant où la caméra la lit.</summary>
        public int DureeDuRetourMs { get; set; } = 600;

        /// <summary>Vrai quand lire la durée d'un retour lève une exception.</summary>
        public bool DureeIllisible { get; set; }

        /// <summary>Le nombre de <see cref="CameraDeCarte.Changee"/> levés.</summary>
        public int Changements { get; set; }

        // La distance de l'œil à l'écran, en dp.
        double Focale => Camera.Hauteur / 2 / Math.Tan(Radians(CameraDeCarte.ChampVertical / 2));

        /// <summary>Le point à tant de mètres Mercator du centre de la vue, vers l'est et le nord.</summary>
        public PointDeCarte AuSol(double est, double nord)
        {
            var (x, y) = Mercator(Camera.Vue.Centre);
            return new PointDeCarte(
                Degres(Math.Atan(Math.Sinh((y + nord) / Rayon))),
                Degres((x + est) / Rayon));
        }

        /// <summary>Le décalage d'un point au centre de la vue, en mètres Mercator.</summary>
        public (double Est, double Nord) DepuisLeCentre(PointDeCarte point)
        {
            var (x, y) = Mercator(point);
            var (centreX, centreY) = Mercator(Camera.Vue.Centre);
            return (x - centreX, y - centreY);
        }

        /// <summary>Où la perspective dessine un point du sol, en dp depuis le centre de la vue.</summary>
        public (double X, double Y) AEcran(PointDeCarte point)
        {
            var (est, nord) = DepuisLeCentre(point);
            var cap = Radians(Camera.Vue.Orientation);
            var devant = est * Math.Sin(cap) + nord * Math.Cos(cap);
            var droite = est * Math.Cos(cap) - nord * Math.Sin(cap);
            var inclinaison = Radians(Camera.Inclinaison);
            var profondeur = Camera.Distance + devant * Math.Cos(inclinaison);
            return (Focale * droite / profondeur, -Focale * devant * Math.Sin(inclinaison) / profondeur);
        }

        /// <summary>
        /// Le point du sol sous un point de l'écran, par la trigonométrie : l'angle du regard sous
        /// l'horizon donne sa distance au pied de la caméra.
        /// </summary>
        public PointDeCarte SolSous(double x, double y)
        {
            var inclinaison = Radians(Camera.Inclinaison);
            var regard = inclinaison + Math.Atan(y / Focale);
            var altitude = Camera.Distance * Math.Sin(inclinaison);
            var devant = altitude / Math.Tan(regard) - Camera.Distance * Math.Cos(inclinaison);
            var droite = altitude / Math.Sin(regard) * x / Math.Sqrt(Focale * Focale + y * y);
            var cap = Radians(Camera.Vue.Orientation);
            return AuSol(
                droite * Math.Cos(cap) + devant * Math.Sin(cap),
                devant * Math.Cos(cap) - droite * Math.Sin(cap));
        }

        /// <summary>Un doigt posé en un point, déplacé jusqu'à un autre, puis levé.</summary>
        public void Glisser(double x, double y, double versX, double versY)
        {
            Camera.Poser(0, x, y);
            Camera.Bouger(0, versX, versY);
            Camera.Lever(0);
        }

        /// <summary>La caméra passe en libre, sans que la vue bouge.</summary>
        public void Liberer() => Glisser(0, 0, CameraDeCarte.SeuilDeGlissement, 0);

        /// <summary>Deux doigts posés, au centre de la vue et à 100 dp à sa droite.</summary>
        public void PoserDeuxDoigts()
        {
            Camera.Poser(0, 0, 0);
            Camera.Poser(1, 100, 0);
        }

        /// <summary>Deux doigts tournent la carte, depuis le nord en haut, puis se lèvent.</summary>
        public void Tourner(double orientation)
        {
            PoserDeuxDoigts();
            // Le seuil d'abord, dans le même sens ; les doigts tournent à l'inverse de l'orientation.
            var seuil = -11 * Math.Sign(orientation);
            BougerLeSecond(seuil);
            BougerLeSecond(seuil - orientation / 2);
            BougerLeSecond(seuil - orientation);
            VerifierLOrientation(orientation);
            Camera.Lever(1);
            Camera.Lever(0);
        }

        /// <summary>Le second doigt à 100 dp du premier, à cet angle, dans le sens horaire de l'écran.</summary>
        public void BougerLeSecond(double degres)
        {
            var (x, y) = SurLeCercle(degres);
            Camera.Bouger(1, x, y);
        }

        /// <summary>Le point à 100 dp du centre de la vue, à cet angle, dans le sens horaire de l'écran.</summary>
        public static (double X, double Y) SurLeCercle(double degres) =>
            (100 * Math.Cos(Radians(degres)), 100 * Math.Sin(Radians(degres)));

        /// <summary>Vérifie le centre de la vue, au centimètre.</summary>
        public void VerifierLeCentre(PointDeCarte attendu)
        {
            var (est, nord) = DepuisLeCentre(attendu);
            Assert.That(est, Is.EqualTo(0).Within(0.01), "décalage est, en mètres");
            Assert.That(nord, Is.EqualTo(0).Within(0.01), "décalage nord, en mètres");
        }

        /// <summary>Vérifie l'orientation de la vue, au millionième de degré.</summary>
        public void VerifierLOrientation(double attendue) =>
            Assert.That(Camera.Vue.Orientation, Is.EqualTo(attendue).Within(1e-6), "orientation, en degrés");

        /// <summary>Vérifie qu'un point du sol se dessine sous le doigt, au dixième de dp.</summary>
        public void VerifierSousLeDoigt(PointDeCarte sol, double x, double y)
        {
            var (ecranX, ecranY) = AEcran(sol);
            Assert.That(ecranX, Is.EqualTo(x).Within(0.1), "x, en dp");
            Assert.That(ecranY, Is.EqualTo(y).Within(0.1), "y, en dp");
        }

        static (double X, double Y) Mercator(PointDeCarte point)
        {
            var latitude = Radians(point.Latitude);
            return (Rayon * Radians(point.Longitude), Rayon * Math.Log(Math.Tan(latitude) + 1 / Math.Cos(latitude)));
        }

        static double Radians(double degres) => degres * Math.PI / 180;

        static double Degres(double radians) => radians * 180 / Math.PI;
    }
}
