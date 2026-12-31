using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// L'attribution que Mapbox exige sur toute carte de son SDK (spec UX §7.0) : son logo et ses trois
    /// liens, centrés dans le cadre du bas de l'écran (<see cref="CadreDuBas"/>), hors de ses coins arrondis, sur
    /// une bande de ce cadre, dans le calque <see cref="Calque.Attribution"/>, au-dessus des voiles. La bande et les
    /// liens ne gardent que le tap (<see cref="CessionDuDoigt"/>).
    /// </summary>
    public sealed class VueDeLAttribution : VisualElement
    {
        // Chaque lien, par la clé de son texte. « Improve this map » ne porte pas la position de la carte,
        // qui est celle du joueur : elle ne quitte pas l'appareil (cadrage §11.2).
        static readonly (string Cle, string Adresse)[] Adresses =
        {
            ("attributionMapbox", "https://www.mapbox.com/about/maps"),
            ("attributionOpenStreetMap", "https://www.openstreetmap.org/copyright"),
            ("attributionAmeliorer", "https://apps.mapbox.com/feedback/"),
        };

        // Ce que le cadre garde au-dessus de la mention : --space-1, de Commun.uss.
        const float AuDessusDeLaMention = 4f;

        readonly Bouton[] _liens;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="logo">Le logo de Mapbox, montré tel quel.</param>
        /// <param name="surface">La surface de la carte, à qui vont les glissements.</param>
        /// <param name="cadre">Le cadre où elle se tient, qui grandit avec elle.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public VueDeLAttribution(IReadOnlyDictionary<string, string> textes, Texture2D logo, SurfaceDeLaCarte surface, CadreDuBas cadre, Action<string> ouvrir = null)
        {
            ouvrir ??= Application.OpenURL;
            _liens = Adresses.Select(lien =>
            {
                var bouton = Bouton.Lien(textes[lien.Cle]);
                bouton.clicked += () => ouvrir(lien.Adresse);
                // Touché au-dessus d'une boîte modale, il lui prendrait le focus, et le retour Android avec.
                bouton.focusable = false;
                return bouton;
            }).ToArray();

            pickingMode = PickingMode.Ignore;
            AddToClassList("attribution");
            var image = new Image { image = logo, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.AddToClassList("attribution__logo");
            var rangee = new Bloc("attribution__rangee", image);
            foreach (var lien in _liens)
                rangee.Add(lien);
            var zone = new ZoneSure(enHaut: false, horsDesCoins: true);
            zone.AddToClassList("attribution__zone");
            zone.Add(rangee);
            // Un tap ne traverse pas la bande vers la carte, ni vers un voile qu'il fermerait.
            var bande = new Bloc("attribution__bande") { pickingMode = PickingMode.Position };
            foreach (var prise in _liens.Prepend<VisualElement>(bande))
                prise.AddManipulator(new CessionDuDoigt(surface));
            Add(bande);
            Add(zone);

            void SuivreLeCadre() => style.height = cadre.layout.height;

            cadre.RegisterCallback<GeometryChangedEvent>(_ => SuivreLeCadre());
            SuivreLeCadre();
            rangee.RegisterCallback<GeometryChangedEvent>(_ => cadre.Mention = bande.worldBound.yMax - rangee.worldBound.yMin + AuDessusDeLaMention);
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité un nœud par lien.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var lien in _liens)
                lien.AjouterA(hierarchie);
        }
    }
}
