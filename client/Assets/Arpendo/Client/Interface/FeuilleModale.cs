using System;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La feuille modale, composant unique de la spec UX §2.5 : ancrée en bas, à mi-hauteur, sur un voile
    /// qui bloque l'écran dessous. Son contenu défile, son action reste en bas, au-dessus de la barre de
    /// gestes et du clavier (§2.3).
    /// </summary>
    /// <remarks>
    /// Le glissement de sa poignée, le voile et le retour Android demandent sa fermeture à qui la tient
    /// (<see cref="FermetureDemandee"/>), qui la ferme ou non. Ouverte, elle est offerte au lecteur d'écran
    /// et garde le focus, sans lequel elle n'entendrait pas le retour (<see cref="Calques.Offrir"/>).
    /// </remarks>
    public sealed class FeuilleModale : VisualElement
    {
        readonly ScrollView _corps = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly VisualElement _action = new Bloc("feuille__action");
        readonly VisualElement _panneau = new VisualElement { focusable = true };
        readonly OuvertureAnimee _ouverture;
        ContenuDeFeuille _contenu;
        Calques _calques;

        /// <param name="contenu">Ce qu'elle montre d'abord.</param>
        public FeuilleModale(ContenuDeFeuille contenu)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");
            AddToClassList("feuille");

            var voile = new VisualElement();
            voile.AddToClassList("calque");
            voile.AddToClassList("feuille__voile");
            voile.AddManipulator(new Clickable(DemanderLaFermeture));
            Add(voile);

            var prise = new Bloc("feuille__prise", new Bloc("feuille__poignee")) { pickingMode = PickingMode.Position };
            _ = new GlissementDeFermeture(prise, _panneau, () => Annulable, DemanderLaFermeture);
            _corps.AddToClassList("feuille__corps");
            _corps.verticalScroller.valueChanged += _ => RelireLesCadres();
            var zone = new ZoneSure(suitLeClavier: true, enHaut: false);
            zone.Add(prise);
            zone.Add(_corps);
            zone.Add(_action);
            _panneau.AddToClassList("feuille__panneau");
            _panneau.Add(zone);
            Add(_panneau);

            RegisterCallback<NavigationCancelEvent>(_ => DemanderLaFermeture());
            // Fermée, elle ne répond plus, le temps de sa sortie.
            RegisterCallback<PointerDownEvent>(appui =>
            {
                if (!_ouverture.Ouverte)
                    appui.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            _ouverture = new OuvertureAnimee(this);
            _ouverture.Finie += SurLaFin;
            Montrer(contenu);
        }

        /// <summary>Le joueur veut fermer la feuille ; rien ne la ferme que <see cref="Fermer"/>.</summary>
        public event Action FermetureDemandee;

        /// <summary>
        /// Vrai si le joueur peut demander la fermeture. Sinon, ni le glissement, ni le voile, ni le retour
        /// Android n'ont d'effet : la feuille ne bouge pas.
        /// </summary>
        public bool Annulable { get; set; } = true;

        /// <summary>Remplace le titre, le corps et l'action, feuille ouverte ou non.</summary>
        public void Montrer(ContenuDeFeuille contenu)
        {
            if (contenu == _contenu)
                return;
            _contenu = contenu;
            _corps.Clear();
            _corps.verticalScroller.value = 0f;
            if (contenu.Titre != null)
                _corps.Add(contenu.Titre);
            _corps.Add(contenu.Corps);
            _action.Clear();
            _action.style.display = contenu.Action == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (contenu.Action != null)
                _action.Add(contenu.Action);
            if (_ouverture.Ouverte)
                Offrir();
        }

        /// <summary>Ouvre la feuille dans <paramref name="calques"/> ; sans effet si elle est ouverte.</summary>
        public void Ouvrir(Calques calques)
        {
            if (_ouverture.Ouverte)
                return;
            _calques = calques;
            calques[Calque.Feuille].Add(this);
            _ouverture.Ouvrir();
            Offrir();
        }

        /// <summary>
        /// Ferme la feuille, puis la retire de son calque ; sans effet si elle est fermée. Dès l'appel, elle
        /// ne répond plus.
        /// </summary>
        public void Fermer()
        {
            if (!_ouverture.Ouverte)
                return;
            _ouverture.Fermer();
            _calques.Offrir(Calque.Feuille, null);
        }

        // La seule voie des trois gestes.
        void DemanderLaFermeture()
        {
            if (Annulable && _ouverture.Ouverte)
                FermetureDemandee?.Invoke();
        }

        void Offrir() => _calques.Offrir(Calque.Feuille, _contenu.Hierarchie, _panneau);

        void RelireLesCadres() => _contenu?.Hierarchie.RefreshNodeFrames();

        void SurLaFin()
        {
            RelireLesCadres();
            if (!_ouverture.Ouverte)
                RemoveFromHierarchy();
        }
    }
}
