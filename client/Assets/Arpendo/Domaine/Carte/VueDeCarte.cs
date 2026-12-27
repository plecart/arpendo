using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Ce que la caméra regarde : son centre, son zoom et son orientation.</summary>
    public readonly struct VueDeCarte : IEquatable<VueDeCarte>
    {
        /// <summary>Une vue.</summary>
        /// <param name="centre">Le point au centre de la vue.</param>
        /// <param name="zoom">Le zoom de Mapbox.</param>
        /// <param name="orientation">Le cap que regarde le haut de l'écran, en degrés, dans
        /// ]-180, 180].</param>
        public VueDeCarte(PointDeCarte centre, double zoom, double orientation)
        {
            Centre = centre;
            Zoom = zoom;
            Orientation = orientation;
        }

        /// <summary>Le point au centre de la vue.</summary>
        public PointDeCarte Centre { get; }

        /// <summary>Le zoom de Mapbox.</summary>
        public double Zoom { get; }

        /// <summary>
        /// Le cap que regarde le haut de l'écran, en degrés dans le sens horaire depuis le nord, dans
        /// ]-180, 180] : le <c>bearing</c> du SDK.
        /// </summary>
        public double Orientation { get; }

        /// <inheritdoc/>
        public bool Equals(VueDeCarte autre) =>
            (Centre, Zoom, Orientation).Equals((autre.Centre, autre.Zoom, autre.Orientation));

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is VueDeCarte autre && Equals(autre);

        /// <inheritdoc/>
        public override int GetHashCode() => (Centre, Zoom, Orientation).GetHashCode();

        /// <inheritdoc/>
        public override string ToString() =>
            FormattableString.Invariant($"{Centre}, zoom {Zoom}, orientation {Orientation}°");
    }
}
