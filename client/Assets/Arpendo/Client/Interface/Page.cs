using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une page qui couvre la carte, bord à bord : l'attente, la Connexion, le pseudo, l'Accueil, les couleurs, « Lève la
    /// tête », la mise à jour. Tant que les <see cref="Calques"/> en portent une, les barres du système sont visibles.
    /// </summary>
    public abstract class Page : VisualElement
    {
        /// <summary>Une page vide.</summary>
        protected Page() => AddToClassList("calque");

        /// <summary>Vrai si le haut de la page est pâle dans le mode du moment : l'heure et les icônes de la barre d'état y
        /// sont foncées, claires sinon.</summary>
        public virtual bool HautPale => false;

        /// <summary>Vrai si le bas de la page est pâle dans le mode du moment : les boutons de la barre de navigation y sont
        /// foncés, clairs sinon.</summary>
        public virtual bool BasPale => false;
    }
}
