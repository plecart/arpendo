using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un bouton de l'interface, son libellé en <c>type-label</c> à l'échelle de police du système et son
    /// retour d'appui <c>motion-press</c> (spec UX §1.4, §1.6). Un appui lève <see cref="Button.clicked"/>.
    /// </summary>
    public sealed class Bouton : Button
    {
        readonly Texte _libelle;
        AccessibilityNode _noeud;

        Bouton(string libelle, string aspect)
        {
            // Les styles du bouton par défaut d'Unity ne s'appliquent plus.
            ClearClassList();
            AddToClassList("bouton");
            AddToClassList(aspect);
            var couche = new VisualElement { pickingMode = PickingMode.Ignore };
            couche.AddToClassList("bouton__couche");
            Add(couche);
            // Un élément qui a un enfant ne mesure plus son propre texte : le libellé en est un aussi.
            _libelle = new Texte(Interface.Texte.Libelle, libelle);
            _libelle.AddToClassList("bouton__libelle");
            Add(_libelle);
        }

        /// <summary>Le libellé affiché.</summary>
        public string Libelle
        {
            get => _libelle.text;
            set => _libelle.text = value;
        }

        /// <summary>Vrai si le bouton se touche ; désactivé, il reste affiché, estompé.</summary>
        public bool Actif
        {
            get => enabledSelf;
            set
            {
                SetEnabled(value);
                AnnoncerLActivite();
            }
        }

        /// <summary>Le bouton de l'action principale : 56 dp de haut, sur l'accent.</summary>
        public static Bouton DAction(string libelle) => new Bouton(libelle, "bouton--action");

        /// <summary>Un bouton texte, sans fond : 48 dp au moins de côté.</summary>
        public static Bouton Texte(string libelle) => new Bouton(libelle, "bouton--texte");

        /// <summary>
        /// Appuie le bouton sans le toucher, ce que fait le lecteur d'écran.
        /// </summary>
        /// <returns>Faux si le bouton est désactivé, et rien ne s'est passé.</returns>
        public bool Appuyer()
        {
            using var appui = NavigationSubmitEvent.GetPooled();
            appui.target = this;
            SendEvent(appui);
            return enabledInHierarchy;
        }

        /// <summary>
        /// Ajoute le nœud du bouton à la hiérarchie d'accessibilité de l'écran qui le porte ; il
        /// suit le libellé et <see cref="Actif"/>.
        /// </summary>
        public AccessibilityNode AjouterA(AccessibilityHierarchy hierarchie)
        {
            _noeud = Accessibilite.AjouterLeBouton(hierarchie, this, _libelle);
            AnnoncerLActivite();
            return _noeud;
        }

        void AnnoncerLActivite()
        {
            if (_noeud != null)
                _noeud.state = Actif ? AccessibilityState.None : AccessibilityState.Disabled;
        }
    }
}
