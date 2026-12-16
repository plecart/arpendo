using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le pont d'un champ vers le lecteur d'écran : UI Toolkit n'en a pas, la hiérarchie
    /// d'accessibilité se construit à la main (ADR client-05, « Contexte »). Le modèle est celui de
    /// l'essai sur le Nothing Phone des 11 et 12 décembre 2026, où TalkBack l'a suivi.
    /// </summary>
    public static class Accessibilite
    {
        /// <summary>
        /// Ajoute à <paramref name="hierarchie"/> le nœud de <paramref name="champ"/> : rôle
        /// <see cref="AccessibilityRole.TextField"/>, que TalkBack annonce « edit box », cadre suivi
        /// à chaque mise en page, et le focus donné au champ quand le lecteur d'écran l'active.
        /// </summary>
        /// <param name="hierarchie">La hiérarchie de l'écran qui porte le champ.</param>
        /// <param name="champ">Le champ.</param>
        /// <param name="libelle">Ce que le lecteur d'écran annonce : le titre du champ.</param>
        /// <param name="indication">Ce qu'il ajoute : le message d'aide.</param>
        /// <returns>Le nœud ajouté.</returns>
        public static AccessibilityNode AjouterLeChamp(AccessibilityHierarchy hierarchie, TextField champ, string libelle, string indication)
        {
            var noeud = hierarchie.AddNode(libelle);
            noeud.role = AccessibilityRole.TextField;
            noeud.hint = indication;
            noeud.frameGetter = () => Ecran.CadreALEcran(champ);
            noeud.invoked += () =>
            {
                champ.Focus();
                return true;
            };
            champ.RegisterCallback<GeometryChangedEvent>(_ => hierarchie.RefreshNodeFrames());
            return noeud;
        }
    }
}
