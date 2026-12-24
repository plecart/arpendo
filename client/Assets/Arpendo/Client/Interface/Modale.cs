using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La boîte modale, composant unique de la spec UX §2.6 : un titre s'il en faut un, un corps, une
    /// action et, sous elle, son annulation s'il y en a une, sur un voile qui bloque l'écran dessous et ne
    /// la ferme pas quand on le touche.
    /// </summary>
    /// <remarks>
    /// Ouverte, elle est seule offerte au lecteur d'écran (<see cref="Calques.Offrir"/>), et elle a le
    /// focus : le panneau n'envoie le retour Android qu'à l'élément qui l'a. Le retour vaut l'annulation ;
    /// sans elle, il ne fait rien. Une boîte ne change pas de texte : une par ouverture, s'il en change.
    /// Des textes trop hauts défilent au-dessus des boutons.
    /// </remarks>
    public sealed class Modale : VisualElement
    {
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        readonly OuvertureAnimee _ouverture;
        readonly ScrollView _textes = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly Bouton _action;
        readonly Bouton _annulation;
        readonly Bouton[] _boutons;
        Calques _calques;

        /// <param name="titre">Le titre, ou <c>null</c>.</param>
        /// <param name="corps">Le texte.</param>
        /// <param name="action">Le bouton du haut. Comme l'annulation, il ne ferme pas la boîte de lui-même.</param>
        /// <param name="annulation">Le bouton du bas, que le retour Android appuie, ou <c>null</c>.</param>
        public Modale(string titre, string corps, Bouton action, Bouton annulation = null)
        {
            (_action, _annulation) = (action, annulation);
            _boutons = annulation == null ? new[] { action } : new[] { action, annulation };
            annulation?.AddToClassList("modale__annulation");
            focusable = true;
            RegisterCallback<NavigationCancelEvent>(_ => SurLeRetour());
            AddToClassList("calque");
            AddToClassList("modale");
            if (titre != null)
                AjouterLeTexte(new Texte(Texte.Titre, titre));
            AjouterLeTexte(new Texte(Texte.Corps, corps));
            _textes.AddToClassList("modale__textes");
            _textes.verticalScroller.valueChanged += _ => _hierarchie.RefreshNodeFrames();
            var boite = new Bloc("modale__boite", _textes);
            foreach (var bouton in _boutons)
            {
                boite.Add(bouton);
                bouton.AjouterA(_hierarchie);
            }
            var zone = new ZoneSure();
            zone.Add(new Bloc("modale__centre", boite));
            Add(zone);
            _ouverture = new OuvertureAnimee(this);
            _ouverture.Finie += SurLaFin;
        }

        /// <summary>
        /// Vrai le temps de l'action que l'appui a lancée (<see cref="Bouton.EnCours"/>) : aucun bouton ne
        /// répond, ni le retour Android.
        /// </summary>
        public bool EnCours
        {
            get => _action.EnCours;
            set
            {
                _action.EnCours = value;
                if (_annulation != null)
                    _annulation.Actif = !value;
                // Le bouton appuyé avait le focus : désactivé, il le perd, et le retour avec lui.
                if (_ouverture.Ouverte)
                    Focus();
            }
        }

        /// <summary>Ouvre la boîte dans <paramref name="calques"/> ; sans effet si elle est ouverte.</summary>
        public void Ouvrir(Calques calques)
        {
            if (_ouverture.Ouverte)
                return;
            _calques = calques;
            calques[Calque.Modale].Add(this);
            Rendre(tactile: true);
            calques.Offrir(Calque.Modale, _hierarchie);
            _ouverture.Ouvrir();
            Focus();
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
            _calques.Offrir(Calque.Modale, null);
            _ouverture.Fermer();
        }

        void SurLeRetour()
        {
            if (_ouverture.Ouverte)
                _annulation?.Appuyer();
        }

        void Rendre(bool tactile)
        {
            foreach (var bouton in _boutons)
                bouton.pickingMode = tactile ? PickingMode.Position : PickingMode.Ignore;
        }

        void AjouterLeTexte(Texte texte)
        {
            _textes.Add(texte);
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
