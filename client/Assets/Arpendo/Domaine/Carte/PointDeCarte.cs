using System;

namespace Arpendo.Domaine.Carte
{
    /// <summary>Un point de la carte, en degrés WGS 84.</summary>
    public readonly struct PointDeCarte : IEquatable<PointDeCarte>
    {
        /// <summary>Un point.</summary>
        /// <param name="latitude">La latitude, en degrés.</param>
        /// <param name="longitude">La longitude, en degrés.</param>
        /// <exception cref="ArgumentOutOfRangeException">L'une des deux est infinie ou <c>NaN</c>.</exception>
        public PointDeCarte(double latitude, double longitude)
        {
            Latitude = Mesure.Finie(latitude, nameof(latitude));
            Longitude = Mesure.Finie(longitude, nameof(longitude));
        }

        /// <summary>La latitude, en degrés.</summary>
        public double Latitude { get; }

        /// <summary>La longitude, en degrés.</summary>
        public double Longitude { get; }

        /// <inheritdoc/>
        public bool Equals(PointDeCarte autre) => (Latitude, Longitude).Equals((autre.Latitude, autre.Longitude));

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is PointDeCarte autre && Equals(autre);

        /// <inheritdoc/>
        public override int GetHashCode() => (Latitude, Longitude).GetHashCode();

        /// <inheritdoc/>
        public override string ToString() => FormattableString.Invariant($"({Latitude}, {Longitude})");
    }
}
