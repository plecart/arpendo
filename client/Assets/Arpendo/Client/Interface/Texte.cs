using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un texte affiché : le style d'un jeton de la spec UX §1.2 (<c>Typographie.uss</c>), l'échelle de
    /// police du système, et autant de lignes qu'il faut, jamais de troncature. Il s'affiche tel quel : une
    /// balise tapée par le joueur n'y a aucun effet.
    /// </summary>
    public sealed class Texte : Label
    {
        /// <summary>Le style <c>type-display</c>.</summary>
        public const string Titre = "type-display";

        /// <summary>Le nom « Arpendo » en tête de l'Accueil, hors de l'échelle de la spec UX §1.2 (<c>Marque.uss</c>).</summary>
        public const string Nom = "nom-en-tete";

        /// <summary>Le style <c>type-headline</c>.</summary>
        public const string Intertitre = "type-headline";

        /// <summary>Le style <c>type-body</c>, graisse 400.</summary>
        public const string Corps = "type-body";

        /// <summary>Le style <c>type-body</c>, graisse 700.</summary>
        public const string CorpsGras = "type-body-700";

        /// <summary>Le style <c>type-label</c>.</summary>
        public const string Etiquette = "type-label";

        /// <summary>Le style <c>type-caption</c>.</summary>
        public const string Legende = "type-caption";

        /// <param name="style">La classe du jeton : <see cref="Titre"/>, <see cref="Corps"/>, etc.</param>
        /// <param name="contenu">Le texte.</param>
        /// <param name="fixe">Vrai pour un étalon, qui mesure une place à 100 %, quelle que soit l'échelle de police.</param>
        public Texte(string style, string contenu = "", bool fixe = false) : base(contenu)
        {
            pickingMode = PickingMode.Ignore;
            enableRichText = false;
            AddToClassList("texte");
            AddToClassList(style);
            EchelleDePolice.Suivre(this, fixe);
        }

        /// <summary>La hauteur d'une ligne, à l'échelle de police du moment, dans un panneau.</summary>
        public float HauteurDeLigne => Mesurer("0").y;

        /// <summary>La largeur de son plus long mot, sous laquelle il se couperait, dans un panneau.</summary>
        public float LargeurDuPlusLongMot => text.Split(' ').Max(LargeurDe);

        /// <summary>La largeur d'un contenu sur une seule ligne, au style de ce texte, dans un panneau.</summary>
        public float LargeurDe(string contenu) => Mesurer(contenu).x;

        /// <summary>
        /// Ses lignes, de haut en bas, dans un panneau : la largeur de chacune, et le bas de ses lettres, jambages
        /// compris, sous le haut de ce texte. UI Toolkit ne dit que la taille de l'ensemble.
        /// </summary>
        public IEnumerable<(float Largeur, float Bas)> Lignes()
        {
            var police = resolvedStyle.unityFontDefinition.fontAsset;
            var (metriques, echelle) = (police.faceInfo, resolvedStyle.fontSize / police.faceInfo.pointSize);
            // Un caractère que la police n'a pas se dessine dans une autre, et n'est pas compté.
            float Jambage(string ligne) => ligne.Where(lettre => police.HasCharacter(lettre)).Select(lettre => police.characterLookupTable[lettre].glyph.metrics)
                .Select(lettre => lettre.horizontalBearingY - lettre.height).Append(0f).Min();

            var lignes = new List<string>();
            foreach (var mot in text.Split(' '))
            {
                var suite = lignes.Count > 0 ? lignes[^1] + " " + mot : mot;
                if (lignes.Count > 0 && LargeurDe(suite) <= layout.width)
                    lignes[^1] = suite;
                else
                    lignes.Add(mot);
            }
            return lignes.Select((ligne, rang) => (LargeurDe(ligne), (rang * metriques.lineHeight + metriques.ascentLine - Jambage(ligne)) * echelle));
        }

        /// <summary>
        /// Garde un voisin de rangée, aligné en haut comme ce texte, centré sur sa première ligne, à toute
        /// échelle de police.
        /// </summary>
        /// <param name="voisin">Une icône : un élément d'une seule ligne.</param>
        public void CentrerSurLaPremiereLigne(VisualElement voisin)
        {
            void Centrer(GeometryChangedEvent _)
            {
                voisin.style.top = (HauteurDeLigne - voisin.layout.height) / 2f;
            }

            RegisterCallback<GeometryChangedEvent>(Centrer);
            voisin.RegisterCallback<GeometryChangedEvent>(Centrer);
        }

        /// <summary>
        /// Quand ce texte paraît, ou change de cadre, fait défiler <paramref name="cible"/> jusqu'en vue ; sans
        /// effet s'il est vide, ou si elle n'est pas dans un défilement.
        /// </summary>
        /// <param name="cible">Ce texte, ou ce qui se lit avec lui.</param>
        public void AmenerEnVue(VisualElement cible)
        {
            void Defiler()
            {
                if (text.Length > 0)
                    cible.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(cible);
            }

            // À l'image suivante : le défilement n'a pas encore mesuré ce qui dépasse.
            RegisterCallback<GeometryChangedEvent>(_ => schedule.Execute(Defiler));
        }

        Vector2 Mesurer(string contenu) => MeasureTextSize(contenu, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined);
    }
}
