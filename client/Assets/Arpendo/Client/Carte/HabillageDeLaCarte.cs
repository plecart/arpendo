using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// L'interface autour de la carte : le cadre, et le bandeau qui dit la session perdue (spec UX §2.4), pourquoi la carte
    /// tarde, puis pourquoi ses tuiles manquent (§3.2, « États ») ; à son ouverture, la surface de ses gestes et
    /// « Recentrer » (§7.2), et l'attribution de ses données (§7.0). Elle se retire d'un bloc, écran et lecteur d'écran,
    /// et se repose telle quelle. À poser une fois les écrans du démarrage retirés : le bandeau n'a qu'un emplacement.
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
        readonly VueDuBandeau _bandeau;
        // Tout ce qu'elle met dans la pile, et où.
        readonly List<(Calque Calque, VisualElement Vue)> _vues;
        // La pile ne lit au lecteur d'écran qu'une hiérarchie : tout l'habillage la partage.
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        ConditionDuBandeau? _deLaCarte;
        string _sessionPerdue;

        /// <summary>L'habillage d'une carte qui n'est pas encore ouverte, sans bandeau, hors de la pile.</summary>
        /// <param name="calques">La pile où il se pose.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="cadreDuHaut">Le haut du cadre de l'écran Jeu : le bandeau se pose sous lui, et le lecteur d'écran
        /// le lit d'abord.</param>
        /// <param name="cadreDuBas">Le bas du cadre : la mention et « Recentrer » le suivent.</param>
        public HabillageDeLaCarte(Calques calques, IReadOnlyDictionary<string, string> textes, CadreDuHaut cadreDuHaut, CadreDuBas cadreDuBas)
        {
            (_calques, _textes, _cadreDuBas) = (calques, textes, cadreDuBas);
            _bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string> { [ActionDuBandeau.SeConnecter] = textes["bandeauSeConnecter"] })
            {
                LigneAuDessus = cadreDuHaut,
            };
            _bandeau.ActionDemandee += _ => ConnexionDemandee?.Invoke();
            _vues = new List<(Calque, VisualElement)> { (Calque.Cadre, cadreDuHaut), (Calque.Cadre, cadreDuBas), (Calque.Bandeau, _bandeau) };
            cadreDuHaut.AjouterA(_hierarchie);
            _bandeau.AjouterA(_hierarchie);
        }

        /// <summary>Le joueur a touché « Se connecter ».</summary>
        public event Action ConnexionDemandee;

        /// <summary>La clé, dans la table, du texte de la session perdue (<see cref="Domaine.Partie.SessionEnPartie"/>), ou
        /// <c>null</c>. Elle l'emporte au bandeau sur la condition de la carte, qui revient après elle.</summary>
        public string SessionPerdue
        {
            set
            {
                _sessionPerdue = value;
                ActualiserLeBandeau();
            }
        }

        /// <summary>Pose tout l'habillage dans la pile.</summary>
        public void Poser()
        {
            foreach (var (calque, vue) in _vues)
                _calques[calque].Add(vue);
            _calques.Offrir(Calque.Ecran, _hierarchie);
        }

        /// <summary>Retire tout l'habillage de la pile, jusqu'au prochain <see cref="Poser"/>.</summary>
        public void Retirer()
        {
            foreach (var (_, vue) in _vues)
                vue.RemoveFromHierarchy();
            _calques.Offrir(Calque.Ecran, null);
        }

        /// <summary>Montre la condition de la carte au bandeau, ou la retire.</summary>
        /// <param name="condition">Celle de <see cref="Domaine.Carte.BandeauDeLaCarte"/>, ou <c>null</c>.</param>
        public void Signaler(ConditionDuBandeau? condition)
        {
            _deLaCarte = condition;
            ActualiserLeBandeau();
        }

        void ActualiserLeBandeau()
        {
            var vraies = new Dictionary<ConditionDuBandeau, string>();
            if (_sessionPerdue != null)
                vraies.Add(ConditionDuBandeau.SessionPerdueEnPartie, _textes[_sessionPerdue]);
            if (_deLaCarte is ConditionDuBandeau deLaCarte)
                vraies.Add(deLaCarte, _textes[Cles[deLaCarte]]);
            _bandeau.Afficher(vraies);
            // Le bandeau s'en va, ou revient, sans changer de texte ; animations coupées, sans transition non plus.
            RythmeDuRendu.Reveiller();
        }

        /// <summary>La carte s'est ouverte, l'habillage posé : ses gestes, « Recentrer » et l'attribution. Une fois.</summary>
        /// <param name="camera">La caméra que mènent les doigts.</param>
        /// <param name="logo">Le logo de Mapbox (<see cref="ICarte.Logo"/>) ; <c>null</c> sans données de
        /// Mapbox : pas d'attribution.</param>
        public void Ouvrir(CameraDeCarte camera, Texture2D logo)
        {
            var surface = new SurfaceDeLaCarte(camera);
            Ajouter(Calque.Ecran, surface);
            var recentrer = new VueDeRecentrer(_textes, camera, surface, _cadreDuBas);
            Ajouter(Calque.Controles, recentrer);
            recentrer.AjouterA(_hierarchie);
            if (logo != null)
            {
                var attribution = new VueDeLAttribution(_textes, logo, surface, _cadreDuBas);
                Ajouter(Calque.Attribution, attribution);
                attribution.AjouterA(_hierarchie);
            }
            _calques.Offrir(Calque.Ecran, _hierarchie);
        }

        void Ajouter(Calque calque, VisualElement vue)
        {
            _vues.Add((calque, vue));
            _calques[calque].Add(vue);
        }
    }
}
