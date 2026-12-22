using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Interface;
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
        readonly IReadOnlyDictionary<ActionDuBandeau, string> _libelles;
        readonly VisualElement _rangee = Bloc("bandeau__rangee");
        readonly VisualElement _rangeeDActions = Bloc("bandeau__actions");
        readonly Label _icone = new Label { pickingMode = PickingMode.Ignore };
        readonly Texte _message = new Texte(Texte.Corps);
        readonly Bouton[] _boutons = { Bouton.Texte(""), Bouton.Texte("") };
        readonly OuvertureAnimee _ouverture;
        EntreeDuBandeau _entree;

        /// <param name="libelles">Le libellé de chaque action que cet écran peut proposer.</param>
        public VueDuBandeau(IReadOnlyDictionary<ActionDuBandeau, string> libelles)
        {
            _libelles = libelles;
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");

            _message.AddToClassList("bandeau__message");
            _rangee.Add(_icone);
            _rangee.Add(_message);
            var contour = Bloc("bandeau__contour");
            contour.pickingMode = PickingMode.Ignore;
            var boite = Bloc("bandeau__boite");
            boite.Add(_rangee);
            boite.Add(_rangeeDActions);
            boite.Add(contour);
            var cadre = Bloc("bandeau");
            cadre.Add(boite);
            var zone = new ZoneSure();
            zone.Add(cadre);
            Add(zone);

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
            _ouverture.Ouvrir();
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
            var (glyphe, severite) = Glyphe(entree.Severite);
            _icone.text = glyphe;
            _icone.ClearClassList();
            _icone.AddToClassList("bandeau__icone");
            _icone.AddToClassList("bandeau__icone--" + severite);

            // Seule, l'action partage la rangée du message ; à deux, elles descendent (spec UX §2.4).
            var seule = entree.Actions.Count == 1;
            _rangee.EnableInClassList("bandeau__rangee--action", seule);
            _rangeeDActions.style.display = entree.Actions.Count == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            (seule ? _rangee : _rangeeDActions).Add(_boutons[0]);
            _rangeeDActions.Add(_boutons[1]);
            foreach (var (bouton, action) in _boutons.Zip(entree.Actions, (bouton, action) => (bouton, action)))
                bouton.Libelle = _libelles[action];
        }

        // Les glyphes de Phosphor : Info, Warning, WarningOctagon (spec UX §1.8).
        static (string Glyphe, string Classe) Glyphe(Severite severite) => severite switch
        {
            Severite.Info => ("\uE2CE", "info"),
            Severite.Avertissement => ("\uE4E0", "avertissement"),
            Severite.Bloquant => ("\uE4E4", "bloquant"),
            _ => throw new ArgumentOutOfRangeException(nameof(severite), severite, null),
        };

        static VisualElement Bloc(string classe)
        {
            var bloc = new VisualElement();
            bloc.AddToClassList(classe);
            return bloc;
        }
    }
}
