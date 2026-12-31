using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// La page du choix de la couleur (spec UX §5.3) : le titre sur l'hexagone du signe, un morceau de carte entre son
    /// anneau et son œuf, les dix couleurs, et en bas « Suivant » ou « Jouer ». Elle affiche l'état qu'on lui donne et n'en
    /// change pas d'elle-même.
    /// </summary>
    /// <remarks>
    /// Les couleurs sont au milieu de la place qui va de l'œuf au bouton. Le message, sous elles ou au-dessus du bouton, se
    /// prend sur la moitié du bas : elles ne montent que s'il n'y tient pas, et la page défile quand le tout ne tient plus.
    /// </remarks>
    public sealed class EcranDeLaCouleur : EcranDuSigne
    {
        // Sous le bas de l'œuf, à 59 % (spec UX §4) : la place du dessin validé
        // (documents/audit-visuel/directions/g/style.css, .palette).
        const float HautDeLaColonne = 0.595f;

        readonly IReadOnlyDictionary<string, string> _textes;
        readonly Texte _titre;
        readonly MorceauDeCarte _morceau;
        readonly GrilleDesCouleurs _grille;
        readonly LigneDeMessage _message = new LigneDeMessage();
        readonly Bloc _sous;
        readonly Bouton _suite;

        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        public EcranDeLaCouleur(IReadOnlyDictionary<string, string> textes) : this(textes, new Texte(Texte.Titre, textes["couleurTitre"]), new MorceauDeCarte())
        {
        }

        EcranDeLaCouleur(IReadOnlyDictionary<string, string> textes, Texte titre, MorceauDeCarte morceau) : base(textes, new Bloc("tete", titre), HautDeLaColonne, morceau)
        {
            (_textes, _titre, _morceau) = (textes, titre, morceau);
            _grille = new GrilleDesCouleurs(textes);
            _grille.CouleurTouchee += colorId => CouleurTouchee?.Invoke(colorId);
            _grille.ReessayerDemande += () => ReessayerDemande?.Invoke();
            _suite = Bouton.DAction(textes["couleurSuivant"]);
            _suite.clicked += () => SuiteDemandee?.Invoke();
            var place = new Bloc("couleur__message", _message);
            _sous = new Bloc("couleur__sous", place);
            _message.AmenerEnVue(place);

            Defilement.contentContainer.AddToClassList("couleur__colonne");
            Remplir(new Bloc("couleur__dessus"), _grille, _sous, _suite);
            RegisterCallback<GeometryChangedEvent>(_ => _grille.Dimensionner(layout.width));
            // Le message est hors du flux : sa moitié en garde la place.
            place.RegisterCallback<GeometryChangedEvent>(_ => _sous.style.minHeight = place.layout.height);
        }

        /// <summary>Le joueur a touché une couleur disponible : son <c>color_id</c>.</summary>
        public event Action<int> CouleurTouchee;

        /// <summary>« Réessayer », à la place des couleurs.</summary>
        public event Action ReessayerDemande;

        /// <summary>Le bouton de la page : « Suivant » ou « Jouer ».</summary>
        public event Action SuiteDemandee;

        /// <summary>Le message affiché, ou une chaîne vide.</summary>
        public string Message => _message.Message;

        /// <summary>Affiche un état de la page.</summary>
        /// <param name="etat">L'état de la grille.</param>
        /// <param name="prises">Les <c>color_id</c> pris.</param>
        /// <param name="choisie">Le <c>color_id</c> choisi, ou <c>null</c> : les trois tuiles de la carte sont libres.</param>
        /// <param name="messageDeLaGrille">Le message des couleurs, ou une chaîne vide : à leur place si leur lecture a
        /// échoué, sous elles sinon.</param>
        /// <param name="jouer">Vrai si le bouton dit « Jouer », faux pour « Suivant ».</param>
        /// <param name="actif">Le bouton est actif.</param>
        /// <param name="enCours">L'entrée est en cours : l'indicateur dans le bouton.</param>
        /// <param name="messageDeJouer">Le message au-dessus du bouton, ou une chaîne vide.</param>
        public void Afficher(EtatDeLaGrille etat, IReadOnlyCollection<int> prises, int? choisie, string messageDeLaGrille = "",
            bool jouer = false, bool actif = false, bool enCours = false, string messageDeJouer = "")
        {
            _morceau.ColorId = choisie;
            _grille.Afficher(etat, prises, choisie, messageDeLaGrille);
            var surJouer = messageDeJouer.Length > 0;
            var message = surJouer ? messageDeJouer : etat == EtatDeLaGrille.Erreur ? "" : messageDeLaGrille;
            _sous.EnableInClassList("couleur__sous--jouer", surJouer);
            _message.Afficher(message, message.Length > 0 ? IconeDeMessage.Avertissement : IconeDeMessage.Aucune);
            _suite.Libelle = _textes[jouer ? "jouer" : "couleurSuivant"];
            _suite.Actif = actif;
            _suite.EnCours = enCours;
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité ce que la page affiche, de haut en bas.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _titre);
            _grille.AjouterA(hierarchie);
            _message.AjouterA(hierarchie);
            _suite.AjouterA(hierarchie);
            SuivreLeDefilement(hierarchie);
        }
    }
}
