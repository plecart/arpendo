using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// L'interface autour de la carte : avant son ouverture, le bandeau qui dit pourquoi elle tarde (spec
    /// UX §3.2, « États ») ; ensuite, la surface de ses gestes (§7.2) et l'attribution de ses données (§7.0). À
    /// créer une fois les écrans du démarrage retirés : le bandeau n'a qu'un emplacement (§2.4).
    /// </summary>
    public sealed class HabillageDeLaCarte
    {
        // La clé, dans Textes, du texte de chaque condition de BandeauDeLaCarte.
        static readonly IReadOnlyDictionary<ConditionDuBandeau, string> Cles = new Dictionary<ConditionDuBandeau, string>
        {
            [ConditionDuBandeau.PasDeReseau] = "bandeauPasDeReseau",
            [ConditionDuBandeau.ServeurInjoignable] = "bandeauServeurInjoignable",
        };

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        // Aucune de ces conditions n'a d'action.
        readonly VueDuBandeau _bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
        // La pile ne lit au lecteur d'écran qu'une hiérarchie : le bandeau et l'attribution la partagent.
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();

        /// <summary>L'habillage d'une carte qui n'est pas encore ouverte, sans bandeau.</summary>
        /// <param name="calques">La pile où il se pose.</param>
        /// <param name="textes">La table des textes.</param>
        public HabillageDeLaCarte(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            (_calques, _textes) = (calques, textes);
            calques[Calque.Bandeau].Add(_bandeau);
            _bandeau.AjouterA(_hierarchie);
            calques.Offrir(Calque.Ecran, _hierarchie);
        }

        /// <summary>Montre la condition au bandeau, ou le retire.</summary>
        /// <param name="condition">Celle de <see cref="Domaine.Carte.BandeauDeLaCarte"/>, ou <c>null</c>.</param>
        public void Signaler(ConditionDuBandeau? condition)
        {
            var vraies = new Dictionary<ConditionDuBandeau, string>();
            if (condition is ConditionDuBandeau vraie)
                vraies.Add(vraie, _textes[Cles[vraie]]);
            _bandeau.Afficher(vraies);
        }

        /// <summary>La carte s'est ouverte : plus de bandeau, ses gestes, et l'attribution de ses données.</summary>
        /// <param name="camera">La caméra que mènent les doigts.</param>
        /// <param name="logo">Le logo de Mapbox (<see cref="ICarte.Logo"/>) ; <c>null</c> sans données de
        /// Mapbox : pas d'attribution.</param>
        public void Ouvrir(CameraDeCarte camera, Texture2D logo)
        {
            Signaler(null);
            var surface = new SurfaceDeLaCarte(camera);
            _calques[Calque.Ecran].Add(surface);
            if (logo == null)
                return;
            var attribution = new VueDeLAttribution(_textes, logo, surface);
            _calques[Calque.Attribution].Add(attribution);
            attribution.AjouterA(_hierarchie);
            _calques.Offrir(Calque.Ecran, _hierarchie);
        }
    }
}
