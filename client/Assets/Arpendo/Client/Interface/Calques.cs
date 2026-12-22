using System;
using System.Collections.Generic;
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
    /// </remarks>
    public sealed class Calques : VisualElement
    {
        readonly Dictionary<Calque, VisualElement> _plans = new Dictionary<Calque, VisualElement>();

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
        }

        /// <summary>Le calque <paramref name="calque"/>, où une vue s'ajoute.</summary>
        public VisualElement this[Calque calque] => _plans[calque];
    }
}
