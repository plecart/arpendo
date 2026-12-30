using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une surface en pointe des deux côtés (spec UX §1.3), derrière un libellé : un fond, un contour intérieur,
    /// ou les deux. L'avancée des pointes est fixe : une surface plus haute les a plus ouvertes. Elle ne se
    /// redessine que si sa taille ou ses couleurs changent.
    /// </summary>
    public sealed class Pointe : VisualElement
    {
        static readonly CustomStyleProperty<float> Avancee = new CustomStyleProperty<float>("--pointe-bout");
        static readonly CustomStyleProperty<Color> CouleurDuFond = new CustomStyleProperty<Color>("--pointe-fond");
        static readonly CustomStyleProperty<Color> CouleurDuContour = new CustomStyleProperty<Color>("--pointe-contour");
        static readonly CustomStyleProperty<float> EpaisseurDuContour = new CustomStyleProperty<float>("--pointe-trait");

        (float Avancee, Color Fond, Color Contour, float Trait) _dessin;

        /// <param name="classe">La classe USS, qui donne sa place et ses couleurs.</param>
        public Pointe(string classe)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("pointe");
            AddToClassList(classe);
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Lire(resolu.customStyle));
        }

        /// <summary>
        /// Les six sommets de la surface, du haut gauche dans le sens des aiguilles d'une montre, tous ses bords
        /// rentrés de <paramref name="retrait"/>. Fonction pure.
        /// </summary>
        /// <param name="taille">La taille du rectangle qui l'entoure.</param>
        /// <param name="avancee">Ce dont chaque pointe avance, en largeur.</param>
        /// <param name="retrait">L'écart de chaque bord au bord de la surface.</param>
        public static Vector2[] Sommets(Vector2 taille, float avancee, float retrait)
        {
            var milieu = taille.y / 2f;
            var bout = retrait * Mathf.Sqrt(avancee * avancee + milieu * milieu) / milieu;
            var epaule = bout + avancee * (milieu - retrait) / milieu;
            var (droite, bas) = (taille.x - epaule, taille.y - retrait);
            return new[]
            {
                new Vector2(epaule, retrait), new Vector2(droite, retrait), new Vector2(taille.x - bout, milieu),
                new Vector2(droite, bas), new Vector2(epaule, bas), new Vector2(bout, milieu),
            };
        }

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(Avancee, out var avancee);
            style.TryGetValue(CouleurDuFond, out var fond);
            style.TryGetValue(CouleurDuContour, out var contour);
            style.TryGetValue(EpaisseurDuContour, out var trait);
            // Un appui résout le style sans rien changer au dessin.
            if ((avancee, fond, contour, trait).Equals(_dessin))
                return;
            _dessin = (avancee, fond, contour, trait);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            if (contentRect.height <= 0f)
                return;
            var crayon = contexte.painter2D;
            if (_dessin.Fond.a > 0f)
            {
                Tracer(crayon, 0f);
                crayon.fillColor = _dessin.Fond;
                crayon.Fill();
            }
            if (_dessin.Trait > 0f)
            {
                Tracer(crayon, _dessin.Trait / 2f);
                crayon.strokeColor = _dessin.Contour;
                crayon.lineWidth = _dessin.Trait;
                crayon.Stroke();
            }
        }

        void Tracer(Painter2D crayon, float retrait)
        {
            var sommets = Sommets(contentRect.size, _dessin.Avancee, retrait);
            crayon.BeginPath();
            crayon.MoveTo(sommets[0]);
            foreach (var sommet in sommets.Skip(1))
                crayon.LineTo(sommet);
            crayon.ClosePath();
        }
    }
}
