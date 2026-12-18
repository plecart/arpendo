using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La taille de police du système appliquée à un texte : UI Toolkit ne suit pas l'échelle de
    /// police d'Android, que la spec UX §1.2 veut suivie jusqu'à 200 % sans troncature. La taille
    /// que l'USS donne au texte est multipliée par <see cref="AccessibilitySettings.fontScale"/>, à
    /// chaud sur <see cref="AccessibilitySettings.fontScaleChanged"/>.
    /// </summary>
    /// <remarks>
    /// Le texte ne doit pas avoir de hauteur fixe, qui le tronquerait : une hauteur minimale.
    /// </remarks>
    public static class EchelleDePolice
    {
        /// <summary>
        /// Fait suivre à <paramref name="texte"/> l'échelle de police du système, le temps qu'il est
        /// dans un panneau. Sa taille de base est celle qu'il a à sa première mise en page.
        /// </summary>
        /// <remarks>
        /// ponytail: la taille de base est lue une fois ; une classe USS qui la changerait ensuite
        /// serait couverte par la taille posée. Relire la base à chaque style résolu le jour où un
        /// texte change de taille par classe.
        /// </remarks>
        public static void Suivre(VisualElement texte)
        {
            var tailleDeBase = 0f;

            void Appliquer(float echelle)
            {
                if (tailleDeBase > 0f)
                    texte.style.fontSize = tailleDeBase * echelle;
            }

            void Mesurer(GeometryChangedEvent _)
            {
                if (tailleDeBase > 0f)
                    return;
                tailleDeBase = texte.resolvedStyle.fontSize;
                Appliquer(AccessibilitySettings.fontScale);
            }

            // Rattaché, le texte reprend l'échelle du moment : elle a pu changer pendant qu'il était
            // hors du panneau, sans lui.
            void Rattacher()
            {
                AccessibilitySettings.fontScaleChanged += Appliquer;
                Appliquer(AccessibilitySettings.fontScale);
            }

            texte.RegisterCallback<GeometryChangedEvent>(Mesurer);
            texte.RegisterCallback<AttachToPanelEvent>(_ => Rattacher());
            texte.RegisterCallback<DetachFromPanelEvent>(_ => AccessibilitySettings.fontScaleChanged -= Appliquer);
            if (texte.panel != null)
                Rattacher();
        }
    }
}
