using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La boîte modale, composant unique de la spec UX §2.6 : un titre s'il en faut un, un corps, des
    /// actions empilées, sur un voile qui bloque l'écran dessous et ne la ferme pas quand on le touche.
    /// </summary>
    /// <remarks>
    /// Ouverte, elle est seule offerte au lecteur d'écran : sa hiérarchie remplace celle de l'écran, qui
    /// revient à la fermeture.
    /// </remarks>
    public sealed class Modale : VisualElement
    {
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        readonly OuvertureAnimee _ouverture;
        readonly Bouton[] _actions;
        AccessibilityHierarchy _dessous;

        /// <param name="titre">Le titre, ou <c>null</c>.</param>
        /// <param name="corps">Le texte.</param>
        /// <param name="actions">Les boutons, de haut en bas. Aucun ne ferme la boîte de lui-même.</param>
        public Modale(string titre, string corps, params Bouton[] actions)
        {
            _actions = actions;
            AddToClassList("calque");
            AddToClassList("modale");
            var boite = new VisualElement();
            boite.AddToClassList("modale__boite");
            if (titre != null)
                AjouterLeTexte(boite, new Texte(Texte.Titre, titre));
            AjouterLeTexte(boite, new Texte(Texte.Corps, corps));
            foreach (var action in actions)
            {
                boite.Add(action);
                action.AjouterA(_hierarchie);
            }
            var centre = new VisualElement { pickingMode = PickingMode.Ignore };
            centre.AddToClassList("modale__centre");
            centre.Add(boite);
            var zone = new ZoneSure();
            zone.Add(centre);
            Add(zone);
            _ouverture = new OuvertureAnimee(this);
            _ouverture.Finie += SurLaFin;
        }

        /// <summary>Ouvre la boîte dans <paramref name="calques"/> ; sans effet si elle est ouverte.</summary>
        public void Ouvrir(Calques calques)
        {
            if (_ouverture.Ouverte)
                return;
            calques[Calque.Modale].Add(this);
            Rendre(tactile: true);
            _dessous = AssistiveSupport.activeHierarchy;
            AssistiveSupport.activeHierarchy = _hierarchie;
            _ouverture.Ouvrir();
        }

        /// <summary>
        /// Ferme la boîte, puis la retire de son calque ; sans effet si elle est fermée. Dès
        /// l'appel, ses boutons ne répondent plus.
        /// </summary>
        public void Fermer()
        {
            if (!_ouverture.Ouverte)
                return;
            Rendre(tactile: false);
            AssistiveSupport.activeHierarchy = _dessous;
            _ouverture.Fermer();
        }

        void Rendre(bool tactile)
        {
            foreach (var action in _actions)
                action.pickingMode = tactile ? PickingMode.Position : PickingMode.Ignore;
        }

        void AjouterLeTexte(VisualElement boite, Texte texte)
        {
            boite.Add(texte);
            Accessibilite.AjouterLeTexte(_hierarchie, texte);
        }

        void SurLaFin()
        {
            _hierarchie.RefreshNodeFrames();
            if (!_ouverture.Ouverte)
                RemoveFromHierarchy();
        }
    }
}
