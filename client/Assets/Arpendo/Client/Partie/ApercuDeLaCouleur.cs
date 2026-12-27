using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// L'aperçu de la couleur choisie (spec UX §5.3) : trois hexagones jointifs sur un fond uni, et le
    /// contour de la carte (§3.3), autour de l'ensemble seulement : il n'y en a pas entre deux tuiles du même
    /// joueur. Un décor pour le lecteur d'écran, qui lit les pastilles.
    /// </summary>
    public sealed class ApercuDeLaCouleur : VisualElement
    {
        const float Trait = 1f;

        // Un hexagone de rayon 1, la pointe en haut : trois joints en ont 3,5 de haut. Le reste est la marge.
        const float RayonsEnHauteur = 3.5f;
        const float PartDeLaHauteur = 0.75f;

        static readonly CustomStyleProperty<Color> SansCouleur = new CustomStyleProperty<Color>("--apercu-sans-couleur");
        static readonly CustomStyleProperty<Color> CouleurDuContour = new CustomStyleProperty<Color>("--apercu-contour");
        static readonly CustomStyleProperty<float> OpaciteDuContour = new CustomStyleProperty<float>("--apercu-contour-opacite");

        Color _sansCouleur;
        Color _contour;
        int? _colorId;

        /// <summary>L'aperçu, sans couleur choisie : les hexagones en <c>outline</c>.</summary>
        public ApercuDeLaCouleur()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("apercu");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Lire(resolu.customStyle));
        }

        /// <summary>Le <c>color_id</c> choisi, ou <c>null</c>.</summary>
        public int? ColorId
        {
            get => _colorId;
            set
            {
                _colorId = value;
                MarkDirtyRepaint();
            }
        }

        /// <summary>
        /// Le tour de trois hexagones réguliers qui se touchent en un point, la pointe en haut : douze
        /// sommets dans l'ordre, sans les arêtes qu'ils partagent. Fonction pure.
        /// </summary>
        /// <param name="centre">Le point commun.</param>
        /// <param name="rayon">Le rayon, qui est aussi le côté.</param>
        public static Vector2[] Contour(Vector2 centre, float rayon)
        {
            Vector2 Vers(int degres) => new Vector2(Mathf.Cos(degres * Mathf.Deg2Rad), Mathf.Sin(degres * Mathf.Deg2Rad)) * rayon;
            return (from hexagone in new[] { -90, 30, 150 }
                    from sommet in new[] { -60, 0, 60, 120 }
                    select centre + Vers(hexagone) + Vers(hexagone + sommet)).ToArray();
        }

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(SansCouleur, out _sansCouleur);
            style.TryGetValue(CouleurDuContour, out _contour);
            style.TryGetValue(OpaciteDuContour, out _contour.a);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var rayon = contentRect.height * PartDeLaHauteur / RayonsEnHauteur;
            // Le point commun est à deux rayons du haut, un et demi du bas.
            var sommets = Contour(contentRect.center + new Vector2(0f, rayon / 4f), rayon);
            var crayon = contexte.painter2D;
            crayon.fillColor = _colorId is int colorId ? CouleurDuJoueur.Lire(colorId) : _sansCouleur;
            crayon.strokeColor = _contour;
            crayon.lineWidth = Trait;
            crayon.BeginPath();
            crayon.MoveTo(sommets[0]);
            foreach (var sommet in sommets.Skip(1))
                crayon.LineTo(sommet);
            crayon.ClosePath();
            crayon.Fill();
            crayon.Stroke();
        }
    }
}
