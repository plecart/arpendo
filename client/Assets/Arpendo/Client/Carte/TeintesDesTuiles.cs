using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Carte
{
    /// <summary>
    /// Les couleurs et les largeurs de la couche des tuiles (<see cref="CouleursDesTuiles"/>), en valeurs globales que lit
    /// <c>Tuiles.shader</c> d'<c>Arpendo.Carte</c> : le mode change sans toucher aux maillages, comme pour
    /// <see cref="FondDeCarte"/>.
    /// </summary>
    public static class TeintesDesTuiles
    {
        // Le rang d'un joueur est son color_id ; le 0 est celui d'une couleur qui manque.
        static readonly int?[] Joueurs =
            Enumerable.Range(1, PaletteDesJoueurs.Hexadecimales.Count).Select(colorId => (int?)colorId).Prepend(null).ToArray();

        static readonly AplatDeTuile[] Aplats = (AplatDeTuile[])Enum.GetValues(typeof(AplatDeTuile));

        /// <summary>Pose les largeurs et les couleurs du mode, et le suit à chaud tant que <paramref name="racine"/> est
        /// dans un panneau.</summary>
        /// <param name="racine">La racine de l'interface.</param>
        public static void Suivre(VisualElement racine) => Systeme.Suivre(racine, () => Poser(Systeme.Courant.ModeSombre));

        static void Poser(bool sombre)
        {
            Poser("_AplatsDesTuiles", ParAplat(sombre, sousLeTraitInterne: false));
            Poser("_AplatsSousLeTraitInterne", ParAplat(sombre, sousLeTraitInterne: true));
            Poser("_BordsDesTuiles", Joueurs.Select(joueur => FondDeCarte.Couleur(CouleursDesTuiles.Bord(joueur, sombre))));
            // Sans ma couleur, rien n'est à prendre : leur rang 0 ne sert pas.
            Poser("_PaleursDesTuiles", Joueurs.Select(joueur => joueur is int moi ? Paleur(moi, sombre) : default));
            Poser("_TiretesDesTuiles", Joueurs.Select(joueur => joueur is int moi ? FondDeCarte.Couleur(CouleursDesTuiles.Tirete(moi, sombre)) : default));
            Shader.SetGlobalVector("_CheveuDesTuiles", FondDeCarte.Couleur(CouleursDesTuiles.Cheveu(sombre)));

            Shader.SetGlobalFloat("_LargeurDeMonBord", (float)CouleursDesTuiles.LargeurDeMonBord);
            Shader.SetGlobalFloat("_LargeurDuBordDUnAutre", (float)CouleursDesTuiles.LargeurDuBordDUnAutre);
            Shader.SetGlobalFloat("_LargeurDuCheveu", (float)CouleursDesTuiles.LargeurDuCheveu);
            Shader.SetGlobalFloat("_LargeurDuTraitInterne", (float)CouleursDesTuiles.LargeurDuTraitInterne);
            Shader.SetGlobalFloat("_LargeurDuTirete", (float)CouleursDesTuiles.LargeurDuTirete);
            Shader.SetGlobalFloat("_LargeurDeLaPulsation", (float)CouleursDesTuiles.LargeurDeLaPulsation);
        }

        // Les joueurs du premier aplat, puis ceux du suivant.
        static IEnumerable<Vector4> ParAplat(bool sombre, bool sousLeTraitInterne) =>
            from aplat in Aplats
            from joueur in Joueurs
            select FondDeCarte.Couleur(CouleursDesTuiles.Aplat(aplat, joueur, sombre, sousLeTraitInterne));

        static Vector4 Paleur(int moi, bool sombre)
        {
            var (hexadecimale, opacite) = CouleursDesTuiles.Paleur(moi, sombre);
            var couleur = FondDeCarte.Couleur(hexadecimale);
            couleur.w = (float)opacite;
            return couleur;
        }

        static void Poser(string nom, IEnumerable<Vector4> couleurs) => Shader.SetGlobalVectorArray(nom, couleurs.ToArray());
    }
}
