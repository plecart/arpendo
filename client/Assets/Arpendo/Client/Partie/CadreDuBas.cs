using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le bas du cadre de l'écran Jeu (spec UX §7.1), dans le calque <see cref="Calque.Cadre"/>. Il se touche au
    /// travers. Sa hauteur, <c>layout.height</c>, est celle qu'il occupe au bas de l'écran, zone sûre comprise, et son
    /// <see cref="GeometryChangedEvent"/> en dit chaque changement : ce qui est posé au-dessus de lui suit son bord.
    /// </summary>
    public sealed class CadreDuBas : VisualElement
    {
        // En dp (spec UX §7.1). Sa plus petite hauteur est dans Cadre.uss.
        const float AuDessusDeLaZoneSure = 40f;

        float _mention;

        /// <summary>Le cadre, sans mention.</summary>
        public CadreDuBas()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("cadre-du-bas");
            // De droite à gauche, le cadre au-dessous.
            Add(new ContourDuCadre(taille => new[] { new Vector2(taille.x, 0f), Vector2.zero }));
            Systeme.Suivre(this, Dimensionner);
            // La première mise en page donne la taille du panneau.
            RegisterCallback<GeometryChangedEvent>(_ => Dimensionner());
        }

        /// <summary>La hauteur que demande la mention Mapbox, en dp : plus haute que lui, elle l'agrandit.</summary>
        public float Mention
        {
            set
            {
                _mention = value;
                Dimensionner();
            }
        }

        void Dimensionner()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            if (pixelsParUnite > 0f)
                style.height = Mathf.Max(Systeme.Courant.ZoneSure.yMin / pixelsParUnite + AuDessusDeLaZoneSure, _mention);
        }
    }
}
