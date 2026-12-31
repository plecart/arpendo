using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// L'interface autour de la carte : le bandeau qui dit pourquoi elle tarde, puis pourquoi ses tuiles manquent
    /// (spec UX §3.2, « États ») ; à son ouverture, la surface de ses gestes et « Recentrer » (§7.2), et
    /// l'attribution de ses données (§7.0). À créer une fois les écrans du démarrage retirés : le bandeau n'a qu'un emplacement (§2.4).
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
        readonly CadreDuBas _cadreDuBas;
        // Aucune de ces conditions n'a d'action.
        readonly VueDuBandeau _bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
        // La pile ne lit au lecteur d'écran qu'une hiérarchie : tout l'habillage la partage.
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();

        /// <summary>L'habillage d'une carte qui n'est pas encore ouverte, sans bandeau.</summary>
        /// <param name="calques">La pile où il se pose.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="cadreDuHaut">Le haut du cadre de l'écran Jeu : le bandeau se pose sous lui, et le lecteur d'écran
        /// le lit d'abord.</param>
        /// <param name="cadreDuBas">Le bas du cadre : la mention et « Recentrer » le suivent.</param>
        public HabillageDeLaCarte(Calques calques, IReadOnlyDictionary<string, string> textes, CadreDuHaut cadreDuHaut, CadreDuBas cadreDuBas)
        {
            (_calques, _textes, _cadreDuBas) = (calques, textes, cadreDuBas);
            cadreDuHaut.AjouterA(_hierarchie);
            _bandeau.LigneAuDessus = cadreDuHaut;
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
            // Le bandeau s'en va, ou revient, sans changer de texte ; animations coupées, sans transition non plus.
            RythmeDuRendu.Reveiller();
        }

        /// <summary>La carte s'est ouverte : ses gestes, « Recentrer » et l'attribution. Le bandeau est à qui le signale.</summary>
        /// <param name="camera">La caméra que mènent les doigts.</param>
        /// <param name="logo">Le logo de Mapbox (<see cref="ICarte.Logo"/>) ; <c>null</c> sans données de
        /// Mapbox : pas d'attribution.</param>
        public void Ouvrir(CameraDeCarte camera, Texture2D logo)
        {
            var surface = new SurfaceDeLaCarte(camera);
            _calques[Calque.Ecran].Add(surface);
            var recentrer = new VueDeRecentrer(_textes, camera, surface, _cadreDuBas);
            _calques[Calque.Controles].Add(recentrer);
            recentrer.AjouterA(_hierarchie);
            if (logo != null)
            {
                var attribution = new VueDeLAttribution(_textes, logo, surface, _cadreDuBas);
                _calques[Calque.Attribution].Add(attribution);
                attribution.AjouterA(_hierarchie);
            }
            _calques.Offrir(Calque.Ecran, _hierarchie);
        }
    }
}
