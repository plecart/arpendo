using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Le style <c>type-hero</c>, sans taille : <see cref="MesureDeTexte.Ajuster"/> la lui donne.</summary>
        public const string Geant = "type-hero";

        /// <summary>Le style <c>type-number</c>.</summary>
        public const string Nombre = "type-number";

        /// <summary>Le style <c>type-timer</c>.</summary>
        public const string Minuteur = "type-timer";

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
        public float HauteurDeLigne => this.MesurerSurUneLigne("0").y;

        /// <summary>La largeur de son plus long mot, sous laquelle il se couperait, dans un panneau.</summary>
        public float LargeurDuPlusLongMot => text.Split(' ').Max(LargeurDe);

        /// <summary>La largeur d'un contenu sur une seule ligne, au style de ce texte, dans un panneau.</summary>
        public float LargeurDe(string contenu) => this.MesurerSurUneLigne(contenu).x;

        /// <summary>
        /// Ses lignes, de haut en bas, dans un panneau : la largeur de chacune, et le bas de ses lettres, jambages
        /// compris, sous le haut de ce texte. UI Toolkit ne dit que la taille de l'ensemble.
        /// </summary>
        public IEnumerable<(float Largeur, float Bas)> Lignes()
        {
            var police = resolvedStyle.unityFontDefinition.fontAsset;
            var (metriques, echelle) = (police.faceInfo, resolvedStyle.fontSize / police.faceInfo.pointSize);
            float Jambage(string ligne) => police.Lettres(ligne).Select(lettre => lettre.horizontalBearingY - lettre.height).Append(0f).Min();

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
        /// Garde une icône de sa rangée, alignée en haut comme ce texte, centrée sur sa première ligne, à toute
        /// échelle de police.
        /// </summary>
        /// <remarks>
        /// Son côté est son corps (<c>Typographie.uss</c>). Sa hauteur mise en page ne servirait pas : arrondie au pixel
        /// selon sa place, elle changerait avec la place qu'elle donne, sans fin.
        /// </remarks>
        public void CentrerSurLaPremiereLigne(Icone icone) =>
            RegisterCallback<GeometryChangedEvent>(_ => icone.style.top = (HauteurDeLigne - icone.resolvedStyle.fontSize) / 2f);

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
    }
}
