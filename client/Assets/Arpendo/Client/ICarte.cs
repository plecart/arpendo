using System;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using UnityEngine;

namespace Arpendo.Client
{
    /// <summary>
    /// La carte vue du client (ADR client-03, décision 3), réduite à ce qu'il en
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
        /// <param name="vibrer">Donne un retour haptique léger : la carte l'appelle à chaque capture
        /// (<see cref="CapturerLaTuile"/>).</param>
        void Afficher(CameraDeCarte camera, Func<string> jetonCourant, Action vibrer);

        /// <summary>
        /// Remplace ma couleur et toutes les tuiles de la couche (spec UX §3.3), avant ou après <see cref="Afficher"/>.
        /// Rien d'autre ne la vide : un chargement qui échoue n'appelle rien, et les dernières tuiles connues restent.
        /// </summary>
        /// <param name="maCouleur">Mon <c>color_id</c> ; absent ou hors de la palette, aucune tuile n'est à
        /// prendre.</param>
        /// <param name="ensemble">Les tuiles possédées ; vide, la couche ne montre rien.</param>
        /// <exception cref="ArgumentOutOfRangeException">Un index n'est pas celui d'une tuile : rien n'a changé.</exception>
        void RemplacerLesTuiles(int? maCouleur, IEnumerable<EtatDeTuile> ensemble);

        /// <summary>Change des tuiles de la couche, ensemble, sans animation ni vibration, avant ou après
        /// <see cref="Afficher"/>.</summary>
        /// <param name="changements">L'état que prend chaque tuile.</param>
        /// <exception cref="ArgumentOutOfRangeException">Une tuile possédée n'a pas l'index d'une tuile : rien n'a
        /// changé.</exception>
        void ChangerLesTuiles(IEnumerable<EtatDeTuile> changements);

        /// <summary>
        /// Capture la tuile où se trouve le joueur : elle prend ma couleur, animée, et le téléphone vibre, même quand le
        /// système coupe les animations (spec UX §3.3). Sans effet si elle a déjà ma couleur ; avant
        /// <see cref="Afficher"/>, elle change comme par <see cref="ChangerLesTuiles"/>. L'animation se termine d'un coup
        /// si cette tuile ou une de ses voisines change avant sa fin, ou si une autre capture commence.
        /// </summary>
        /// <param name="tuile">Son index H3.</param>
        /// <exception cref="ArgumentOutOfRangeException">L'index n'est pas celui d'une tuile : rien n'a changé.</exception>
        void CapturerLaTuile(ulong tuile);

        /// <summary>
        /// Le logo que le fournisseur des données exige sur la carte, à montrer tel quel (spec UX §7.0) ;
        /// connu après <see cref="Afficher"/>. <c>null</c> si la carte n'a pas de données à attribuer.
        /// </summary>
        Texture2D Logo { get; }
    }
}
