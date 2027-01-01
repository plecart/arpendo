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
    /// Les dix couleurs (spec UX §5.3), en quinconce, cinq et cinq. À leur place, l'indicateur de leur lecture, ou
    /// l'échec de celle-ci et « Réessayer ». Elle affiche l'état qu'on lui donne et n'en change pas d'elle-même.
    /// </summary>
    public sealed class GrilleDesCouleurs : VisualElement
    {
        // L'attente subie (spec UX §13.2) : les dernières couleurs connues restent affichées d'ici là.
        const int DelaiDeLIndicateurMs = 600;

        const int ParRangee = 5;

        readonly PastilleDeCouleur[] _pastilles;
        readonly LigneDeMessage _messageDeLEchec = new LigneDeMessage(Texte.Corps);
        readonly Bouton _reessayer;

        // Ce qu'elle porte, un seul à la fois.
        readonly VisualElement _grille;
        readonly VisualElement _indicateur = new Indicateur();
        readonly VisualElement _echec;
        readonly Action _ignorerUnDoubleAppui;
        EtatDeLaGrille _etat;
        IVisualElementScheduledItem _attente;

        /// <summary>La grille, toutes les couleurs disponibles, aucune choisie.</summary>
        /// <param name="textes">La table des textes (<see cref="Textes"/>).</param>
        public GrilleDesCouleurs(IReadOnlyDictionary<string, string> textes)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("couleurs");
            _pastilles = Enumerable.Range(1, PaletteDesJoueurs.Hexadecimales.Count).Select(colorId => new PastilleDeCouleur(colorId, textes)).ToArray();
            foreach (var pastille in _pastilles)
                pastille.clicked += () => CouleurTouchee?.Invoke(pastille.ColorId);
            _reessayer = Bouton.Secondaire(textes["attenteActionReessayer"]);
            _reessayer.clicked += () => ReessayerDemande?.Invoke();
            _grille = new Bloc("couleurs__grille", _pastilles);
            _echec = new Bloc("couleurs__echec", _messageDeLEchec, _reessayer);
            foreach (var contenu in new[] { _grille, _indicateur, _echec })
                Add(contenu);
            _ignorerUnDoubleAppui = DoubleAppui.Ignorer(this);
            Afficher(EtatDeLaGrille.Prete, Array.Empty<int>(), null, "");
        }

        /// <summary>Le joueur a touché une couleur disponible : son <c>color_id</c>.</summary>
        public event Action<int> CouleurTouchee;

        /// <summary>Le joueur a touché « Réessayer ».</summary>
        public event Action ReessayerDemande;

        /// <summary>
        /// La place de chaque hexagone, dans l'ordre des <c>color_id</c>, comptée du coin haut gauche de la grille : 12,9 % de
        /// l'écran de large, 48 dp au moins et 62 au plus, à 8 dp les uns des autres à 360 dp, 12 à 480. Fonction pure.
        /// </summary>
        /// <param name="ecran">La largeur de l'écran.</param>
        public static Rect[] Places(float ecran)
        {
            var largeur = Mathf.Clamp(0.129f * ecran, 48f, 62f);
            var pas = largeur + Mathf.Lerp(8f, 12f, Mathf.InverseLerp(360f, 480f, ecran));
            // Deux hexagones voisins ont le même écart sur les trois axes du quinconce.
            Vector2 Place(int rang) => new Vector2(pas * (rang % ParRangee + rang / ParRangee / 2f), rang / ParRangee * pas * Mathf.Sqrt(3f) / 2f);
            return Enumerable.Range(0, PaletteDesJoueurs.Hexadecimales.Count).Select(rang => new Rect(Place(rang), new Vector2(largeur, largeur * Hexagone.Hauteur))).ToArray();
        }

        /// <summary>Donne aux hexagones la taille qui va à la largeur de l'écran.</summary>
        public void Dimensionner(float largeurDeLEcran)
        {
            var places = Places(largeurDeLEcran);
            foreach (var (pastille, place) in _pastilles.Zip(places, (pastille, place) => (pastille, place)))
                (pastille.style.left, pastille.style.top, pastille.style.width, pastille.style.height) = (place.x, place.y, place.width, place.height);
            (_grille.style.width, _grille.style.height) = (places[^1].xMax, places[^1].yMax);
            // Ce qui remplace les couleurs garde leur place.
            style.minHeight = places[^1].yMax;
        }

        /// <summary>Affiche un état de la grille.</summary>
        /// <param name="etat">En lecture, l'indicateur ne remplace les couleurs qu'après 600 ms, sauf après un
        /// échec : le joueur vient de toucher « Réessayer ».</param>
        /// <param name="prises">Les <c>color_id</c> pris.</param>
        /// <param name="choisie">Le <c>color_id</c> choisi, ou <c>null</c>.</param>
        /// <param name="messageDeLEchec">Le texte de l'échec ; il ne paraît pas dans les autres états.</param>
        public void Afficher(EtatDeLaGrille etat, IReadOnlyCollection<int> prises, int? choisie, string messageDeLEchec)
        {
            foreach (var pastille in _pastilles)
                pastille.Afficher(prises.Contains(pastille.ColorId), pastille.ColorId == choisie);
            if (etat == EtatDeLaGrille.Erreur)
                _messageDeLEchec.Afficher(messageDeLEchec, IconeDeMessage.Avertissement);
            Passer(etat);
        }

        /// <summary>
        /// Ajoute à la hiérarchie d'accessibilité de l'écran les couleurs, puis ce qui les remplace.
        /// </summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            foreach (var pastille in _pastilles)
                pastille.AjouterA(hierarchie);
            _messageDeLEchec.AjouterA(hierarchie);
            _reessayer.AjouterA(hierarchie);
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

        // « Réessayer » et les couleurs sont à la même place.
        void Montrer(VisualElement contenu)
        {
            if (contenu.style.display == DisplayStyle.Flex)
                return;
            _ignorerUnDoubleAppui();
            foreach (var element in Children())
                element.style.display = element == contenu ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
