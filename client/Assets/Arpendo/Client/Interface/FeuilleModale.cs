using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// La feuille modale, composant unique de la spec UX §2.5 : au bas de l'écran, sur un voile qui bloque l'écran
    /// dessous, une bande verte qui porte le titre, puis le corps. Elle a la hauteur de son contenu, jusqu'à 55 % de
    /// l'écran ; au-delà, le corps défile.
    /// </summary>
    /// <remarks>
    /// Le glissement de la bande, un appui au-dessus de la feuille et le retour Android demandent sa fermeture à qui la
    /// tient (<see cref="FermetureDemandee"/>), qui la ferme ou non. Ouverte, elle est offerte au lecteur d'écran et garde
    /// le focus, sans lequel elle n'entendrait pas le retour (<see cref="Calques.Offrir"/>). Elle suit le clavier
    /// d'un champ de son corps (spec UX §2.3), pas celui d'une boîte ouverte au-dessus d'elle (<see cref="ZoneSure"/>).
    /// </remarks>
    public sealed class FeuilleModale : VisualElement
    {
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly VisualElement _panneau = new VisualElement { focusable = true };
        readonly OuvertureAnimee _ouverture;
        readonly GlissementDeFermeture _glissement;
        Calques _calques;
        bool _annulable = true;

        /// <param name="titre">Le titre, dans la bande.</param>
        /// <param name="corps">Ce qu'elle montre, d'un bord de l'écran à l'autre : ses marges sont à lui, <c>--space-4</c> au
        /// moins de chaque côté (<see cref="ZoneSure"/>). Il peut changer de hauteur, feuille ouverte.</param>
        /// <param name="ajouterLeCorps">Ajoute le corps à la hiérarchie du lecteur d'écran, où le titre est déjà.</param>
        public FeuilleModale(string titre, VisualElement corps, Action<AccessibilityHierarchy> ajouterLeCorps)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");
            AddToClassList("feuille");

            var voile = new VisualElement();
            voile.AddToClassList("calque");
            voile.AddToClassList("feuille__voile");
            voile.AddManipulator(new Clickable(DemanderLaFermeture));
            Add(voile);

            var nom = new Texte(Texte.CorpsGras, titre);
            nom.AddToClassList("feuille__titre");
            Accessibilite.AjouterLeTexte(_hierarchie, nom);
            ajouterLeCorps(_hierarchie);

            var bande = new Bloc("feuille__bande", ContourDuCadre.DuBas(), nom) { pickingMode = PickingMode.Position };
            _glissement = new GlissementDeFermeture(bande, _panneau, () => Annulable, DemanderLaFermeture);
            _defilement.Add(corps);
            _defilement.verticalScroller.valueChanged += _ => RelireLesCadres();
            // Un corps qui change de hauteur déplace aussi la bande.
            _defilement.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => RelireLesCadres());
            var zone = new ZoneSure(suitLeClavier: true, enHaut: false, horsDesCoins: true);
            zone.AddToClassList("feuille__fond");
            zone.Add(_defilement);
            _panneau.AddToClassList("feuille__panneau");
            _panneau.Add(bande);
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
        }

        /// <summary>Le joueur veut fermer la feuille ; rien ne la ferme que <see cref="Fermer"/>.</summary>
        public event Action FermetureDemandee;

        /// <summary>
        /// Vrai si le joueur peut demander la fermeture. Sinon, ni le glissement, ni le voile, ni le retour
        /// Android n'ont d'effet : la feuille ne bouge pas, et un glissement en cours s'abandonne.
        /// </summary>
        public bool Annulable
        {
            get => _annulable;
            set
            {
                _annulable = value;
                if (!value)
                    _glissement.Finir();
            }
        }

        /// <summary>Ouvre la feuille dans <paramref name="calques"/>, son corps en haut ; sans effet si elle est
        /// ouverte.</summary>
        public void Ouvrir(Calques calques)
        {
            if (_ouverture.Ouverte)
                return;
            _calques = calques;
            calques[Calque.Feuille].Add(this);
            _defilement.scrollOffset = Vector2.zero;
            _ouverture.Ouvrir();
            calques.Offrir(Calque.Feuille, _hierarchie, _panneau);
        }

        /// <summary>
        /// Ferme la feuille, puis la retire de son calque ; sans effet si elle est fermée. Dès l'appel, elle
        /// ne répond plus, pas même à un doigt déjà posé, et un glissement en cours s'abandonne.
        /// </summary>
        public void Fermer()
        {
            if (!_ouverture.Ouverte)
                return;
            _glissement.Finir();
            DoigtsPoses.Annuler(this);
            _ouverture.Fermer();
            _calques.Offrir(Calque.Feuille, null);
        }

        // La seule voie des trois gestes.
        void DemanderLaFermeture()
        {
            if (Annulable && _ouverture.Ouverte)
                FermetureDemandee?.Invoke();
        }

        void RelireLesCadres() => _hierarchie.RefreshNodeFrames();

        void SurLaFin()
        {
            RelireLesCadres();
            if (!_ouverture.Ouverte)
                RemoveFromHierarchy();
        }
    }
}
