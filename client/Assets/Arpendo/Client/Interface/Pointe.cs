using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une surface en pointe (spec UX §1.3), derrière un libellé ou une saisie. Son bord droit avance toujours ; le
    /// gauche avance, est droit, ou s'entaille pour s'emboîter dans une autre, selon <c>--pointe-gauche</c>. L'avancée,
    /// que donne <c>--pointe-bout</c>, est fixe : une surface plus haute a ses pointes plus ouvertes.
    /// </summary>
    public sealed class Pointe : Polygone
    {
        static readonly CustomStyleProperty<float> Avancee = new CustomStyleProperty<float>("--pointe-bout");
        // 1, une pointe ; 0, un bord droit ; -1, une entaille.
        static readonly CustomStyleProperty<float> SensAGauche = new CustomStyleProperty<float>("--pointe-gauche");

        (float Gauche, float Droite) _avancees;

        /// <param name="classe">La classe USS, qui donne sa place et ses couleurs.</param>
        public Pointe(string classe) : base("pointe", classe) =>
            RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                resolu.customStyle.TryGetValue(Avancee, out var avancee);
                resolu.customStyle.TryGetValue(SensAGauche, out var gauche);
                var avancees = (gauche * avancee, avancee);
                if (avancees == _avancees)
                    return;
                _avancees = avancees;
                MarkDirtyRepaint();
            });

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

        /// <inheritdoc/>
        protected override IReadOnlyList<Vector2> SommetsRentres(float retrait) => Sommets(contentRect.size, _avancees.Gauche, _avancees.Droite, retrait);
    }
}
