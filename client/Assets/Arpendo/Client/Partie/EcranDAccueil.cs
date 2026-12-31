using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// L'Accueil (spec UX §5) : le nom sur l'hexagone du signe, « Rejoindre une partie » et « Créer ta partie » collés
    /// en bas. Il affiche l'état qu'on lui donne et n'en change pas de lui-même.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Le clavier passe devant les deux blocs, qui gardent leur place dans la colonne : tant que le champ a le focus,
    /// chaque mise en page la fait défiler de ce qu'il faut pour que « Rejoindre une partie » reste au-dessus de lui.
    /// Fermé, la colonne reprend sa place avec lui (<c>Accueil.uss</c>).
    /// </para>
    /// <para>
    /// Toucher la colonne ailleurs que la saisie lui laisse le focus : le clavier, en se fermant, ôterait la flèche
    /// de sous le doigt, et le joueur ne pourrait pas défiler jusqu'à « Créer ta partie ».
    /// </para>
    /// </remarks>
    public sealed class EcranDAccueil : EcranDuSigne
    {
        // Sous le bas de l'anneau, à 33 % (spec UX §4) : la place du dessin validé
        // (documents/audit-visuel/directions/g/etats/pages.css, .creer.defile).
        const float HautDeLaColonne = 0.34f;

        readonly Bloc _rejoindre;
        readonly Bloc _creer;
        readonly CurseurDeDuree _curseur;
        readonly Texte _fin = new Texte(Texte.Corps);
        readonly Bouton _flecheDeCreer;
        readonly LigneDeMessage _messageDeCreer = new LigneDeMessage();
        // Ce que le lecteur d'écran lit, de haut en bas.
        readonly Action<AccessibilityHierarchy>[] _lecture;

        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        public EcranDAccueil(IReadOnlyDictionary<string, string> textes) : this(textes, SigneDePres.TeteDeLaMarque(textes))
        {
        }

        EcranDAccueil(IReadOnlyDictionary<string, string> textes, VisualElement tete) : base(textes, tete, HautDeLaColonne)
        {
            AddToClassList("accueil");
            var titre = new Texte(Texte.Intertitre, textes["rejoindreTitre"]);
            Champ = new ChampDuCode(textes);
            Champ.Fleche.clicked += () => RejoindreDemande?.Invoke();
            _rejoindre = new Bloc("accueil__rejoindre", titre, Champ);

            _curseur = new CurseurDeDuree(textes);
            _curseur.DureeChoisie += duree => DureeChoisie?.Invoke(duree);
            _fin.AddToClassList("accueil__fin");
            _flecheDeCreer = Bouton.Fleche(textes["creerAction"]);
            _flecheDeCreer.clicked += () => CreerDemande?.Invoke();
            var action = new Bloc("accueil__action", new Bloc("accueil__ligne", _fin, _flecheDeCreer), _messageDeCreer);
            _messageDeCreer.AmenerEnVue(action);
            _creer = new Bloc("accueil__creer", _curseur, action);

            _lecture = tete.Children().OfType<Texte>().Append(titre).Select(Lire)
                .Concat(new Action<AccessibilityHierarchy>[] { Champ.AjouterA, _curseur.AjouterA, Lire(_fin), hierarchie => _flecheDeCreer.AjouterA(hierarchie), _messageDeCreer.AjouterA })
                .ToArray();

            Defilement.contentContainer.AddToClassList("accueil__colonne");
            Remplir(_rejoindre, _creer);
            foreach (var element in new[] { this, Defilement.contentViewport, _rejoindre })
                element.RegisterCallback<GeometryChangedEvent>(_ => Placer());
            Defilement.RegisterCallback<PointerDownEvent>(appui =>
            {
                if (!Champ.Saisie.Contains((VisualElement)appui.target))
                    GarderLeFocus(appui);
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Le joueur a choisi une autre durée que celle affichée.</summary>
        public event Action<DureeDePartie> DureeChoisie;

        /// <summary>Le joueur a touché la flèche de « Rejoindre une partie ».</summary>
        public event Action RejoindreDemande;

        /// <summary>Le joueur a touché la flèche de « Créer ta partie ».</summary>
        public event Action CreerDemande;

        public ChampDuCode Champ { get; }

        /// <summary>La fin de la partie, composée (<see cref="LigneDeFin"/>).</summary>
        public string Fin
        {
            get => _fin.text;
            set => _fin.text = value;
        }

        /// <summary>Le message sous « Créer ta partie », ou une chaîne vide.</summary>
        public string MessageDeCreer => _messageDeCreer.Message;

        /// <summary>Affiche un état des deux blocs (spec UX §5.1, §5.2).</summary>
        /// <param name="duree">La durée choisie.</param>
        /// <param name="messageDeRejoindre">Le message sous le champ, ou une chaîne vide.</param>
        /// <param name="iconeDeRejoindre">L'icône devant lui.</param>
        /// <param name="codeRefuse">Le code est refusé : le contour du champ le dit.</param>
        /// <param name="peutRejoindre">La flèche de « Rejoindre une partie » est active : le code est complet.</param>
        /// <param name="enCours">L'action en cours : sa flèche passe en indicateur.</param>
        /// <param name="messageDeCreer">Le message sous la flèche de « Créer ta partie », ou une chaîne vide.</param>
        /// <param name="iconeDeCreer">L'icône devant lui.</param>
        public void Afficher(DureeDePartie duree, string messageDeRejoindre = "", IconeDeMessage iconeDeRejoindre = IconeDeMessage.Aucune, bool codeRefuse = false,
            bool peutRejoindre = false, ActionDeLAccueil enCours = ActionDeLAccueil.Aucune, string messageDeCreer = "", IconeDeMessage iconeDeCreer = IconeDeMessage.Aucune)
        {
            _curseur.Duree = duree;
            Champ.Afficher(messageDeRejoindre, iconeDeRejoindre, codeRefuse);
            Champ.Fleche.Actif = peutRejoindre;
            Champ.Fleche.EnCours = enCours == ActionDeLAccueil.Verification;
            _flecheDeCreer.EnCours = enCours == ActionDeLAccueil.Creation;
            _messageDeCreer.Afficher(messageDeCreer, iconeDeCreer);
        }

        /// <summary>Ramène la colonne en haut.</summary>
        public void RevenirEnHaut() => Defilement.scrollOffset = Vector2.zero;

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que l'écran affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var ajouter in _lecture)
                ajouter(hierarchie);
            SuivreLeDefilement(hierarchie);
        }

        static Action<AccessibilityHierarchy> Lire(Texte texte) => hierarchie => Accessibilite.AjouterLeTexte(hierarchie, texte);

        // La colonne garde sa hauteur d'avant le clavier : les blocs, collés à son bas, ne montent que poussés par lui.
        void Placer()
        {
            Defilement.contentContainer.style.minHeight = Mathf.Max(0f, HauteurAuRepos);
            if (Champ.Saisie.focusController?.focusedElement != Champ.Saisie)
                return;
            // Le bas du bloc, son écart avec l'autre compris, au bas de la fenêtre ; trop haut pour elle, il s'y montre à
            // partir du champ : la flèche s'y voit avec lui.
            var debordement = _creer.layout.y - Defilement.contentViewport.layout.height;
            Defilement.scrollOffset = new Vector2(0f, Mathf.Clamp(debordement, 0f, _rejoindre.layout.y + Champ.layout.y));
        }
    }
}
