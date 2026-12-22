using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un texte affiché : le style d'un jeton de la spec UX §1.2 (<c>Typographie.uss</c>), l'échelle de
    /// police du système, et autant de lignes qu'il faut, jamais de troncature.
    /// </summary>
    public sealed class Texte : Label
    {
        /// <summary>Le style <c>type-title</c>.</summary>
        public const string Titre = "type-title";

        /// <summary>Le style <c>type-body</c>.</summary>
        public const string Corps = "type-body";

        /// <summary>Le style <c>type-label</c>.</summary>
        public const string Libelle = "type-label";

        /// <summary>Le style <c>type-caption</c>.</summary>
        public const string Legende = "type-caption";

        /// <param name="style">La classe du jeton : <see cref="Titre"/>, <see cref="Corps"/>, etc.</param>
        /// <param name="contenu">Le texte.</param>
        public Texte(string style, string contenu = "") : base(contenu)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("texte");
            AddToClassList(style);
            EchelleDePolice.Suivre(this);
        }
    }
}
