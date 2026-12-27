using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// L'Accueil (spec UX §5), dans le calque <see cref="Calque.Ecran"/> : le bloc de marque, « Rejoindre une
    /// partie », « ou », « Créer une partie », dans une colonne qui défile. Il affiche l'état qu'on lui donne
    /// et n'en change pas de lui-même.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Le clavier raccourcit la colonne sans la réorganiser : tant que le champ a le focus, chaque mise en page
    /// amène le bloc « Rejoindre une partie » en haut, le bloc de marque hors de l'écran ; le défilement du
    /// joueur n'en est pas une. Fermé, la colonne reprend sa place avec lui (<c>Accueil.uss</c>).
    /// </para>
    /// <para>
    /// Toucher la colonne ailleurs que le champ lui laisse le focus : le clavier, en se fermant, ôterait
    /// « Rejoindre » de sous le doigt, et le joueur ne pourrait pas défiler jusqu'à « Créer une partie ».
    /// </para>
    /// </remarks>
    public sealed class EcranDAccueil : VisualElement
    {
        readonly ScrollView _defilement = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
        readonly BlocDeMarque _marque;
        readonly VisualElement _blocRejoindre;
        readonly CurseurDeDuree _curseur;
        readonly Texte _encart = new Texte(Texte.Legende);
        readonly ActionEtMessage _rejoindre;
        readonly ActionEtMessage _creer;
        // Ce que le lecteur d'écran lit, de haut en bas.
        readonly Action<AccessibilityHierarchy>[] _lecture;

        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        public EcranDAccueil(IReadOnlyDictionary<string, string> textes)
        {
            _marque = new BlocDeMarque(textes);
            var (titreDeRejoindre, titreDeCreer) = (new Texte(Texte.Intertitre, textes["rejoindreTitre"]), new Texte(Texte.Intertitre, textes["creerTitre"]));
            Champ = new ChampDuCode(textes);
            _rejoindre = new ActionEtMessage(Bouton.DAction(textes["rejoindreAction"]));
            _rejoindre.Bouton.clicked += () => RejoindreDemande?.Invoke();
            var ou = new Texte(Texte.Corps, textes["accueilOu"]);
            _curseur = new CurseurDeDuree(textes);
            _curseur.DureeChoisie += duree => DureeChoisie?.Invoke(duree);
            _creer = new ActionEtMessage(Bouton.DAction(textes["creerTitre"]));
            _creer.Bouton.clicked += () => CreerDemande?.Invoke();
            _lecture = new Action<AccessibilityHierarchy>[]
            {
                _marque.AjouterA,
                Lire(titreDeRejoindre), Champ.AjouterA, _rejoindre.AjouterA,
                Lire(ou),
                Lire(titreDeCreer), _curseur.AjouterA, Lire(_encart), _creer.AjouterA,
            };

            AddToClassList("calque");
            AddToClassList("accueil");
            _encart.AddToClassList("accueil__encart");
            _blocRejoindre = new Bloc("accueil__bloc", titreDeRejoindre, Champ, _rejoindre);
            _blocRejoindre.AddToClassList("accueil__rejoindre");
            _defilement.AddToClassList("accueil__defilement");
            _defilement.contentContainer.AddToClassList("accueil__colonne");
            _defilement.Add(new Bloc("accueil__blanc"));
            _defilement.Add(_marque);
            _defilement.Add(new Bloc("accueil__blanc"));
            _defilement.Add(_blocRejoindre);
            _defilement.Add(new Bloc("accueil__ou", new Bloc("accueil__filet"), ou, new Bloc("accueil__filet")));
            _defilement.Add(new Bloc("accueil__bloc", titreDeCreer, _curseur, _encart, _creer));
            var zone = new ZoneSure(suitLeClavier: true);
            zone.Add(_defilement);
            Add(zone);

            foreach (var element in new[] { _defilement.contentViewport, _blocRejoindre })
                element.RegisterCallback<GeometryChangedEvent>(_ => MontrerRejoindre());
            _defilement.RegisterCallback<PointerDownEvent>(GarderLeFocus, TrickleDown.TrickleDown);
        }

        /// <summary>Le joueur a choisi une autre durée que celle affichée.</summary>
        public event Action<DureeDePartie> DureeChoisie;

        /// <summary>Le joueur a touché « Rejoindre ».</summary>
        public event Action RejoindreDemande;

        /// <summary>Le joueur a touché « Créer une partie ».</summary>
        public event Action CreerDemande;

        /// <summary>Le champ du code.</summary>
        public ChampDuCode Champ { get; }

        /// <summary>L'encart de la durée choisie, composé (<see cref="EncartDeLaDuree"/>).</summary>
        public string Encart
        {
            get => _encart.text;
            set => _encart.text = value;
        }

        /// <summary>Affiche un état des deux blocs (spec UX §5.1, §5.2).</summary>
        /// <param name="duree">La durée choisie.</param>
        /// <param name="messageDuCode">Le message sous le champ, ou une chaîne vide.</param>
        /// <param name="iconeDuCode">L'icône devant lui.</param>
        /// <param name="peutRejoindre">« Rejoindre » est actif : le code est complet.</param>
        /// <param name="enCours">L'action en cours : son bouton passe en indicateur.</param>
        /// <param name="messageDeRejoindre">Le message sous « Rejoindre », ou une chaîne vide.</param>
        /// <param name="messageDeCreer">Le message sous « Créer une partie », ou une chaîne vide.</param>
        public void Afficher(DureeDePartie duree, string messageDuCode, IconeDeMessage iconeDuCode = IconeDeMessage.Aucune, bool peutRejoindre = false,
            ActionDeLAccueil enCours = ActionDeLAccueil.Aucune, string messageDeRejoindre = "", string messageDeCreer = "")
        {
            _curseur.Duree = duree;
            Champ.AfficherLeMessage(messageDuCode, iconeDuCode);
            _rejoindre.Bouton.Actif = peutRejoindre;
            _rejoindre.Bouton.EnCours = enCours == ActionDeLAccueil.Verification;
            _rejoindre.Message = messageDeRejoindre;
            _creer.Bouton.EnCours = enCours == ActionDeLAccueil.Creation;
            _creer.Message = messageDeCreer;
        }

        /// <summary>Ramène la colonne en haut.</summary>
        public void RevenirEnHaut() => _defilement.scrollOffset = Vector2.zero;

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var ajouter in _lecture)
                ajouter(hierarchie);
            _defilement.verticalScroller.valueChanged += _ => hierarchie.RefreshNodeFrames();
        }

        static Action<AccessibilityHierarchy> Lire(Texte texte) => hierarchie => Accessibilite.AjouterLeTexte(hierarchie, texte);

        void MontrerRejoindre()
        {
            if (Champ.Saisie.focusController?.focusedElement == Champ.Saisie)
                _defilement.scrollOffset = new Vector2(0f, _marque.layout.yMax);
        }

        // Voir EcranDuPseudo.GarderLeFocus, pour ce qu'Unity fait d'un appui dont le bouton s'en va.
        void GarderLeFocus(PointerDownEvent appui)
        {
            if (!Champ.Contains((VisualElement)appui.target))
                focusController.IgnoreEvent(appui);
        }
    }
}
