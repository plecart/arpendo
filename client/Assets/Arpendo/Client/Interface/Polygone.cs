using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une surface à bords droits, derrière un contenu : un fond, un contour intérieur, ou les deux. Sa feuille de
    /// style les lui donne, sous le préfixe de sa forme : <c>--pointe-fond</c>, <c>--pointe-contour</c>,
    /// <c>--pointe-trait</c>. Elle ne se redessine que si sa taille ou son dessin change.
    /// </summary>
    public abstract class Polygone : VisualElement
    {
        readonly CustomStyleProperty<Color> _couleurDuFond;
        readonly CustomStyleProperty<Color> _couleurDuContour;
        readonly CustomStyleProperty<float> _epaisseurDuContour;

        (Color Fond, Color Contour, float Trait) _dessin;
        Color? _fond;

        /// <param name="forme">Le nom de la forme : sa classe USS, et le préfixe de ses variables.</param>
        /// <param name="classe">La classe USS qui donne sa place et ses couleurs.</param>
        protected Polygone(string forme, string classe)
        {
            _couleurDuFond = new CustomStyleProperty<Color>($"--{forme}-fond");
            _couleurDuContour = new CustomStyleProperty<Color>($"--{forme}-contour");
            _epaisseurDuContour = new CustomStyleProperty<float>($"--{forme}-trait");
            pickingMode = PickingMode.Ignore;
            AddToClassList(forme);
            AddToClassList(classe);
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Lire(resolu.customStyle));
        }

        /// <summary>Un fond que la feuille de style ne connaît pas, une couleur de joueur, à la place du sien ;
        /// <c>null</c> le lui rend.</summary>
        public Color? Fond
        {
            get => _fond;
            set
            {
                _fond = value;
                MarkDirtyRepaint();
            }
        }

        /// <summary>Ses sommets dans l'ordre, tous ses bords rentrés de <paramref name="retrait"/>.</summary>
        protected abstract IReadOnlyList<Vector2> SommetsRentres(float retrait);

        void Lire(ICustomStyle style)
        {
            style.TryGetValue(_couleurDuFond, out var fond);
            style.TryGetValue(_couleurDuContour, out var contour);
            style.TryGetValue(_epaisseurDuContour, out var trait);
            // Un appui résout le style sans rien changer au dessin.
            if ((fond, contour, trait).Equals(_dessin))
                return;
            _dessin = (fond, contour, trait);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            if (contentRect.height <= 0f)
                return;
            var crayon = contexte.painter2D;
            var fond = _fond ?? _dessin.Fond;
            // Le fond s'arrête au milieu du contour : à son bord, l'anticrénelage le ferait déborder d'un liseré.
            var milieuDuTrait = _dessin.Trait / 2f;
            if (fond.a > 0f)
            {
                crayon.TracerLeContour(SommetsRentres(milieuDuTrait));
                crayon.fillColor = fond;
                crayon.Fill();
            }
            if (_dessin.Trait > 0f)
            {
                crayon.TracerLeContour(SommetsRentres(milieuDuTrait));
                crayon.strokeColor = _dessin.Contour;
                crayon.lineWidth = _dessin.Trait;
                crayon.Stroke();
            }
        }
    }
}
