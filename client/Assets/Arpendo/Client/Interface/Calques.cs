using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Les calques de l'interface, au rang z de la spec UX §2.2, le plus haut par-dessus. Un calque de
    /// plus est une ligne ici ; la carte, au rang 0, est rendue par la caméra, sous l'interface.
    /// </summary>
    public enum Calque
    {
        /// <summary>L'écran de fond : attente, Connexion, Accueil.</summary>
        Ecran = 0,

        /// <summary>L'attribution Mapbox, tout en bas de la carte (spec UX §7.0).</summary>
        Attribution = 40,

        /// <summary>L'emplacement unique du bandeau (spec UX §2.4).</summary>
        Bandeau = 200,

        /// <summary>La boîte modale et son voile (spec UX §2.6).</summary>
        Modale = 400,

        /// <summary>L'écran bloquant de mise à jour (spec UX §11.2).</summary>
        Bloquant = 500,
    }

    /// <summary>
    /// La pile de calques, contrat de mise en page de la spec UX §2.2 : la racine de l'interface, à
    /// ajouter une fois au seul <c>UIDocument</c>. Elle suit l'apparence du système
    /// (<see cref="Apparence"/>).
    /// </summary>
    /// <remarks>
    /// Chaque calque couvre tout l'écran, bords compris, pour que voiles et fonds le remplissent ; le
    /// contenu d'une vue se tient dans une <see cref="ZoneSure"/>. Un calque ne capte aucun toucher par
    /// lui-même, seulement par ce qu'on y met. Il se masque par <c>style.display</c>.
    ///
    /// La pile est seule à poser la hiérarchie active du lecteur d'écran (<see cref="Offrir"/>). Unity la
    /// retire quand le lecteur s'éteint, et ne la garde que s'il est allumé : elle se repose à chaque
    /// allumage (doc Unity 6000.3, « AssistiveSupport.activeHierarchy »).
    /// </remarks>
    public sealed class Calques : VisualElement
    {
        readonly Dictionary<Calque, VisualElement> _plans = new Dictionary<Calque, VisualElement>();
        readonly SortedDictionary<Calque, AccessibilityHierarchy> _offertes = new SortedDictionary<Calque, AccessibilityHierarchy>();

        /// <summary>La pile, tous ses calques vides.</summary>
        public Calques()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");
            foreach (Calque calque in Enum.GetValues(typeof(Calque)))
            {
                var plan = new VisualElement { name = $"z-{(int)calque}", pickingMode = PickingMode.Ignore };
                plan.AddToClassList("calque");
                _plans.Add(calque, plan);
                Add(plan);
            }
            Apparence.Suivre(this);
            RegisterCallback<AttachToPanelEvent>(_ => AssistiveSupport.screenReaderStatusChanged += SurLeLecteurDEcran);
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                AssistiveSupport.screenReaderStatusChanged -= SurLeLecteurDEcran;
                AssistiveSupport.activeHierarchy = null;
            });
        }

        /// <summary>Le calque <paramref name="calque"/>, où une vue s'ajoute.</summary>
        public VisualElement this[Calque calque] => _plans[calque];

        /// <summary>
        /// Offre au lecteur d'écran ce que montre un calque. Il ne lit que le plus haut de ceux qui
        /// offrent : une boîte modale remplace l'écran, qui revient quand elle se retire.
        /// </summary>
        /// <param name="calque">Le calque.</param>
        /// <param name="hierarchie">Sa hiérarchie, à la place de la précédente ; <c>null</c> la retire.</param>
        public void Offrir(Calque calque, AccessibilityHierarchy hierarchie)
        {
            _offertes[calque] = hierarchie;
            Poser();
        }

        void SurLeLecteurDEcran(bool allume)
        {
            if (allume)
                Poser();
        }

        void Poser() => AssistiveSupport.activeHierarchy = _offertes.Values.LastOrDefault(hierarchie => hierarchie != null);
    }
}
