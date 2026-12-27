using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un bouton et, sous lui, le message de son échec (spec UX §13.3), sans place tant qu'il est vide. Un
    /// message qui paraît hors de vue dans un défilement y est amené.
    /// </summary>
    sealed class ActionEtMessage : VisualElement
    {
        readonly Texte _message = new Texte(Texte.Corps);

        /// <param name="bouton">Le bouton.</param>
        public ActionEtMessage(Bouton bouton)
        {
            pickingMode = PickingMode.Ignore;
            Bouton = bouton;
            _message.AddToClassList("action__message");
            Add(bouton);
            Add(_message);
            Message = "";
            // À l'image suivante : le défilement n'a pas encore mesuré ce qui dépasse.
            _message.RegisterCallback<GeometryChangedEvent>(_ => schedule.Execute(MettreEnVue));
        }

        /// <summary>Le bouton.</summary>
        public Bouton Bouton { get; }

        /// <summary>Le message, ou une chaîne vide.</summary>
        public string Message
        {
            get => _message.text;
            set
            {
                _message.text = value;
                _message.style.display = value.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité le bouton, puis le message.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Bouton.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _message);
        }

        void MettreEnVue()
        {
            if (Message.Length > 0)
                GetFirstAncestorOfType<ScrollView>()?.ScrollTo(this);
        }
    }
}
