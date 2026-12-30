using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le bandeau, composant unique de la spec UX §2.4, à poser une fois dans le calque
    /// <see cref="Calque.Bandeau"/>. Il affiche la condition que <see cref="Bandeau.Resoudre"/> retient ;
    /// il ne décide de rien.
    /// </summary>
    public sealed class VueDuBandeau : VisualElement
    {
        // L'écart entre le message et une action à côté de lui : --space-2, de Bandeau.uss.
        const float EcartDeLAction = 8f;

        readonly IReadOnlyDictionary<ActionDuBandeau, string> _libelles;
        readonly VisualElement _rangee = new Bloc("bandeau__rangee");
        readonly VisualElement _rangeeDActions = new Bloc("bandeau__actions");
        readonly Icone _icone = new Icone();
        readonly Texte _message = new Texte(Texte.Corps);
        readonly Bouton[] _boutons = { Bouton.Texte(""), Bouton.Texte("") };
        readonly OuvertureAnimee _ouverture;
        readonly ZoneSure _zone = new ZoneSure();
        readonly VisualElement _dessus = new Bloc("bandeau__dessus");
        EntreeDuBandeau _entree;
        VisualElement _ligneAuDessus;

        /// <param name="libelles">Le libellé de chaque action que cet écran peut proposer.</param>
        public VueDuBandeau(IReadOnlyDictionary<ActionDuBandeau, string> libelles)
        {
            _libelles = libelles;
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");

            _message.AddToClassList("bandeau__message");
            _message.CentrerSurLaPremiereLigne(_icone);
            _rangee.Add(new Bloc("bandeau__texte", _icone, _message));
            // La marge reprise par la rangée d'actions (Bandeau.uss) ferait paraître la barre horizontale.
            var defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            defilement.Add(_rangee);
            defilement.Add(_rangeeDActions);
            var boite = new Bloc("bandeau__boite", defilement, new Bloc("bandeau__contour"));
            // Le toucher ne traverse pas le bandeau vers l'écran.
            var cadre = new Bloc("bandeau", boite) { pickingMode = PickingMode.Position };
            _zone.Add(_dessus);
            _zone.Add(cadre);
            Add(_zone);

            // La largeur de la rangée, et les deux textes, qui grandissent avec la police.
            foreach (var element in new VisualElement[] { _rangee, _message, _boutons[0] })
                element.RegisterCallback<GeometryChangedEvent>(_ => PlacerLActionSeule());
            _boutons[0].clicked += () => ActionDemandee?.Invoke(_entree.Actions[0]);
            _boutons[1].clicked += () => ActionDemandee?.Invoke(_entree.Actions[1]);
            _ouverture = new OuvertureAnimee(cadre);
        }

        /// <summary>Le joueur a touché l'action.</summary>
        public event Action<ActionDuBandeau> ActionDemandee;

        /// <summary>
        /// Affiche la plus prioritaire des conditions vraies, ou rien s'il n'y en a pas. À rappeler dès
        /// que l'une change.
        /// </summary>
        /// <param name="conditions">Toutes les conditions vraies, chacune avec son texte.</param>
        public void Afficher(IReadOnlyDictionary<ConditionDuBandeau, string> conditions)
        {
            var entree = Bandeau.Resoudre(conditions.Keys);
            if (entree == null)
            {
                _ouverture.Fermer();
                return;
            }
            _message.text = conditions[entree.Condition];
            if (entree != _entree)
                Composer(entree);
            PlacerLActionSeule();
            _ouverture.Ouvrir();
        }

        /// <summary>
        /// La ligne de l'écran sous laquelle le bandeau se pose, celle de son titre (spec UX §2.4), où qu'elle
        /// aille ; <c>null</c>, il est en haut de la zone sûre.
        /// </summary>
        public VisualElement LigneAuDessus
        {
            get => _ligneAuDessus;
            set
            {
                _ligneAuDessus?.UnregisterCallback<GeometryChangedEvent>(SuivreLaLigne);
                _ligneAuDessus = value;
                _ligneAuDessus?.RegisterCallback<GeometryChangedEvent>(SuivreLaLigne);
                SuivreLaLigne(null);
            }
        }

        /// <summary>Ajoute le message et les actions à la hiérarchie d'accessibilité de l'écran.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _message);
            foreach (var bouton in _boutons)
                bouton.AjouterA(hierarchie);
            _ouverture.Finie += hierarchie.RefreshNodeFrames;
        }

        void Composer(EntreeDuBandeau entree)
        {
            _entree = entree;
            var (glyphe, couleur) = Dessin(entree.Severite);
            _icone.Montrer(glyphe, couleur);

            // Seule, l'action partage la rangée du message ; à deux, elles descendent (spec UX §2.4).
            var seule = entree.Actions.Count == 1;
            _rangee.EnableInClassList("bandeau__rangee--action", seule);
            _rangeeDActions.style.display = entree.Actions.Count == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            (seule ? _rangee : _rangeeDActions).Add(_boutons[0]);
            _rangeeDActions.Add(_boutons[1]);
            foreach (var (bouton, action) in _boutons.Zip(entree.Actions, (bouton, action) => (bouton, action)))
                bouton.Libelle = _libelles[action];
        }

        void SuivreLaLigne(GeometryChangedEvent _) =>
            _dessus.style.height = _ligneAuDessus == null ? 0f : Mathf.Max(0f, _ligneAuDessus.worldBound.yMax - _dessus.worldBound.yMin);

        // À côté du message tant qu'aucun mot ne s'y coupe : ceux du libellé dans la moitié de la rangée, la part que
        // Bandeau.uss lui laisse, ceux du message dans ce qu'il reste. Dessous sinon (spec UX §2.4).
        void PlacerLActionSeule()
        {
            var largeur = _rangee.layout.width;
            // Une rangée jamais mise en page n'a rien à mesurer : sa mise en page rappellera.
            if (_entree == null || !(largeur > 0f))
                return;
            var (action, moitie) = (_boutons[0], largeur / 2f);
            var reste = largeur - _icone.layout.width - _message.resolvedStyle.marginLeft - EcartDeLAction - Mathf.Min(action.LargeurDUneLigne, moitie);
            _rangee.EnableInClassList("bandeau__rangee--dessous",
                _entree.Actions.Count == 1 && (action.LargeurMinimale > moitie || _message.LargeurDuPlusLongMot > reste));
        }

        static (string Glyphe, string Couleur) Dessin(Severite severite) => severite switch
        {
            Severite.Info => (Icone.Info, "bandeau__icone--info"),
            Severite.Avertissement => (Icone.Avertissement, "bandeau__icone--avertissement"),
            Severite.Bloquant => (Icone.Bloquant, "bandeau__icone--bloquant"),
            _ => throw new ArgumentOutOfRangeException(nameof(severite), severite, null),
        };
    }
}
