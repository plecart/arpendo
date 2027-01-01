using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using TextElement = UnityEngine.UIElements.TextElement;

namespace Arpendo.Client.Interface
{
    /// <summary>Ce que les mesures de texte de l'interface ajoutent à UI Toolkit et à ses polices.</summary>
    public static class MesureDeTexte
    {
        /// <summary>La taille d'un contenu sur une seule ligne, au style de <paramref name="element"/>, dans un panneau.</summary>
        public static Vector2 MesurerSurUneLigne(this TextElement element, string contenu) =>
            element.MeasureTextSize(contenu, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);

        /// <summary>
        /// Donne à <paramref name="element"/> le plus grand corps où chacune de <paramref name="lignes"/> tient dans la place,
        /// dans un panneau. Le résultat ne dépend pas de la taille précédente.
        /// </summary>
        /// <param name="element">Le texte.</param>
        /// <param name="corps">Le corps à ne pas dépasser.</param>
        /// <param name="place">La largeur, au-dessus de 0.</param>
        /// <param name="lignes">Ses lignes.</param>
        /// <returns>Le corps donné.</returns>
        public static float Ajuster(this TextElement element, float corps, float place, params string[] lignes)
        {
            // La largeur n'est pas tout à fait proportionnelle au corps (3 % de plus à 36 dp qu'à 86, 6000.3.30f1) : elle se
            // remesure.
            float Largeur()
            {
                element.style.fontSize = corps;
                return lignes.Max(ligne => element.MesurerSurUneLigne(ligne).x);
            }

            for (var largeur = Largeur(); largeur > place; largeur = Largeur())
                corps *= place / largeur;
            return corps;
        }

        /// <summary>
        /// Les métriques des lettres d'un contenu. Un caractère que la police n'a pas se dessine dans une autre, et
        /// n'est pas compté.
        /// </summary>
        public static IEnumerable<GlyphMetrics> Lettres(this FontAsset police, string contenu) =>
            contenu.Where(lettre => police.HasCharacter(lettre)).Select(lettre => police.characterLookupTable[lettre].glyph.metrics);
    }
}
