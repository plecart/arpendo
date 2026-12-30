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

        /// <summary>Le style <c>type-headline</c>.</summary>
        public const string Intertitre = "type-headline";

        /// <summary>Le style <c>type-body</c>, graisse 400.</summary>
        public const string Corps = "type-body";

        /// <summary>Le style <c>type-body</c>, graisse 700.</summary>
        public const string CorpsGras = "type-body-700";

        /// <summary>Le style <c>type-caption</c>.</summary>
        public const string Legende = "type-caption";

        /// <param name="style">La classe du jeton : <see cref="Titre"/>, <see cref="Corps"/>, etc.</param>
        /// <param name="contenu">Le texte.</param>
        public Texte(string style, string contenu = "") : base(contenu)
        {
            pickingMode = PickingMode.Ignore;
            enableRichText = false;
            AddToClassList("texte");
            AddToClassList(style);
            EchelleDePolice.Suivre(this);
        }

        /// <summary>La hauteur d'une ligne, à l'échelle de police du moment, dans un panneau.</summary>
        public float HauteurDeLigne => MeasureTextSize("0", 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).y;

        /// <summary>
        /// Garde un voisin de rangée, aligné en haut comme ce texte, centré sur sa première ligne, à toute
        /// échelle de police.
        /// </summary>
        /// <param name="voisin">Une icône, un compteur : un élément d'une seule ligne.</param>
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
    }
}
