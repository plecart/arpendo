using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le fond de la caméra, uni, à la couleur <c>surface-dim</c> du mode (spec UX §1.5) : ce qu'on voit
    /// avant la carte, et derrière elle tant que ses tuiles arrivent. La couleur vient de l'USS seule.
    /// </summary>
    public static class FondDeLaCamera
    {
        const string Classe = "fond-de-la-camera";

        // Le C# ne lit une variable que sur l'élément qu'une règle vise : --surface-dim, déclarée sur
        // :root en mode clair, n'y arrive pas. La règle de Classe la reprend.
        static readonly CustomStyleProperty<Color> Couleur = new CustomStyleProperty<Color>("--fond-de-la-camera");

        /// <summary>Fait suivre à <paramref name="camera"/> le mode de l'interface, à chaud.</summary>
        /// <param name="racine">La racine de l'interface, qui porte la classe du mode
        /// (<see cref="Apparence"/>).</param>
        /// <param name="camera">La caméra, qui vit autant que la racine.</param>
        public static void Suivre(VisualElement racine, Camera camera)
        {
            racine.AddToClassList(Classe);
            racine.RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                if (!resolu.customStyle.TryGetValue(Couleur, out var couleur))
                    return;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = couleur;
            });
        }
    }
}
