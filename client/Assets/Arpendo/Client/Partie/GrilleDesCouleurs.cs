using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// La grille des dix couleurs (spec UX §5.3), et le message sous elle. À sa place, l'indicateur de leur
    /// lecture, ou l'échec de celle-ci et « Réessayer ». Elle affiche l'état qu'on lui donne et n'en change
    /// pas d'elle-même.
    /// </summary>
    public sealed class GrilleDesCouleurs : VisualElement
    {
        // L'attente subie (spec UX §13.2) : les dernières couleurs connues restent affichées d'ici là.
        const int DelaiDeLIndicateurMs = 600;

        readonly PastilleDeCouleur[] _pastilles;
        readonly Texte _texteDeLEchec = new Texte(Texte.Corps);
        readonly Bouton _reessayer;
        readonly Texte _message = new Texte(Texte.Corps);

        // Ce que porte le cadre, un seul affiché à la fois.
        readonly VisualElement _grille;
        readonly VisualElement _indicateur = new Indicateur();
        readonly VisualElement _echec;
        EtatDeLaGrille _etat;
        IVisualElementScheduledItem _attente;

        /// <summary>La grille, toutes les couleurs disponibles, aucune choisie.</summary>
        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public GrilleDesCouleurs(IReadOnlyDictionary<string, string> textes)
        {
            _pastilles = Enumerable.Range(1, PaletteDesJoueurs.Hexadecimales.Count).Select(colorId => new PastilleDeCouleur(colorId, textes)).ToArray();
            foreach (var pastille in _pastilles)
                pastille.clicked += () => CouleurTouchee?.Invoke(pastille.ColorId);
            _reessayer = Bouton.Secondaire(textes["attenteActionReessayer"]);
            _reessayer.clicked += () => ReessayerDemande?.Invoke();
            _message.AddToClassList("couleurs__message");
            // À l'image suivante : le défilement n'a pas encore mesuré ce qui dépasse.
            _message.RegisterCallback<GeometryChangedEvent>(_ => schedule.Execute(MettreLeMessageEnVue));
            _grille = new Bloc("couleurs__grille", _pastilles);
            _echec = new Bloc("couleurs__echec", _texteDeLEchec, _reessayer);
            Add(new Bloc("couleurs__cadre", _grille, _indicateur, _echec));
            Add(_message);
            Afficher(EtatDeLaGrille.Prete, Array.Empty<int>(), null, "");
        }

        /// <summary>Le joueur a touché une couleur disponible : son <c>color_id</c>.</summary>
        public event Action<int> CouleurTouchee;

        /// <summary>Le joueur a touché « Réessayer ».</summary>
        public event Action ReessayerDemande;

        /// <summary>Affiche un état de la grille.</summary>
        /// <param name="etat">En lecture, l'indicateur ne remplace les couleurs qu'après 600 ms, sauf après un
        /// échec : le joueur vient de toucher « Réessayer ».</param>
        /// <param name="prises">Les <c>color_id</c> pris.</param>
        /// <param name="choisie">Le <c>color_id</c> choisi, ou <c>null</c>.</param>
        /// <param name="message">En échec, son texte ; sinon, celui sous la grille, ou une chaîne vide.</param>
        public void Afficher(EtatDeLaGrille etat, IReadOnlyCollection<int> prises, int? choisie, string message)
        {
            foreach (var pastille in _pastilles)
                pastille.Afficher(prises.Contains(pastille.ColorId), pastille.ColorId == choisie);
            var enEchec = etat == EtatDeLaGrille.Erreur;
            if (enEchec)
                _texteDeLEchec.text = message;
            _message.text = enEchec ? "" : message;
            _message.style.display = _message.text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            Passer(etat);
        }

        /// <summary>
        /// Ajoute à la hiérarchie d'accessibilité de l'écran les couleurs, puis ce qui les remplace, puis le
        /// message.
        /// </summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var pastille in _pastilles)
                pastille.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _texteDeLEchec);
            _reessayer.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _message);
        }

        void Passer(EtatDeLaGrille etat)
        {
            var precedent = _etat;
            _etat = etat;
            if (etat != EtatDeLaGrille.Lecture)
            {
                _attente?.Pause();
                _attente = null;
                Montrer(etat == EtatDeLaGrille.Erreur ? _echec : _grille);
            }
            else if (precedent == EtatDeLaGrille.Erreur)
                Montrer(_indicateur);
            else if (precedent == EtatDeLaGrille.Prete)
                (_attente = schedule.Execute(() => Montrer(_indicateur))).ExecuteLater(DelaiDeLIndicateurMs);
        }

        // Une feuille pleine le cacherait sous son action.
        void MettreLeMessageEnVue()
        {
            if (_message.text.Length > 0)
                GetFirstAncestorOfType<ScrollView>()?.ScrollTo(_message);
        }

        void Montrer(VisualElement contenu)
        {
            foreach (var element in new[] { _grille, _indicateur, _echec })
                element.style.display = element == contenu ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
