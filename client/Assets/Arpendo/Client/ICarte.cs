using System;
using Arpendo.Domaine.Carte;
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
        /// Crée la carte et montre <see cref="CameraDeCarte.Vue"/>, caméra principale comprise, puis en suit
        /// chaque changement. Appelée une fois.
        /// </summary>
        /// <param name="camera">La caméra dont la carte montre la vue. Elle ne lui donne rien : les doigts et
        /// le temps lui viennent de l'interface (<see cref="Carte.SurfaceDeLaCarte"/>).</param>
        /// <param name="jetonCourant">Rend le jeton Mapbox à employer, ou <c>null</c> quand aucun n'est
        /// valide ; à relire à chaque emploi, en mémoire seulement. <c>null</c> lui-même dans l'éditeur,
        /// où la carte prend le jeton du poste.</param>
        void Afficher(CameraDeCarte camera, Func<string> jetonCourant);

        /// <summary>
        /// Le logo que le fournisseur des données exige sur la carte, à montrer tel quel (spec UX §7.0) ;
        /// connu après <see cref="Afficher"/>. <c>null</c> si la carte n'a pas de données à attribuer.
        /// </summary>
        Texture2D Logo { get; }
    }
}
