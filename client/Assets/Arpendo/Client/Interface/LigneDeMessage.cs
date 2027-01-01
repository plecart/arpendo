using Arpendo.Domaine.Interface;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un message, son icône devant, centrée sur sa première ligne : en <c>type-label</c>, celui d'un champ ou d'une
    /// action, à <c>space-2</c> sous lui (spec UX §1.9) ; en <c>type-body</c>, un message que la page place. Vide, il ne
    /// prend aucune place.
    /// </summary>
    public sealed class LigneDeMessage : VisualElement
    {
        readonly Icone _icone = new Icone();
        readonly Texte _texte;

        /// <summary>Une ligne sans message.</summary>
        /// <param name="style">Le style du message : <see cref="Texte.Etiquette"/>, ou <see cref="Texte.Corps"/>.</param>
        public LigneDeMessage(string style = Texte.Etiquette)
        {
            _texte = new Texte(style);
            pickingMode = PickingMode.Ignore;
            AddToClassList("message");
            EnableInClassList("message--corps", style == Texte.Corps);
            _texte.AddToClassList("message__texte");
            _texte.CentrerSurLaPremiereLigne(_icone);
            Add(_icone);
            Add(_texte);
            Afficher("");
        }

        /// <summary>Le message affiché, ou une chaîne vide.</summary>
        public string Message => _texte.text;

        /// <summary>Remplace le message et l'icône de son état.</summary>
        public void Afficher(string message, IconeDeMessage icone = IconeDeMessage.Aucune)
        {
            _icone.Montrer(icone);
            Ecrire(message);
        }

        /// <summary>Remplace le message, derrière une icône qui ne dit pas un état.</summary>
        /// <param name="message">Le message.</param>
        /// <param name="glyphe">L'un des glyphes d'<see cref="Icone"/>.</param>
        /// <param name="couleur">La classe USS qui le colore.</param>
        public void Afficher(string message, string glyphe, string couleur)
        {
            _icone.Montrer(glyphe, couleur);
            Ecrire(message);
        }

        /// <summary>Quand le message paraît, fait défiler <paramref name="cible"/> jusqu'en vue (<see cref="Texte.AmenerEnVue"/>).</summary>
        public void AmenerEnVue(VisualElement cible) => _texte.AmenerEnVue(cible);

        /// <summary>Ajoute le message à la hiérarchie d'accessibilité de l'écran ; vide, il ne se lit pas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie) => Accessibilite.AjouterLeTexte(hierarchie, _texte);

        void Ecrire(string message)
        {
            _texte.text = message;
            style.display = message.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
