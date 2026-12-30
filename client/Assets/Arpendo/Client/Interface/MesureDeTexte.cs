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
        /// Les métriques des lettres d'un contenu. Un caractère que la police n'a pas se dessine dans une autre, et
        /// n'est pas compté.
        /// </summary>
        public static IEnumerable<GlyphMetrics> Lettres(this FontAsset police, string contenu) =>
            contenu.Where(lettre => police.HasCharacter(lettre)).Select(lettre => police.characterLookupTable[lettre].glyph.metrics);
    }
}
