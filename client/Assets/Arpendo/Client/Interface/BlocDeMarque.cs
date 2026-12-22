using System.Collections.Generic;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le bloc de marque de la spec UX §4 — le signe, le logotype, l'accroche —, à l'identique sur
    /// l'attente du démarrage, la mise à jour, Connexion et l'Accueil. Où il se place est à l'écran.
    /// </summary>
    public sealed class BlocDeMarque : VisualElement
    {
        readonly Label _logotype;
        readonly Texte _accroche;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public BlocDeMarque(IReadOnlyDictionary<string, string> textes)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bloc-de-marque");
            var signe = new VisualElement { pickingMode = PickingMode.Ignore };
            signe.AddToClassList("bloc-de-marque__signe");
            // Hors de l'échelle de police : sa taille se fixe en hauteur de capitale (spec UX §1.2).
            _logotype = new Label(textes["marqueNom"]) { pickingMode = PickingMode.Ignore };
            _logotype.AddToClassList("bloc-de-marque__logotype");
            _accroche = new Texte(Texte.Corps, textes["marqueAccroche"]);
            _accroche.AddToClassList("bloc-de-marque__accroche");
            Add(signe);
            Add(_logotype);
            Add(_accroche);
        }

        /// <summary>Ajoute le nom et l'accroche à la hiérarchie d'accessibilité de l'écran.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _logotype);
            Accessibilite.AjouterLeTexte(hierarchie, _accroche);
        }
    }
}
