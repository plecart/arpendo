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

        /// <summary>Le cadre de l'écran Jeu (spec UX §7.1).</summary>
        Cadre = 50,

        /// <summary>Les boutons posés sur la carte (spec UX §7.2).</summary>
        Controles = 100,

        /// <summary>L'emplacement unique du bandeau (spec UX §2.4).</summary>
        Bandeau = 200,

        /// <summary>La feuille modale et son voile (spec UX §2.5).</summary>
        Feuille = 300,

        /// <summary>La boîte modale et son voile (spec UX §2.6).</summary>
        Modale = 400,

        /// <summary>L'attribution Mapbox, avec sa bande de cadre, au-dessus de tout voile (spec UX §7.0). Le lecteur
        /// d'écran la lit avec l'écran, jamais par-dessus une boîte modale : elle n'offre rien à la pile.</summary>
        Attribution = 450,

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
    ///
    /// Le panneau n'envoie le retour Android qu'à l'élément qui a le focus : le calque qui se lit garde le
    /// sien sur son porteur, s'il en a un. Un bouton qui se désactive, un toucher à côté ou une boîte qui se
    /// ferme au-dessus le lui rendent.
    ///
    /// Les barres du système sont visibles sur une <see cref="Page"/>, et masquées sans elle, sur l'écran Jeu : c'est ici
    /// seulement que cela se décide, à chaque offre et à chaque relecture du système, qui peut l'oublier.
    /// </remarks>
    public sealed class Calques : VisualElement
    {
        readonly Dictionary<Calque, VisualElement> _plans = new Dictionary<Calque, VisualElement>();
        readonly SortedDictionary<Calque, (AccessibilityHierarchy Hierarchie, Focusable Porteur)> _offertes =
            new SortedDictionary<Calque, (AccessibilityHierarchy, Focusable)>();

        bool _barresVisibles;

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
            Systeme.Suivre(this, PoserLesBarres);
            RegisterCallback<FocusOutEvent>(perte =>
            {
                if (perte.relatedTarget == null)
                    Dessus.Porteur?.Focus();
            });
            RegisterCallback<AttachToPanelEvent>(_ => AssistiveSupport.screenReaderStatusChanged += SurLeLecteurDEcran);
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                AssistiveSupport.screenReaderStatusChanged -= SurLeLecteurDEcran;
                AssistiveSupport.activeHierarchy = null;
            });
        }

        /// <summary>Le calque <paramref name="calque"/>, où une vue s'ajoute.</summary>
        public VisualElement this[Calque calque] => _plans[calque];

        (AccessibilityHierarchy Hierarchie, Focusable Porteur) Dessus => _offertes.Values.LastOrDefault();

        /// <summary>
        /// Offre au lecteur d'écran ce que montre un calque, affiché. Il ne lit que le plus haut de ceux qui
        /// offrent : une boîte modale remplace l'écran, qui revient quand elle se retire. Les barres du système suivent ce
        /// que les calques portent alors.
        /// </summary>
        /// <param name="calque">Le calque.</param>
        /// <param name="hierarchie">Sa hiérarchie, à la place de la précédente ; <c>null</c> la retire.</param>
        /// <param name="porteur">L'élément qui a le focus quand rien d'autre ne l'a, tant que ce calque est le
        /// plus haut ; <c>null</c> pour un calque qui n'attend pas le retour Android.</param>
        public void Offrir(Calque calque, AccessibilityHierarchy hierarchie, Focusable porteur = null)
        {
            var precedente = Dessus.Hierarchie;
            if (hierarchie == null)
                _offertes.Remove(calque);
            else
                _offertes[calque] = (hierarchie, porteur);
            Poser();
            if (Dessus.Hierarchie != precedente)
                Dessus.Porteur?.Focus();
            PoserLesBarres();
        }

        // Selon la page du plus haut calque qui en porte une.
        void PoserLesBarres()
        {
            var page = Children().SelectMany(plan => plan.Children()).OfType<Page>().LastOrDefault();
            var visibles = page != null;
            Systeme.Courant.PoserLesBarres(visibles, visibles && page.HautPale, visibles && page.BasPale);
            if (visibles == _barresVisibles)
                return;
            _barresVisibles = visibles;
            // La zone sûre vient de changer.
            Systeme.Relire();
        }

        void SurLeLecteurDEcran(bool allume)
        {
            if (allume)
                Poser();
        }

        void Poser() => AssistiveSupport.activeHierarchy = Dessus.Hierarchie;
    }
}
