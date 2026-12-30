using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// La page du choix du pseudo (spec UX §4.1), dans le calque <see cref="Calque.Ecran"/> : le titre sur l'hexagone
    /// du signe vu de près, le champ entre son anneau et son œuf, et « Continuer » en bas, ou au-dessus du clavier.
    /// Elle affiche l'état qu'on lui donne et n'en change pas d'elle-même.
    /// </summary>
    /// <remarks>
    /// Le champ est à la même hauteur clavier ouvert ou fermé. Ce qui est sous le signe, « Continuer » compris, défile
    /// quand il ne tient plus entre le haut du champ et le bas de la page, ou le clavier ; un message qui change le
    /// ramène en haut.
    /// </remarks>
    public sealed class EcranDuPseudo : VisualElement
    {
        // Le haut du champ, en part de la hauteur de l'écran (spec UX §4).
        const float HautDuChamp = 0.355f;

        // La marge sous « Continuer », clavier fermé : celle du dessin validé
        // (documents/audit-visuel/directions/g/style.css, .pseudo .bas).
        const float BasEnDp = 34f, BasEnPart = 0.05f;

        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly Bloc _bas = new Bloc("pseudo__bas");
        readonly Bouton _reessayer;
        readonly Bouton _continuer;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public EcranDuPseudo(IReadOnlyDictionary<string, string> textes)
        {
            Titre = new Texte(Texte.Titre, textes["pseudoTitre"]);
            Champ = new ChampDuPseudo(textes);
            _reessayer = Bouton.Secondaire(textes["attenteActionReessayer"]);
            _reessayer.clicked += () => ReessayerDemande?.Invoke();
            _continuer = Bouton.DAction(textes["pseudoContinuer"]);
            _continuer.clicked += () => ContinuerDemande?.Invoke();

            AddToClassList("calque");
            AddToClassList("pseudo");
            var signe = new SigneDePres(textes);
            var haut = new ZoneSure();
            haut.AddToClassList("calque");
            haut.Add(new Bloc("tete", Titre));
            _defilement.AddToClassList("pseudo__defilement");
            _defilement.contentContainer.AddToClassList("pseudo__colonne");
            foreach (var element in new VisualElement[] { Champ, _reessayer, new Bloc("pseudo__vide"), _continuer, _bas })
                _defilement.Add(element);
            var dessous = new ZoneSure(suitLeClavier: true, enHaut: false, horsDesCoins: true);
            dessous.AddToClassList("calque");
            dessous.Add(_defilement);
            Add(signe);
            Add(haut);
            Add(dessous);
            signe.PoserDessous(_defilement, HautDuChamp);

            RegisterCallback<GeometryChangedEvent>(_ => Champ.Dimensionner(layout.width));
            foreach (var element in new[] { this, _defilement.contentViewport })
                element.RegisterCallback<GeometryChangedEvent>(_ => EcarterDuBas());
            foreach (var bouton in new[] { _reessayer, _continuer })
                bouton.RegisterCallback<PointerDownEvent>(GarderLeFocus, TrickleDown.TrickleDown);
            Afficher(textes["pseudoAide"]);
        }

        /// <summary>Le joueur a touché « Réessayer ».</summary>
        public event Action ReessayerDemande;

        /// <summary>Le joueur a touché « Continuer ».</summary>
        public event Action ContinuerDemande;

        /// <summary>Le titre, sous lequel un bandeau se pose (<see cref="VueDuBandeau.LigneAuDessus"/>).</summary>
        public Texte Titre { get; }

        /// <summary>Le champ.</summary>
        public ChampDuPseudo Champ { get; }

        /// <summary>Affiche un état du champ (spec UX §4.1) et ce qu'il permet.</summary>
        /// <param name="message">Le message de l'état, sous le champ ; à côté de ✓, « Définitif » prend sa place.</param>
        /// <param name="icone">L'icône au bout du champ.</param>
        /// <param name="enCours">Une vérification est en cours : l'indicateur, à la place de l'icône.</param>
        /// <param name="peutContinuer">« Continuer » est actif.</param>
        /// <param name="peutReessayer">« Réessayer » est affiché.</param>
        /// <param name="envoiEnCours">Le pseudo est parti : l'indicateur dans « Continuer ».</param>
        public void Afficher(string message, IconeDeMessage icone = IconeDeMessage.Aucune, bool enCours = false, bool peutContinuer = false, bool peutReessayer = false,
            bool envoiEnCours = false)
        {
            var affiche = Champ.Message;
            Champ.Afficher(message, icone);
            Champ.EnCours = enCours;
            _continuer.EnCours = envoiEnCours;
            _continuer.Actif = peutContinuer;
            _reessayer.style.display = peutReessayer ? DisplayStyle.Flex : DisplayStyle.None;
            if (Champ.Message != affiche)
                _defilement.scrollOffset = Vector2.zero;
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, Titre);
            Champ.AjouterA(hierarchie);
            _reessayer.AjouterA(hierarchie);
            _continuer.AjouterA(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        // Ce qui manque à la zone sûre pour la marge du dessin ; clavier ouvert, rien.
        void EcarterDuBas()
        {
            var zone = worldBound.yMax - _defilement.contentViewport.worldBound.yMax;
            _bas.style.height = Mathf.Max(0f, Mathf.Max(BasEnDp, BasEnPart * layout.height) - zone);
        }

        // L'appui ôterait le focus au champ, le clavier se fermerait, et le bouton, qui descend avec lui, ne
        // serait plus sous le doigt au relâchement : Clickable y perd l'appui (sources d'Unity 6000.3,
        // PointerDownEvent.PostDispatch et Clickable.ProcessUpEvent).
        void GarderLeFocus(PointerDownEvent appui) => focusController.IgnoreEvent(appui);
    }
}
