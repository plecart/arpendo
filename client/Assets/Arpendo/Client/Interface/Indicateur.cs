using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// L'indicateur de progression indéterminé (spec UX §13.2) : un arc qui tourne, de la couleur du texte
    /// de sa feuille. Il tourne aussi animations coupées, la seule exception de §1.6 : c'est un état, et
    /// figé il se lirait comme un gel.
    /// </summary>
    public sealed class Indicateur : VisualElement
    {
        // La spec ne fixe ni le tour, ni l'arc, ni le trait.
        const int TourMs = 1000;
        const int ImageMs = 16;
        const float ArcDegres = 270f;
        const float Trait = 2.5f;

        /// <summary>Un indicateur, qui tourne tant qu'il est dans un panneau.</summary>
        public Indicateur()
        {
            pickingMode = PickingMode.Ignore;
            usageHints = UsageHints.DynamicTransform;
            AddToClassList("indicateur");
            generateVisualContent += Dessiner;
            schedule.Execute(temps => style.rotate = new Rotate(temps.now % TourMs * 360f / TourMs)).Every(ImageMs);
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var crayon = contexte.painter2D;
            crayon.strokeColor = resolvedStyle.color;
            crayon.lineWidth = Trait;
            crayon.lineCap = LineCap.Round;
            crayon.BeginPath();
            crayon.Arc(contentRect.center, (contentRect.width - Trait) / 2f, 0f, ArcDegres);
            crayon.Stroke();
        }
    }
}
