using System;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Les couleurs du fond de carte, en couleurs globales que lisent les shaders d'<c>Arpendo.Carte</c>
    /// (ADR client-02, « Décision », points 4.4 et 4.7) : le mode change sans toucher à la carte ni à ses
    /// tuiles (spec UX §3.2).
    /// </summary>
    public static class FondDeCarte
    {
        /// <summary>
        /// Le tableau global des shaders, une couleur au rang de chaque <see cref="SurfaceDuFond"/>. Le
        /// projet est en espace gamma : elles y entrent telles quelles.
        /// </summary>
        public const string Couleurs = "_CouleursDuFond";

        static readonly SurfaceDuFond[] Surfaces = (SurfaceDuFond[])Enum.GetValues(typeof(SurfaceDuFond));

        /// <summary>Pose les couleurs du mode, et le suit à chaud tant que <paramref name="racine"/> est dans
        /// un panneau.</summary>
        /// <param name="racine">La racine de l'interface.</param>
        public static void Suivre(VisualElement racine) => Systeme.Suivre(racine, () =>
            Shader.SetGlobalVectorArray(Couleurs, Surfaces.Select(surface => Couleur(CouleursDuFond.Hexadecimale(surface, Systeme.Courant.ModeSombre))).ToArray()));

        /// <summary>Une couleur du domaine, sous la forme <c>#RRVVBB</c>, telle que la lit un shader : opaque.</summary>
        internal static Vector4 Couleur(string hexadecimale)
        {
            ColorUtility.TryParseHtmlString(hexadecimale, out var couleur);
            return couleur;
        }
    }
}
