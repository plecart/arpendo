using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Le bouton « Recentrer » (spec UX §7.2), en bas à droite de la zone sûre, dans le calque
    /// <see cref="Calque.Controles"/> : affiché tant que <see cref="CameraDeCarte.RecentrerVisible"/>. Il ne garde
    /// que le tap (<see cref="CessionDuDoigt"/>).
    /// </summary>
    /// <remarks>
    /// Le bouton se retire dès le tap, mais sa place garde le toucher tant que la carte revient : le second tap
    /// d'un double tap arrêterait le retour. Ailleurs, un doigt posé l'arrête.
    /// </remarks>
    public sealed class VueDeRecentrer : VisualElement
    {
        // La plaque de l'attribution à la taille de police normale, que la place du bouton compte déjà (§7.0).
        const float PlaqueNormale = 32f;

        readonly CameraDeCarte _camera;
        readonly Bouton _bouton;
        readonly Bloc _place;
        readonly OuvertureAnimee _ouverture;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="camera">La caméra qu'il ramène.</param>
        /// <param name="surface">La surface de la carte, à qui vont les glissements.</param>
        /// <param name="plaque">La plaque de l'attribution (<see cref="VueDeLAttribution.Plaque"/>), dont il suit la
        /// place et la hauteur ; <c>null</c> sans attribution.</param>
        public VueDeRecentrer(IReadOnlyDictionary<string, string> textes, CameraDeCarte camera, SurfaceDeLaCarte surface, VisualElement plaque)
        {
            _camera = camera;
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");

            _bouton = Bouton.Flottant(Icone.Recentrer, textes["recentrer"]);
            _bouton.clicked += camera.Recentrer;
            var cadre = new Bloc("recentrer", _bouton);
            _ouverture = new OuvertureAnimee(cadre);
            _place = new Bloc("recentrer__place", cadre);
            _bouton.AddManipulator(new CessionDuDoigt(surface));
            _place.AddManipulator(new CessionDuDoigt(surface));
            // Avec la plaque, il monte de ce qui l'écarte des coins de l'écran.
            var zone = new ZoneSure(horsDesCoins: plaque != null);
            zone.AddToClassList("recentrer__zone");
            zone.Add(_place);
            Add(zone);

            plaque?.RegisterCallback<GeometryChangedEvent>(_ => zone.style.marginBottom = Mathf.Max(0f, plaque.layout.height - PlaqueNormale));
            camera.Changee += Suivre;
            Suivre();
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité le nœud du bouton, inactif quand il est masqué.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            _bouton.AjouterA(hierarchie);
            // Le bouton ne se remet pas en page quand son cadre glisse, ni quand sa place remonte.
            _ouverture.Finie += hierarchie.RefreshNodeFrames;
            _place.RegisterCallback<GeometryChangedEvent>(_ => hierarchie.RefreshNodeFrames());
        }

        void Suivre()
        {
            if (_camera.RecentrerVisible)
                _ouverture.Ouvrir();
            else
                _ouverture.Fermer();
            _place.pickingMode = _camera.EnRetour ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
