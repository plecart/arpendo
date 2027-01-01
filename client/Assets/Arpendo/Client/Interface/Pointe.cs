using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une surface en pointe (spec UX §1.3), derrière un libellé ou une saisie : un fond, un contour intérieur, ou
    /// les deux. Son bord droit avance toujours ; le gauche avance, est droit, ou s'entaille pour s'emboîter dans une
    /// autre. L'avancée est fixe : une surface plus haute a ses pointes plus ouvertes. Elle ne se redessine que si sa
    /// taille ou ses couleurs changent.
    /// </summary>
    public sealed class Pointe : VisualElement
    {
        static readonly CustomStyleProperty<float> Avancee = new CustomStyleProperty<float>("--pointe-bout");
        // 1, une pointe ; 0, un bord droit ; -1, une entaille.
        static readonly CustomStyleProperty<float> SensAGauche = new CustomStyleProperty<float>("--pointe-gauche");
        static readonly CustomStyleProperty<Color> CouleurDuFond = new CustomStyleProperty<Color>("--pointe-fond");
        static readonly CustomStyleProperty<Color> CouleurDuContour = new CustomStyleProperty<Color>("--pointe-contour");
        static readonly CustomStyleProperty<float> EpaisseurDuContour = new CustomStyleProperty<float>("--pointe-trait");

        (float Avancee, float Gauche, Color Fond, Color Contour, float Trait) _dessin;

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
        /// <param name="gauche">Ce dont le bord gauche avance, en largeur ; négatif, ce dont il s'entaille.</param>
        /// <param name="droite">Ce dont la pointe droite avance, en largeur.</param>
        /// <param name="retrait">L'écart de chaque bord au bord de la surface.</param>
        public static Vector2[] Sommets(Vector2 taille, float gauche, float droite, float retrait)
        {
            var milieu = taille.y / 2f;
            // D'un côté, l'écart au bord du rectangle, au milieu et aux épaules.
            (float Bout, float Epaule) Cote(float avancee)
            {
                var bout = Mathf.Max(0f, -avancee) + retrait * Mathf.Sqrt(avancee * avancee + milieu * milieu) / milieu;
                return (bout, bout + avancee * (milieu - retrait) / milieu);
            }

            var (aGauche, aDroite, bas) = (Cote(gauche), Cote(droite), taille.y - retrait);
            return new[]
            {
                new Vector2(aGauche.Epaule, retrait), new Vector2(taille.x - aDroite.Epaule, retrait), new Vector2(taille.x - aDroite.Bout, milieu),
                new Vector2(taille.x - aDroite.Epaule, bas), new Vector2(aGauche.Epaule, bas), new Vector2(aGauche.Bout, milieu),
            };
        }

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(Avancee, out var avancee);
            style.TryGetValue(SensAGauche, out var gauche);
            style.TryGetValue(CouleurDuFond, out var fond);
            style.TryGetValue(CouleurDuContour, out var contour);
            style.TryGetValue(EpaisseurDuContour, out var trait);
            // Un appui résout le style sans rien changer au dessin.
            if ((avancee, gauche, fond, contour, trait).Equals(_dessin))
                return;
            _dessin = (avancee, gauche, fond, contour, trait);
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

        void Tracer(Painter2D crayon, float retrait) => crayon.TracerLeContour(Sommets(contentRect.size, _dessin.Gauche * _dessin.Avancee, _dessin.Avancee, retrait));
    }
}
