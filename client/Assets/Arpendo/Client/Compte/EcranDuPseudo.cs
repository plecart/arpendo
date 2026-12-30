using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// L'écran du choix du pseudo (spec UX §4.1), dans le calque <see cref="Calque.Ecran"/> : le titre, le
    /// sous-titre et le champ, qui défilent s'ils sont trop hauts, et « Continuer » en bas, au-dessus du
    /// clavier ; au-dessus du titre, le relief, un décor. Il affiche l'état qu'on lui donne et n'en change pas de
    /// lui-même.
    /// </summary>
    /// <remarks>
    /// Une mise en page qui cache le champ, son message ou « Réessayer » — le clavier qui s'ouvre, un
    /// message plus haut — défile jusqu'à eux ; le défilement du joueur n'en est pas une.
    /// </remarks>
    public sealed class EcranDuPseudo : VisualElement
    {
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly Texte[] _textes;
        readonly Bouton _reessayer;
        readonly Bouton _continuer;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public EcranDuPseudo(IReadOnlyDictionary<string, string> textes)
        {
            _textes = new[] { new Texte(Texte.Titre, textes["pseudoTitre"]), new Texte(Texte.Corps, textes["pseudoSousTitre"]) };
            Champ = new ChampDuPseudo(textes);
            _reessayer = Bouton.Secondaire(textes["attenteActionReessayer"]);
            _reessayer.clicked += () => ReessayerDemande?.Invoke();
            _continuer = Bouton.DAction(textes["pseudoContinuer"]);
            _continuer.clicked += () => ContinuerDemande?.Invoke();

            AddToClassList("calque");
            AddToClassList("pseudo");
            _defilement.AddToClassList("pseudo__contenu");
            _textes[1].AddToClassList("pseudo__sous-titre");
            foreach (var texte in _textes)
                _defilement.Add(texte);
            var saisie = new Bloc("pseudo__saisie", Champ, _reessayer);
            _defilement.Add(saisie);
            var zone = new ZoneSure(suitLeClavier: true);
            var relief = new Bloc("pseudo__relief", new Bloc("pseudo__courbes", new Bloc("pseudo__sommet")));
            zone.Add(new Bloc("pseudo__haut", relief));
            zone.Add(_defilement);
            zone.Add(_continuer);
            Add(zone);

            foreach (var element in new[] { _defilement.contentViewport, saisie })
                element.RegisterCallback<GeometryChangedEvent>(_ => _defilement.ScrollTo(saisie));
            foreach (var bouton in new[] { _reessayer, _continuer })
                bouton.RegisterCallback<PointerDownEvent>(GarderLeFocus, TrickleDown.TrickleDown);
            Afficher(textes["pseudoAide"]);
        }

        /// <summary>Le joueur a touché « Réessayer ».</summary>
        public event Action ReessayerDemande;

        /// <summary>Le joueur a touché « Continuer ».</summary>
        public event Action ContinuerDemande;

        /// <summary>Le champ.</summary>
        public ChampDuPseudo Champ { get; }

        /// <summary>Affiche un état du champ (spec UX §4.1) et ce qu'il permet.</summary>
        /// <param name="message">Le message sous la saisie.</param>
        /// <param name="icone">L'icône devant lui.</param>
        /// <param name="enCours">Une vérification est en cours : l'indicateur.</param>
        /// <param name="peutContinuer">« Continuer » est actif.</param>
        /// <param name="peutReessayer">« Réessayer » est affiché.</param>
        /// <param name="envoiEnCours">Le pseudo est parti : l'indicateur dans « Continuer ».</param>
        public void Afficher(string message, IconeDeMessage icone = IconeDeMessage.Aucune, bool enCours = false, bool peutContinuer = false, bool peutReessayer = false,
            bool envoiEnCours = false)
        {
            Champ.AfficherLeMessage(message, icone);
            Champ.EnCours = enCours;
            _continuer.EnCours = envoiEnCours;
            _continuer.Actif = peutContinuer;
            _reessayer.style.display = peutReessayer ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var texte in _textes)
                Accessibilite.AjouterLeTexte(hierarchie, texte);
            Champ.AjouterA(hierarchie);
            _reessayer.AjouterA(hierarchie);
            _continuer.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        // L'appui ôterait le focus au champ, le clavier se fermerait, et le bouton, qui descend avec lui, ne
        // serait plus sous le doigt au relâchement : Clickable y perd l'appui (sources d'Unity 6000.3,
        // PointerDownEvent.PostDispatch et Clickable.ProcessUpEvent).
        void GarderLeFocus(PointerDownEvent appui) => focusController.IgnoreEvent(appui);
    }
}
