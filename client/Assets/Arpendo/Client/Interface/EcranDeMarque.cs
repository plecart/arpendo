using System.Collections.Generic;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La composition commune à l'attente du démarrage et à la mise à jour (spec UX §2.1, §11.2) : un
    /// fond plein écran, le <see cref="BlocDeMarque"/> centré dans la zone utile, des textes sous lui et
    /// une action en bande basse.
    /// </summary>
    /// <remarks>
    /// La bande basse est réservée en permanence, et le bloc ne dépend de rien de ce qui l'entoure : il ne
    /// bouge pas d'un écran à l'autre, ni quand un texte ou l'action paraît. Des textes trop hauts
    /// défilent sous lui.
    /// </remarks>
    public abstract class EcranDeMarque : VisualElement
    {
        readonly BlocDeMarque _bloc;
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly Texte[] _dessous;
        readonly Bouton _action;

        /// <param name="textes">La table des textes.</param>
        /// <param name="action">L'action de la bande basse.</param>
        /// <param name="dessous">Les textes sous le bloc, de haut en bas.</param>
        protected EcranDeMarque(IReadOnlyDictionary<string, string> textes, Bouton action, params Texte[] dessous)
        {
            _bloc = new BlocDeMarque(textes);
            _action = action;
            _dessous = dessous;
            AddToClassList("calque");
            AddToClassList("ecran-de-marque");

            foreach (var texte in dessous)
                _defilement.Add(texte);
            _defilement.AddToClassList("ecran-de-marque__textes");
            var haut = new VisualElement { pickingMode = PickingMode.Ignore };
            haut.AddToClassList("ecran-de-marque__haut");
            var bas = new VisualElement { pickingMode = PickingMode.Ignore };
            bas.AddToClassList("ecran-de-marque__bas");
            bas.Add(_defilement);
            bas.Add(action);
            var zone = new ZoneSure();
            zone.Add(haut);
            zone.Add(_bloc);
            zone.Add(bas);
            Add(zone);
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            _bloc.AjouterA(hierarchie);
            foreach (var texte in _dessous)
                Accessibilite.AjouterLeTexte(hierarchie, texte);
            _action.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        /// <summary>Montre ou retire les textes et l'action, sans déplacer le bloc.</summary>
        protected void MontrerLeDessous(bool visible)
        {
            var affichage = visible ? DisplayStyle.Flex : DisplayStyle.None;
            (_defilement.style.display, _action.style.display) = (affichage, affichage);
        }
    }
}
