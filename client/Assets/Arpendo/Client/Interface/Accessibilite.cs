using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le pont d'un élément vers le lecteur d'écran : UI Toolkit n'en a pas, la hiérarchie
    /// d'accessibilité se construit à la main (ADR client-05, « Contexte »). Le modèle est celui de
    /// l'essai sur le Nothing Phone des 11 et 12 décembre 2026, où TalkBack l'a suivi.
    /// </summary>
    /// <remarks>
    /// Chaque nœud suit le cadre de son élément à chaque mise en page. Celui d'un élément masqué, par
    /// lui-même ou par un parent, est inactif : le lecteur d'écran passe outre.
    /// </remarks>
    public static class Accessibilite
    {
        /// <summary>
        /// Ajoute à <paramref name="hierarchie"/> le nœud de <paramref name="champ"/> : rôle
        /// <see cref="AccessibilityRole.TextField"/>, que TalkBack annonce « edit box », sa valeur, le texte
        /// saisi, et le focus donné au champ quand le lecteur d'écran l'active.
        /// </summary>
        /// <param name="hierarchie">La hiérarchie de l'écran qui porte le champ.</param>
        /// <param name="champ">Le champ.</param>
        /// <param name="libelle">Ce que le lecteur d'écran annonce : le titre du champ.</param>
        /// <param name="indication">Ce qu'il ajoute : le message d'aide.</param>
        /// <returns>Le nœud ajouté.</returns>
        public static AccessibilityNode AjouterLeChamp(AccessibilityHierarchy hierarchie, TextField champ, string libelle, string indication)
        {
            var noeud = Ajouter(hierarchie, champ, AccessibilityRole.TextField, () => libelle);
            noeud.hint = indication;

            // La valeur affichée, et non celle du changement : un champ réécrit la frappe, ou se vide, sans en
            // lever un (SetValueWithoutNotify).
            void SuivreLaValeur() => noeud.value = champ.value;

            SuivreLaValeur();
            champ.RegisterValueChangedCallback(_ => SuivreLaValeur());
            champ.RegisterCallback<GeometryChangedEvent>(_ => SuivreLaValeur());
            noeud.invoked += () =>
            {
                champ.Focus();
                return true;
            };
            return noeud;
        }

        /// <summary>
        /// Ajoute à <paramref name="hierarchie"/> le nœud de <paramref name="texte"/>, dont il suit le
        /// contenu.
        /// </summary>
        /// <returns>Le nœud ajouté.</returns>
        public static AccessibilityNode AjouterLeTexte(AccessibilityHierarchy hierarchie, TextElement texte) =>
            AjouterLeContenu(hierarchie, texte, AccessibilityRole.StaticText, texte);

        /// <summary>
        /// Fait lire <paramref name="texte"/> au lecteur d'écran, sans y déplacer son focus ; sans effet
        /// lecteur éteint.
        /// </summary>
        public static void Annoncer(string texte)
        {
            if (AssistiveSupport.isScreenReaderEnabled)
                AssistiveSupport.notificationDispatcher.SendAnnouncement(texte);
        }

        /// <summary>
        /// Le nœud de <paramref name="bouton"/>, dont il suit <paramref name="libelle"/> : l'activer au
        /// lecteur d'écran appuie le bouton. Pour une vue, c'est <see cref="Bouton.AjouterA"/>, qui suit
        /// aussi son activité.
        /// </summary>
        internal static AccessibilityNode AjouterLeBouton(AccessibilityHierarchy hierarchie, Bouton bouton, TextElement libelle)
        {
            var noeud = AjouterLeContenu(hierarchie, bouton, AccessibilityRole.Button, libelle);
            noeud.invoked += bouton.Appuyer;
            return noeud;
        }

        /// <summary>Appuie un bouton sans le toucher, ce que fait le lecteur d'écran.</summary>
        /// <returns>Faux si le bouton était désactivé, et rien ne s'est passé.</returns>
        internal static bool Appuyer(Button bouton)
        {
            var actif = bouton.enabledInHierarchy;
            using var appui = NavigationSubmitEvent.GetPooled();
            appui.target = bouton;
            bouton.SendEvent(appui);
            return actif;
        }

        static AccessibilityNode AjouterLeContenu(AccessibilityHierarchy hierarchie, VisualElement element, AccessibilityRole role, TextElement texte)
        {
            var noeud = Ajouter(hierarchie, element, role, () => texte.text);
            texte.RegisterValueChangedCallback(changement => Suivre(noeud, changement.newValue));
            return noeud;
        }

        // Sans place à l'écran, ou sans texte à lire, un nœud est inactif : un message effacé se tait avant sa mise en page.
        // Un trait d'union conditionnel ne se prononce pas.
        static void Suivre(AccessibilityNode noeud, string libelle)
        {
            noeud.label = libelle.Replace("\u00AD", "");
            noeud.isActive = libelle.Length > 0 && noeud.frameGetter() != Rect.zero;
        }

        /// <summary>
        /// Ajoute à <paramref name="hierarchie"/> le nœud d'un élément, qui suit son cadre et
        /// <paramref name="libelle"/> à chaque mise en page ; sa valeur, son état et ses actions sont à qui
        /// l'ajoute.
        /// </summary>
        internal static AccessibilityNode Ajouter(AccessibilityHierarchy hierarchie, VisualElement element, AccessibilityRole role, Func<string> libelle)
        {
            var noeud = hierarchie.AddNode(libelle());
            noeud.role = role;
            noeud.frameGetter = () => Ecran.CadreALEcran(element);

            // Un élément masqué dès le départ n'aura pas de mise en page : son nœud naît inactif.
            Suivre(noeud, libelle());
            element.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                // Un texte changé hors d'un panneau n'a pas levé d'événement.
                Suivre(noeud, libelle());
                hierarchie.RefreshNodeFrames();
            });
            // Hors d'un panneau, rien ne se met en page : l'écran qu'on repose repart de nœuds inactifs.
            element.RegisterCallback<DetachFromPanelEvent>(_ => noeud.isActive = false);
            return noeud;
        }
    }
}
