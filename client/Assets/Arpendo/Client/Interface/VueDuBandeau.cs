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
        readonly VisualElement _rangee = new Bloc("bandeau__rangee");
        readonly VisualElement _rangeeDActions = new Bloc("bandeau__actions");
        readonly Icone _icone = new Icone();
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
            _message.CentrerSurLaPremiereLigne(_icone);
            _rangee.Add(new Bloc("bandeau__texte", _icone, _message));
            var boite = new Bloc("bandeau__boite", _rangee, _rangeeDActions, new Bloc("bandeau__contour"));
            // Le toucher ne traverse pas le bandeau vers l'écran.
            var cadre = new Bloc("bandeau", boite) { pickingMode = PickingMode.Position };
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

        static (string Glyphe, string Couleur) Dessin(Severite severite) => severite switch
        {
            Severite.Info => (Icone.Info, "bandeau__icone--info"),
            Severite.Avertissement => (Icone.Avertissement, "bandeau__icone--avertissement"),
            Severite.Bloquant => (Icone.Bloquant, "bandeau__icone--bloquant"),
            _ => throw new ArgumentOutOfRangeException(nameof(severite), severite, null),
        };
    }
}
