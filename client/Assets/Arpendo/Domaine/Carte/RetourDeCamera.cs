using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Un retour animé vers le nord en haut, en <i>ease-out cubic</i> : celui de « Recentrer », qui
    /// ramène aussi le centre et le zoom, ou celui du nord seul.
    /// </summary>
    internal sealed class RetourDeCamera
    {
        readonly VueDeCarte depart;
        readonly double zoomVise;
        readonly int dureeMs;
        double ecoulees;

        RetourDeCamera(VueDeCarte depart, EtatDeCamera? etatAvant, double zoomVise, int dureeMs)
        {
            this.depart = depart;
            this.zoomVise = zoomVise;
            this.dureeMs = dureeMs;
            EtatAvant = etatAvant;
        }

        /// <summary>L'état que « Recentrer » a quitté, à reprendre si un doigt l'interrompt ; <c>null</c>
        /// pour le nord seul, qui ne le change pas.</summary>
        public EtatDeCamera? EtatAvant { get; }

        public bool Fini => ecoulees >= dureeMs;

        public static RetourDeCamera VersLePoint(
            VueDeCarte depart, EtatDeCamera etatAvant, double zoomVise, int dureeMs) =>
            new RetourDeCamera(depart, etatAvant, zoomVise, dureeMs);

        public static RetourDeCamera VersLeNord(VueDeCarte depart, int dureeMs) =>
            new RetourDeCamera(depart, null, depart.Zoom, dureeMs);

        /// <summary>La vue après un temps de plus ; fini, exactement celle qu'il vise.</summary>
        /// <param name="ms">Le temps passé, en millisecondes.</param>
        /// <param name="centreVise">Le centre à cet instant : la cible peut bouger.</param>
        /// <param name="centre">Le centre courant, que le nord seul garde.</param>
        public VueDeCarte Avancer(double ms, PointDeCarte centreVise, PointDeCarte centre)
        {
            ecoulees += ms;
            var versLePoint = EtatAvant != null;
            if (Fini)
                return new VueDeCarte(versLePoint ? centreVise : centre, zoomVise, 0);

            var reste = Math.Pow(1 - ecoulees / dureeMs, 3);
            return new VueDeCarte(
                versLePoint ? PointMercator.Entre(centreVise, depart.Centre, reste) : centre,
                zoomVise + (depart.Zoom - zoomVise) * reste,
                depart.Orientation * reste);
        }
    }
}
