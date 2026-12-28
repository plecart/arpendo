using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// L'attribution que Mapbox exige sur toute carte de son SDK (spec UX §7.0) : son logo et ses trois
    /// liens, sur une plaque au bas de la zone sûre, hors des coins arrondis de l'écran, dans le
    /// calque <see cref="Calque.Attribution"/>. Hors de la plaque, elle ne capte aucun toucher ; la plaque et ses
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

        readonly Bouton[] _liens;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="logo">Le logo de Mapbox, montré tel quel.</param>
        /// <param name="surface">La surface de la carte, à qui vont les glissements.</param>
        /// <param name="ouvrir">Ouvre une adresse hors de l'application ; par défaut,
        /// <see cref="Application.OpenURL"/>.</param>
        public VueDeLAttribution(IReadOnlyDictionary<string, string> textes, Texture2D logo, SurfaceDeLaCarte surface, Action<string> ouvrir = null)
        {
            ouvrir ??= Application.OpenURL;
            _liens = Adresses.Select(lien =>
            {
                var bouton = Bouton.Lien(textes[lien.Cle]);
                bouton.clicked += () => ouvrir(lien.Adresse);
                return bouton;
            }).ToArray();

            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");
            var image = new Image { image = logo, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.AddToClassList("attribution__logo");
            var rangee = new Bloc("attribution__rangee", image);
            foreach (var lien in _liens)
                rangee.Add(lien);
            // Un tap ne traverse pas la plaque vers la carte.
            Plaque = new Bloc("attribution", rangee, new Bloc("attribution__contour")) { pickingMode = PickingMode.Position };
            foreach (var prise in _liens.Prepend(Plaque))
                prise.AddManipulator(new CessionDuDoigt(surface));
            var zone = new ZoneSure(horsDesCoins: true);
            zone.AddToClassList("attribution__zone");
            zone.Add(Plaque);
            Add(zone);
        }

        /// <summary>
        /// La plaque. Sa hauteur, <c>layout.height</c>, est celle qu'elle occupe au bas de l'écran, et
        /// son <see cref="GeometryChangedEvent"/> en dit chaque changement : ce qui est posé au-dessus d'elle
        /// remonte quand elle passe sur plusieurs lignes (spec UX §7.0).
        /// </summary>
        public VisualElement Plaque { get; }

        /// <summary>Ajoute à la hiérarchie d'accessibilité un nœud par lien.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var lien in _liens)
                lien.AjouterA(hierarchie);
        }
    }
}
