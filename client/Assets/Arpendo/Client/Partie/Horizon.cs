using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// L'horizon, l'image de « Lève la tête » (spec UX §6) : l'hexagone du signe en soleil, trois collines et un village,
    /// en aplats. Le ciel est son fond, que lui donne l'USS. Il se rogne sans se déformer : le ciel, le soleil et les
    /// collines se centrent, le village tient au bas. Un décor, pour le toucher comme pour le lecteur d'écran.
    /// </summary>
    /// <remarks>
    /// Le tracé est celui du dessin validé, <c>documents/audit-visuel/directions/g/etats/leve.js</c>, en unités de son
    /// cadre. Le maillage ne se refait que si la taille ou une couleur change.
    /// </remarks>
    public sealed class Horizon : VisualElement
    {
        /// <summary>Le cadre du tracé.</summary>
        public static readonly Vector2 Cadre = new Vector2(460f, 480f);

        /// <summary>Les maisons : la gauche, le bas du toit, la largeur, la hauteur du toit.</summary>
        public static readonly IReadOnlyList<(float X, float Y, float Largeur, float Toit)> Village = new[]
        {
            (18f, 404f, 26f, 12f), (44f, 396f, 22f, 12f), (66f, 402f, 30f, 14f), (96f, 392f, 22f, 11f), (118f, 400f, 28f, 13f), (146f, 408f, 24f, 11f),
            (282f, 412f, 26f, 12f), (308f, 402f, 22f, 12f), (330f, 394f, 28f, 14f), (358f, 402f, 24f, 11f), (382f, 396f, 26f, 13f), (408f, 406f, 24f, 11f),
        };

        /// <summary>Les crêtes, de la plus lointaine à celle du village : la hauteur, l'ampleur, la longueur, la phase.</summary>
        public static readonly IReadOnlyList<(float Y, float Ampleur, float Longueur, float Phase)> Collines = new[]
        {
            (236f, 26f, 74f, 1.1f), (292f, 30f, 92f, 3.4f), (350f, 28f, 80f, 5.6f), (424f, 9f, 104f, 2.2f),
        };

        /// <summary>Le soleil : son centre et son rayon.</summary>
        public static readonly (Vector2 Centre, float Rayon) Soleil = (new Vector2(312f, 186f), 62f);

        // Jointives dans chaque groupe, elles y font une seule silhouette : deux aplats voisins laisseraient voir leur jointure.
        const int MaisonsParGroupe = 6;

        // Les parts de « page » dans les trois collines lointaines (§6) ; celle du village l'est toute.
        static readonly IReadOnlyList<float> Parts = new[] { 0.56f, 0.74f, 0.88f };
        const int CollineDuMilieu = 1;

        // Une crête passe par un point toutes les 6 unités, un peu au-delà du cadre des deux côtés.
        const float PasDeLaCrete = 6f, DebutDeLaCrete = -10f;
        const int PointsDeLaCrete = 81;

        static readonly CustomStyleProperty<Color> CouleurDuSoleil = new CustomStyleProperty<Color>("--horizon-soleil");
        static readonly CustomStyleProperty<Color> CouleurDeLaPage = new CustomStyleProperty<Color>("--horizon-page");
        static readonly CustomStyleProperty<Color> CouleurDeLaBrume = new CustomStyleProperty<Color>("--horizon-brume");
        // Absente, la teinte de la colline du milieu.
        static readonly CustomStyleProperty<Color> CouleurDesFenetres = new CustomStyleProperty<Color>("--horizon-fenetres");

        (Color Soleil, Color Page, Color Brume, Color? Fenetres) _teintes;

        /// <summary>L'image, à la taille que son parent lui donne.</summary>
        public Horizon()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("horizon");
            generateVisualContent += Dessiner;
            RegisterCallback<CustomStyleResolvedEvent>(resolu => Teinter(resolu.customStyle));
        }

        /// <summary>
        /// Où se pose le cadre du tracé pour couvrir une place sans se déformer, centré en largeur : son échelle, et son
        /// coin haut gauche. Fonction pure.
        /// </summary>
        /// <param name="place">La taille de la place.</param>
        /// <param name="auBas">Vrai pour en garder le bas ; faux pour en garder le milieu.</param>
        public static (float Echelle, Vector2 Coin) Cadrer(Vector2 place, bool auBas)
        {
            var echelle = Mathf.Max(place.x / Cadre.x, place.y / Cadre.y);
            var reste = place - echelle * Cadre;
            return (echelle, new Vector2(reste.x / 2f, auBas ? reste.y : reste.y / 2f));
        }

        void Teinter(ICustomStyle style)
        {
            style.TryGetValue(CouleurDuSoleil, out var soleil);
            style.TryGetValue(CouleurDeLaPage, out var page);
            style.TryGetValue(CouleurDeLaBrume, out var brume);
            var fenetres = style.TryGetValue(CouleurDesFenetres, out var lues) ? lues : (Color?)null;
            if ((soleil, page, brume, fenetres).Equals(_teintes))
                return;
            _teintes = (soleil, page, brume, fenetres);
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var place = contentRect.size;
            if (!(place.x > 0f && place.y > 0f))
                return;
            var crayon = contexte.painter2D;
            var (fond, devant) = (Cadrer(place, auBas: false), Cadrer(place, auBas: true));

            void Remplir(Color teinte, (float Echelle, Vector2 Coin) cadrage, IEnumerable<Vector2> points, float bas = float.PositiveInfinity)
            {
                crayon.fillColor = teinte;
                crayon.TracerLeContour(points.Select(point => cadrage.Coin + cadrage.Echelle * point).Select(point => new Vector2(point.x, Mathf.Min(point.y, bas))).ToArray());
                crayon.Fill();
            }

            var collines = Parts.Select(part => Color.Lerp(_teintes.Brume, _teintes.Page, part)).ToArray();
            Remplir(_teintes.Soleil, fond, Hexagone.Sommets(Soleil.Centre + Soleil.Rayon * Vector2.down, 2f * Soleil.Rayon / Hexagone.Hauteur));
            for (var rang = 0; rang < collines.Length; rang++)
                Remplir(collines[rang], fond, Colline(Collines[rang]), place.y);
            for (var premiere = 0; premiere < Village.Count; premiere += MaisonsParGroupe)
                Remplir(_teintes.Page, devant, Silhouette(Village.Skip(premiere).Take(MaisonsParGroupe).ToArray()));
            // Deux maisons sur trois ont une fenêtre.
            foreach (var maison in Village.Where((_, rang) => rang % 3 != 1))
                Remplir(_teintes.Fenetres ?? collines[CollineDuMilieu], devant, Fenetre(maison));
            // Le sol du village continue sous l'image, à la couleur de la page : aucun trait ne les sépare.
            Remplir(_teintes.Page, devant, Colline(Collines[^1]));
        }

        static IEnumerable<Vector2> Colline((float Y, float Ampleur, float Longueur, float Phase) colline)
        {
            var (hauteur, ampleur, longueur, phase) = colline;
            float Crete(float x) => hauteur - ampleur * (Mathf.Sin(x / longueur + phase) + 0.45f * Mathf.Sin(x / longueur * 2.3f + phase * 1.7f));
            var crete = Enumerable.Range(0, PointsDeLaCrete).Select(rang => DebutDeLaCrete + PasDeLaCrete * rang).Select(x => new Vector2(x, Crete(x))).ToArray();
            // Bien en dessous du cadre.
            const float Fond = 700f;
            return crete.Append(new Vector2(crete[^1].x, Fond)).Append(new Vector2(crete[0].x, Fond));
        }

        // Les murs descendent sous la crête du village, qui les coupe.
        static IEnumerable<Vector2> Silhouette(IReadOnlyList<(float X, float Y, float Largeur, float Toit)> maisons)
        {
            var (gauche, droite) = (maisons[0].X, maisons[^1].X + maisons[^1].Largeur);
            return maisons.SelectMany(maison => new[] { new Vector2(maison.X, maison.Y), new Vector2(maison.X + maison.Largeur / 2f, maison.Y - maison.Toit), new Vector2(maison.X + maison.Largeur, maison.Y) })
                .Append(new Vector2(droite, Cadre.y)).Append(new Vector2(gauche, Cadre.y));
        }

        static IEnumerable<Vector2> Fenetre((float X, float Y, float Largeur, float Toit) maison)
        {
            var milieu = maison.X + maison.Largeur / 2f;
            var (haut, bas) = (maison.Y + 5f, maison.Y + 13f);
            return new[] { new Vector2(milieu - 3f, haut), new Vector2(milieu + 3f, haut), new Vector2(milieu + 3f, bas), new Vector2(milieu - 3f, bas) };
        }
    }
}
