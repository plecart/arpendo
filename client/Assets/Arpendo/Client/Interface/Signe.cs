using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le signe — l'hexagone, l'anneau et l'œuf — au tracé de <c>signe-arpendo.svg</c>, dans son carré et d'une
    /// seule teinte, <c>--signe-teinte</c>. L'élément est ce carré. Un décor pour le lecteur d'écran.
    /// </summary>
    public sealed class Signe : VisualElement
    {
        /// <summary>L'épaisseur du trait de l'anneau et de l'œuf, en unités du tracé.</summary>
        public const float Trait = 3f;

        /// <summary>Le rayon de l'anneau, en unités du tracé.</summary>
        public const float RayonDeLAnneau = 19f;

        /// <summary>Le côté du carré, en unités du tracé.</summary>
        public const float Cote = 62f;

        // Le dessin validé éclaircit l'anneau et l'œuf du signe seul sur sa page, plus que le fichier
        // (documents/audit-visuel/directions/a/source.html, SIGNE).
        const float OpaciteDeLOeuf = 0.5f, OpaciteDeLAnneau = 0.74f;

        /// <summary>Le coin haut gauche du carré, dans le tracé.</summary>
        public static readonly Vector2 Coin = new Vector2(24.3f, 22.3f);

        /// <summary>Le centre de l'hexagone et de l'anneau, dans le tracé.</summary>
        public static readonly Vector2 Centre = new Vector2(54f, 51f);

        /// <summary>L'hexagone, dans le tracé.</summary>
        public static readonly IReadOnlyList<Vector2> Hexagone = new[]
        {
            new Vector2(54f, 36f), new Vector2(67f, 43.5f), new Vector2(67f, 58.5f), new Vector2(54f, 66f), new Vector2(41f, 58.5f), new Vector2(41f, 43.5f),
        };

        /// <summary>L'œuf, dans le tracé.</summary>
        public static readonly IReadOnlyList<Vector2> Oeuf = new[]
        {
            new Vector2(75.21f, 73.21f), new Vector2(73.74f, 74.59f), new Vector2(72.19f, 75.87f), new Vector2(70.57f, 77.04f), new Vector2(68.88f, 78.1f),
            new Vector2(67.14f, 79.04f), new Vector2(65.35f, 79.85f), new Vector2(63.52f, 80.53f), new Vector2(61.67f, 81.07f), new Vector2(59.8f, 81.48f),
            new Vector2(57.92f, 81.74f), new Vector2(56.04f, 81.86f), new Vector2(54.16f, 81.84f), new Vector2(52.31f, 81.67f), new Vector2(50.48f, 81.35f),
            new Vector2(48.68f, 80.89f), new Vector2(46.92f, 80.3f), new Vector2(45.2f, 79.57f), new Vector2(43.53f, 78.7f), new Vector2(41.93f, 77.71f),
            new Vector2(40.38f, 76.6f), new Vector2(38.9f, 75.37f), new Vector2(37.49f, 74.04f), new Vector2(36.16f, 72.61f), new Vector2(34.91f, 71.09f),
            new Vector2(33.74f, 69.49f), new Vector2(32.65f, 67.81f), new Vector2(31.65f, 66.08f), new Vector2(30.74f, 64.28f), new Vector2(29.92f, 62.45f),
            new Vector2(29.19f, 60.58f), new Vector2(28.55f, 58.68f), new Vector2(28.02f, 56.77f), new Vector2(27.57f, 54.85f), new Vector2(27.23f, 52.94f),
            new Vector2(26.98f, 51.04f), new Vector2(26.84f, 49.16f), new Vector2(26.79f, 47.31f), new Vector2(26.84f, 45.5f), new Vector2(26.99f, 43.73f),
            new Vector2(27.24f, 42.02f), new Vector2(27.59f, 40.36f), new Vector2(28.04f, 38.76f), new Vector2(28.59f, 37.24f), new Vector2(29.24f, 35.78f),
            new Vector2(29.98f, 34.41f), new Vector2(30.82f, 33.11f), new Vector2(31.76f, 31.91f), new Vector2(32.79f, 30.79f), new Vector2(33.91f, 29.76f),
            new Vector2(35.11f, 28.82f), new Vector2(36.41f, 27.98f), new Vector2(37.78f, 27.24f), new Vector2(39.24f, 26.59f), new Vector2(40.76f, 26.04f),
            new Vector2(42.36f, 25.59f), new Vector2(44.02f, 25.24f), new Vector2(45.73f, 24.99f), new Vector2(47.5f, 24.84f), new Vector2(49.31f, 24.79f),
            new Vector2(51.16f, 24.84f), new Vector2(53.04f, 24.98f), new Vector2(54.94f, 25.23f), new Vector2(56.85f, 25.57f), new Vector2(58.77f, 26.02f),
            new Vector2(60.68f, 26.55f), new Vector2(62.58f, 27.19f), new Vector2(64.45f, 27.92f), new Vector2(66.28f, 28.74f), new Vector2(68.08f, 29.65f),
            new Vector2(69.81f, 30.65f), new Vector2(71.49f, 31.74f), new Vector2(73.09f, 32.91f), new Vector2(74.61f, 34.16f), new Vector2(76.04f, 35.49f),
            new Vector2(77.37f, 36.9f), new Vector2(78.6f, 38.38f), new Vector2(79.71f, 39.93f), new Vector2(80.7f, 41.53f), new Vector2(81.57f, 43.2f),
            new Vector2(82.3f, 44.92f), new Vector2(82.89f, 46.68f), new Vector2(83.35f, 48.48f), new Vector2(83.67f, 50.31f), new Vector2(83.84f, 52.16f),
            new Vector2(83.86f, 54.04f), new Vector2(83.74f, 55.92f), new Vector2(83.48f, 57.8f), new Vector2(83.07f, 59.67f), new Vector2(82.53f, 61.52f),
            new Vector2(81.85f, 63.35f), new Vector2(81.04f, 65.14f), new Vector2(80.1f, 66.88f), new Vector2(79.04f, 68.57f), new Vector2(77.87f, 70.19f),
            new Vector2(76.59f, 71.74f),
        };

        static readonly CustomStyleProperty<Color> Teinte = new CustomStyleProperty<Color>("--signe-teinte");

        Color _teinte;

        /// <summary>Le signe, à la taille que son parent lui donne.</summary>
        public Signe()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("signe");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                resolu.customStyle.TryGetValue(Teinte, out var teinte);
                if (teinte == _teinte)
                    return;
                _teinte = teinte;
                MarkDirtyRepaint();
            });
        }

        /// <summary>Le carré du signe de côté <paramref name="cote"/>, le centre de l'hexagone à <paramref name="centre"/>. Fonction pure.</summary>
        public static Rect Carre(Vector2 centre, float cote) => new Rect(centre - (Centre - Coin) * (cote / Cote), new Vector2(cote, cote));

        /// <summary>Les sommets d'un tracé, dans son carré dont une unité vaut <paramref name="unite"/>. Fonction pure.</summary>
        public static Vector2[] DansLeCarre(IReadOnlyList<Vector2> trace, float unite) => trace.Select(point => (point - Coin) * unite).ToArray();

        void Dessiner(MeshGenerationContext contexte)
        {
            var unite = contentRect.width / Cote;
            if (!(unite > 0f))
                return;
            var crayon = contexte.painter2D;
            (crayon.lineWidth, crayon.lineJoin) = (Trait * unite, LineJoin.Round);
            crayon.strokeColor = Estompee(OpaciteDeLOeuf);
            crayon.TracerLeContour(DansLeCarre(Oeuf, unite));
            crayon.Stroke();

            crayon.strokeColor = Estompee(OpaciteDeLAnneau);
            crayon.BeginPath();
            crayon.Arc((Centre - Coin) * unite, RayonDeLAnneau * unite, 0f, 360f);
            crayon.ClosePath();
            crayon.Stroke();

            crayon.fillColor = _teinte;
            crayon.TracerLeContour(DansLeCarre(Hexagone, unite));
            crayon.Fill();
        }

        Color Estompee(float opacite) => new Color(_teinte.r, _teinte.g, _teinte.b, opacite);
    }
}
