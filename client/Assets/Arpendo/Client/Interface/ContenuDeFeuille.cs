using System;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Ce que montre une <see cref="FeuilleModale"/>, un par étape, à garder d'une ouverture à l'autre : il
    /// porte la hiérarchie du lecteur d'écran de ses éléments, qui ne s'y ajoutent qu'une fois.
    /// </summary>
    public sealed class ContenuDeFeuille
    {
        /// <param name="titre">Le titre, ou <c>null</c>.</param>
        /// <param name="corps">Ce qui défile sous lui, s'il est trop haut.</param>
        /// <param name="action">Ce qui reste au bas de la feuille, ou <c>null</c>.</param>
        /// <param name="decrire">Ajoute à la hiérarchie le corps, puis l'action, dans l'ordre de
        /// lecture ; le titre y est déjà.</param>
        /// <param name="poignee">Faux pour une étape que le joueur ne ferme pas : une poignée promettrait un geste
        /// sans effet (spec UX §6).</param>
        public ContenuDeFeuille(string titre, VisualElement corps, VisualElement action, Action<AccessibilityHierarchy> decrire, bool poignee = true)
        {
            (Corps, Action, Poignee) = (corps, action, poignee);
            if (titre != null)
            {
                Titre = new Texte(Texte.Intertitre, titre);
                Titre.AddToClassList("feuille__titre");
                Accessibilite.AjouterLeTexte(Hierarchie, Titre);
            }
            decrire(Hierarchie);
        }

        internal Texte Titre { get; }

        internal VisualElement Corps { get; }

        internal VisualElement Action { get; }

        internal bool Poignee { get; }

        internal AccessibilityHierarchy Hierarchie { get; } = new AccessibilityHierarchy();
    }
}
