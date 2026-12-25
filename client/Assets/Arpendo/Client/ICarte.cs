using System;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La carte vue du client (ADR client-03, décision 3), réduite à ce qu'<see cref="Amorce"/>
    /// appelle. Elle ne connaît aucun type Mapbox : <c>Arpendo.Carte</c> l'implémente avec le SDK,
    /// <see cref="CarteAbsente"/> sans lui.
    /// </summary>
    public interface ICarte
    {
        /// <summary>
        /// Crée la carte et l'affiche sur <paramref name="vue"/>, caméra principale comprise.
        /// Appelée une fois.
        /// </summary>
        /// <param name="vue">La vue de départ.</param>
        /// <param name="jetonCourant">Rend le jeton Mapbox à employer, ou <c>null</c> quand aucun n'est
        /// valide ; à relire à chaque emploi, en mémoire seulement. <c>null</c> lui-même dans l'éditeur,
        /// où la carte prend le jeton du poste.</param>
        void Afficher(VueDeCarte vue, Func<string> jetonCourant);

        /// <summary>
        /// Le logo que le fournisseur des données exige sur la carte, à montrer tel quel (spec UX §7.0) ;
        /// connu après <see cref="Afficher"/>. <c>null</c> si la carte n'a pas de données à attribuer.
        /// </summary>
        Texture2D Logo { get; }
    }

    /// <summary>
    /// Ce que montre la carte : un centre, un zoom et une inclinaison.
    /// </summary>
    public readonly struct VueDeCarte
    {
        /// <summary>Latitude du centre, en degrés (WGS 84), positive au nord.</summary>
        public readonly double Latitude;

        /// <summary>Longitude du centre, en degrés (WGS 84), positive à l'est.</summary>
        public readonly double Longitude;

        /// <summary>Niveau de zoom des tuiles web : chaque niveau double l'échelle.</summary>
        public readonly float Zoom;

        /// <summary>
        /// Angle de visée de la caméra sous l'horizon, en degrés : 90 regarde à la verticale. C'est
        /// le sens du pitch du SDK Mapbox pour Unity (<c>Quaternion.Euler(Pitch, Bearing, 0)</c>).
        /// </summary>
        public readonly float Inclinaison;

        /// <summary>Crée une vue.</summary>
        /// <param name="latitude">Voir <see cref="Latitude"/>.</param>
        /// <param name="longitude">Voir <see cref="Longitude"/>.</param>
        /// <param name="zoom">Voir <see cref="Zoom"/>.</param>
        /// <param name="inclinaison">Voir <see cref="Inclinaison"/>.</param>
        public VueDeCarte(double latitude, double longitude, float zoom, float inclinaison)
        {
            Latitude = latitude;
            Longitude = longitude;
            Zoom = zoom;
            Inclinaison = inclinaison;
        }
    }
}
