using System;
using Arpendo.Domaine.Interface;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Une icône de Phosphor, graisse Regular (spec UX §1.8) : un dessin de 24 dp, jamais à l'échelle de
    /// police. Sa couleur est à la feuille de qui la porte. Elle n'a pas de nœud d'accessibilité : le
    /// texte qu'elle accompagne, ou le bouton qui la porte, en a un.
    /// </summary>
    /// <remarks>
    /// Les points de code sont ceux de Phosphor v2.1.2, la version de <c>Polices/Phosphor.ttf</c>
    /// (https://raw.githubusercontent.com/phosphor-icons/web/v2.1.2/src/regular/style.css). Un glyphe de
    /// plus entre ici, dans <see cref="Glyphes"/>, puis <c>Arpendo.Editeur.PolicesDInterface.Produire()</c>
    /// le dessine dans l'atlas.
    /// </remarks>
    public sealed class Icone : Label
    {
        /// <summary><c>Info</c>, un cercle.</summary>
        public const string Info = "\uE2CE";

        /// <summary><c>Warning</c>, un triangle.</summary>
        public const string Avertissement = "\uE4E0";

        /// <summary><c>WarningOctagon</c>, un octogone.</summary>
        public const string Bloquant = "\uE4E4";

        /// <summary><c>CheckCircle</c>, une coche dans un cercle.</summary>
        public const string Valide = "\uE184";

        /// <summary><c>XCircle</c>, une croix dans un cercle.</summary>
        public const string Invalide = "\uE4F8";

        /// <summary><c>Check</c>, une coche seule.</summary>
        public const string Coche = "\uE182";

        /// <summary><c>CrosshairSimple</c>, une mire.</summary>
        public const string Recentrer = "\uE1D8";

        /// <summary><c>Lock</c>, un cadenas.</summary>
        public const string Cadenas = "\uE2FA";

        /// <summary><c>ArrowRight</c>, une flèche vers la droite.</summary>
        public const string Fleche = "\uE06C";

        /// <summary><c>ClipboardText</c>, un presse-papiers.</summary>
        public const string Coller = "\uE198";

        /// <summary><c>SteeringWheel</c>, un volant.</summary>
        public const string Volant = "\uE9AC";

        /// <summary><c>HouseLine</c>, une maison.</summary>
        public const string Maison = "\uE2C4";

        /// <summary><c>Clock</c>, une horloge.</summary>
        public const string Horloge = "\uE19A";

        /// <summary><c>Gear</c>, un engrenage.</summary>
        public const string Parametres = "\uE270";

        /// <summary><c>ShieldCheck</c>, une coche dans un bouclier.</summary>
        public const string Permissions = "\uE40C";

        /// <summary><c>ArrowUpRight</c>, une flèche vers le haut à droite : le lien sort de l'application.</summary>
        public const string Sortie = "\uE092";

        /// <summary><c>SignOut</c>, une flèche qui passe une porte.</summary>
        public const string Deconnexion = "\uE42A";

        /// <summary>Tous les glyphes ci-dessus, ceux que l'atlas de Phosphor porte.</summary>
        public const string Glyphes = Info + Avertissement + Bloquant + Valide + Invalide + Coche + Recentrer + Cadenas + Fleche + Coller + Volant + Maison + Horloge
            + Parametres + Permissions + Sortie + Deconnexion;

        /// <summary>Une icône, sans dessin tant que <see cref="Montrer"/> n'en donne pas.</summary>
        public Icone()
        {
            pickingMode = PickingMode.Ignore;
            Montrer(null);
        }

        /// <summary>Montre un dessin à la place du précédent, ou retire l'icône de la mise en page.</summary>
        /// <param name="glyphe">L'un des glyphes ci-dessus, ou <c>null</c> pour la retirer.</param>
        /// <param name="couleur">La classe USS qui le colore.</param>
        public void Montrer(string glyphe, string couleur = null)
        {
            text = glyphe;
            style.display = glyphe == null ? DisplayStyle.None : DisplayStyle.Flex;
            ClearClassList();
            AddToClassList("icone");
            if (couleur != null)
                AddToClassList(couleur);
        }

        /// <summary>Montre l'icône d'un message, à sa couleur, ou retire l'icône de la mise en page.</summary>
        public void Montrer(IconeDeMessage icone)
        {
            var (glyphe, couleur) = icone switch
            {
                IconeDeMessage.Aucune => (null, null),
                IconeDeMessage.Valide => (Valide, "icone--valide"),
                IconeDeMessage.Erreur => (Invalide, "icone--erreur"),
                IconeDeMessage.Avertissement => (Avertissement, "icone--avertissement"),
                _ => throw new ArgumentOutOfRangeException(nameof(icone), icone, null),
            };
            Montrer(glyphe, couleur);
        }
    }
}
