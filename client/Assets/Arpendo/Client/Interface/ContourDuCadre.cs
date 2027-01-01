using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un cadre de la carte (spec UX §7.1), d'un seul tracé, sans jour entre ses pièces : son fond, du bord de l'écran à
    /// la ligne où commence la carte, et le trait qui suit cette ligne. Il couvre le cadre ; ses coins, au bord de
    /// l'écran, en débordent sur la carte, qui se touche au travers.
    /// </summary>
    public sealed class ContourDuCadre : VisualElement
    {
        const float Trait = 1f;

        static readonly CustomStyleProperty<Color> CouleurDuFond = new CustomStyleProperty<Color>("--contour-fond");
        static readonly CustomStyleProperty<Color> CouleurDuTrait = new CustomStyleProperty<Color>("--contour-trait");
        static readonly CustomStyleProperty<float> RayonDesCoins = new CustomStyleProperty<float>("--contour-coin");

        readonly Func<Vector2, Vector2[]> _coins;
        Color _fond;
        Color _trait;
        float _rayon;

        /// <param name="coins">Les coins de la ligne, d'un bord de l'écran à l'autre, le cadre à gauche de qui la suit :
        /// de gauche à droite pour un cadre du haut, de droite à gauche pour un cadre du bas. Lus à chaque dessin,
        /// d'après la taille de l'élément.</param>
        public ContourDuCadre(Func<Vector2, Vector2[]> coins)
        {
            _coins = coins;
            pickingMode = PickingMode.Ignore;
            AddToClassList("contour-du-cadre");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Lire(resolu.customStyle));
        }

        /// <summary>Le contour d'un cadre au bas de l'écran : deux coins rentrants, au-dessus d'un bord droit.</summary>
        public static ContourDuCadre DuBas() => new ContourDuCadre(taille => new[] { new Vector2(taille.x, 0f), Vector2.zero });

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(CouleurDuFond, out _fond);
            style.TryGetValue(CouleurDuTrait, out _trait);
            style.TryGetValue(RayonDesCoins, out _rayon);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var coins = _coins(contentRect.size);
            var versLeCadre = VersLeCadre(coins[0], coins[1]);
            var crayon = contexte.painter2D;

            Suivre(crayon, coins, versLeCadre, 0f);
            var bordDeLEcran = versLeCadre.y < 0f ? 0f : contentRect.height;
            crayon.LineTo(new Vector2(coins[^1].x, bordDeLEcran));
            crayon.LineTo(new Vector2(coins[0].x, bordDeLEcran));
            crayon.ClosePath();
            crayon.fillColor = _fond;
            crayon.Fill();

            Suivre(crayon, coins, versLeCadre, Trait / 2f);
            crayon.strokeColor = _trait;
            crayon.lineWidth = Trait;
            crayon.Stroke();
        }

        // La ligne, `retrait` dp à l'intérieur du cadre, prolongée du premier et du dernier coin le long de l'écran. Un arc
        // garde son centre : un coin rentrant, dont le centre est sur la carte, y gagne du rayon ; un coin saillant en perd.
        void Suivre(Painter2D crayon, Vector2[] coins, Vector2 versLeCadre, float retrait)
        {
            var points = new Vector2[coins.Length + 2];
            coins.CopyTo(points, 1);
            (points[0], points[^1]) = (coins[0] - versLeCadre * _rayon, coins[^1] - versLeCadre * _rayon);

            Vector2 Rentre(int rang) => points[rang]
                + (rang > 0 ? VersLeCadre(points[rang - 1], points[rang]) * retrait : Vector2.zero)
                + (rang < points.Length - 1 ? VersLeCadre(points[rang], points[rang + 1]) * retrait : Vector2.zero);

            // Deux coins se partagent le côté qui les sépare, quand il est plus court que leurs deux rayons.
            float Place(int rang) => Vector2.Distance(points[rang], points[rang + 1]) / (rang == 0 || rang == points.Length - 2 ? 1f : 2f);

            crayon.BeginPath();
            crayon.MoveTo(Rentre(0));
            for (var coin = 1; coin < points.Length - 1; coin++)
            {
                var rayon = Mathf.Min(_rayon, Place(coin - 1), Place(coin));
                var rentrant = Vector2.Dot(VersLeCadre(points[coin - 1], points[coin]), points[coin + 1] - points[coin]) < 0f;
                crayon.ArcTo(Rentre(coin), Rentre(coin + 1), rentrant ? rayon + retrait : rayon - retrait);
            }
            crayon.LineTo(Rentre(points.Length - 1));
        }

        // La direction du cadre, à gauche de qui va d'un point à l'autre ; les ordonnées descendent.
        static Vector2 VersLeCadre(Vector2 depart, Vector2 arrivee)
        {
            var sens = (arrivee - depart).normalized;
            return new Vector2(sens.y, -sens.x);
        }
    }
}
