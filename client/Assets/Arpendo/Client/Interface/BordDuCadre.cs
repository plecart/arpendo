using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le bord d'un cadre de la carte (spec UX §7.1), posé juste au-dessus de lui : à chaque bout, un coin
    /// rentrant de la hauteur de l'élément, qui laisse à la carte un angle arrondi, et le trait qui suit tout le bord.
    /// La carte se touche au travers.
    /// </summary>
    public sealed class BordDuCadre : VisualElement
    {
        const float Trait = 1f;

        static readonly CustomStyleProperty<Color> CouleurDuCadre = new CustomStyleProperty<Color>("--bord-du-cadre-fond");
        static readonly CustomStyleProperty<Color> CouleurDuTrait = new CustomStyleProperty<Color>("--bord-du-cadre-trait");

        Color _cadre;
        Color _trait;

        /// <summary>Un bord, à la hauteur et aux couleurs de sa feuille de style.</summary>
        public BordDuCadre()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bord-du-cadre");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Lire(resolu.customStyle));
        }

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(CouleurDuCadre, out _cadre);
            style.TryGetValue(CouleurDuTrait, out _trait);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var (largeur, hauteur) = (contentRect.width, contentRect.height);
            var crayon = contexte.painter2D;

            // D'un coin à l'autre, `retrait` dp à l'intérieur du cadre : l'arc garde son centre, et `bas` est son rayon.
            void SuivreLeBord(float retrait)
            {
                var (gauche, droite, bas) = (-retrait, largeur + retrait, hauteur + retrait);
                crayon.BeginPath();
                crayon.MoveTo(new Vector2(gauche, 0f));
                crayon.ArcTo(new Vector2(gauche, bas), new Vector2(hauteur, bas), bas);
                crayon.ArcTo(new Vector2(droite, bas), new Vector2(droite, 0f), bas);
            }

            // Les coins mordent sur le cadre de l'épaisseur du trait : aucun jour entre eux.
            SuivreLeBord(0f);
            crayon.LineTo(new Vector2(largeur, hauteur + Trait));
            crayon.LineTo(new Vector2(0f, hauteur + Trait));
            crayon.ClosePath();
            crayon.fillColor = _cadre;
            crayon.Fill();

            SuivreLeBord(Trait / 2f);
            crayon.strokeColor = _trait;
            crayon.lineWidth = Trait;
            crayon.Stroke();
        }
    }
}
