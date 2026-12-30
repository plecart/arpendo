using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le nom du jeu sur toute la largeur qu'on lui donne (spec UX §1.2, §4), du trait de sa première lettre à
    /// celui de sa dernière. Hors de l'échelle de police : sa taille ne vient que de sa largeur. Sa hauteur est
    /// celle de son corps, ce que ses jambages dépassent un peu.
    /// </summary>
    public sealed class Logotype : Label
    {
        /// <param name="nom">Le nom.</param>
        public Logotype(string nom) : base(nom)
        {
            pickingMode = PickingMode.Ignore;
            enableRichText = false;
            AddToClassList("logotype");
            RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
        }

        /// <summary>
        /// La place du trait d'un mot sur sa ligne, en cadratins : le blanc avant lui, et sa largeur. Fonction pure.
        /// </summary>
        /// <param name="police">Une police qui porte ses caractères.</param>
        /// <param name="mot">Le mot. Un caractère que la police n'a pas se dessine dans une autre, et n'est pas compté.</param>
        /// <param name="interlettrage">L'écart ajouté après chaque lettre, en cadratins.</param>
        public static (float Blanc, float Largeur) Trait(FontAsset police, string mot, float interlettrage)
        {
            var lettres = mot.Where(lettre => police.HasCharacter(lettre)).Select(lettre => police.characterLookupTable[lettre].glyph.metrics).ToArray();
            var (premiere, derniere) = (lettres[0], lettres[^1]);
            var avances = lettres.Sum(lettre => lettre.horizontalAdvance) - (derniere.horizontalAdvance - derniere.horizontalBearingX - derniere.width);
            return (premiere.horizontalBearingX / police.faceInfo.pointSize,
                (avances - premiere.horizontalBearingX) / police.faceInfo.pointSize + (lettres.Length - 1) * interlettrage);
        }

        void Ajuster()
        {
            // letter-spacing se compte en centièmes de cadratin, malgré son unité (Jetons, client/README.md).
            var (blanc, largeur) = Trait(resolvedStyle.unityFontDefinition.fontAsset, text, resolvedStyle.letterSpacing / 100f);
            var corps = layout.width / largeur;
            (style.fontSize, style.height, style.left) = (corps, corps, -blanc * corps);
        }
    }
}
