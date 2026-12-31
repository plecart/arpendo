using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une surface en pointe des deux côtés (spec UX §1.3), derrière un libellé. L'avancée des pointes, que donne
    /// <c>--pointe-bout</c>, est fixe : une surface plus haute les a plus ouvertes.
    /// </summary>
    public sealed class Pointe : Polygone
    {
        static readonly CustomStyleProperty<float> Avancee = new CustomStyleProperty<float>("--pointe-bout");

        float _avancee;

        /// <param name="classe">La classe USS, qui donne sa place et ses couleurs.</param>
        public Pointe(string classe) : base("pointe", classe) =>
            RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                resolu.customStyle.TryGetValue(Avancee, out var avancee);
                if (avancee == _avancee)
                    return;
                _avancee = avancee;
                MarkDirtyRepaint();
            });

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

        /// <inheritdoc/>
        protected override IReadOnlyList<Vector2> SommetsRentres(float retrait) => Sommets(contentRect.size, _avancee, retrait);
    }
}
