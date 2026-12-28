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
    /// liens, centrés dans le cadre du bas de l'écran (§7.1), hors de ses coins arrondis, dans le calque
    /// <see cref="Calque.Attribution"/>. Hors du cadre, elle ne capte aucun toucher ; le cadre et ses liens ne
    /// gardent que le tap (<see cref="CessionDuDoigt"/>).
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

        // Les hauteurs du cadre (§7.1), en dp : sur un écran étroit, sur un large, et au-dessus de la zone sûre.
        const float HauteurEtroite = 66f, HauteurLarge = 72f, LargeurDUnEcranLarge = 411f, AuDessusDeLaZoneSure = 40f;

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
            AddToClassList("attribution");
            var image = new Image { image = logo, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.AddToClassList("attribution__logo");
            var rangee = new Bloc("attribution__rangee", image);
            foreach (var lien in _liens)
                rangee.Add(lien);
            var zone = new ZoneSure(enHaut: false, horsDesCoins: true);
            zone.AddToClassList("attribution__zone");
            zone.Add(rangee);
            // Un tap ne traverse pas le cadre vers la carte.
            Cadre = new Bloc("attribution__cadre", zone) { pickingMode = PickingMode.Position };
            foreach (var prise in _liens.Prepend(Cadre))
                prise.AddManipulator(new CessionDuDoigt(surface));
            Add(Cadre);
            Add(new BordDuCadre());

            RegisterCallback<GeometryChangedEvent>(_ => Dimensionner());
            Systeme.Suivre(this, Dimensionner);
        }

        /// <summary>
        /// Le cadre du bas. Sa hauteur, <c>layout.height</c>, est celle qu'il occupe au bas de l'écran, zone sûre
        /// comprise, et son <see cref="GeometryChangedEvent"/> en dit chaque changement : ce qui est posé au-dessus
        /// de lui suit son bord (spec UX §7.1).
        /// </summary>
        public VisualElement Cadre { get; }

        /// <summary>Ajoute à la hiérarchie d'accessibilité un nœud par lien.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var lien in _liens)
                lien.AjouterA(hierarchie);
        }

        // La plus petite hauteur du cadre ; la mention, plus haute, l'agrandit.
        void Dimensionner()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            if (pixelsParUnite <= 0f)
                return;
            var systeme = Systeme.Courant;
            var normale = systeme.TailleDeLEcran.x / pixelsParUnite < LargeurDUnEcranLarge ? HauteurEtroite : HauteurLarge;
            Cadre.style.minHeight = Mathf.Max(normale, systeme.ZoneSure.yMin / pixelsParUnite + AuDessusDeLaZoneSure);
        }
    }
}
