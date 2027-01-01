using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le curseur à huit crans de la durée d'une partie (spec UX §5.1) : la durée choisie en clair, au
    /// bout de la ligne du titre « Créer ta partie », puis le rail et ses crans. Il affiche la durée qu'on lui
    /// donne et n'en change pas de lui-même.
    /// </summary>
    /// <remarks>
    /// Toute la ligne du rail se saisit : l'appui saute au cran le plus proche, puis le doigt en change sans
    /// jamais s'arrêter entre deux. Au clavier, les flèches ; au lecteur d'écran, incrémenter et décrémenter.
    /// </remarks>
    public sealed class CurseurDeDuree : VisualElement
    {
        static readonly List<DureeDePartie> Durees = DureeDePartie.Toutes.ToList();

        readonly IReadOnlyDictionary<string, string> _textes;
        readonly Texte _titre;
        readonly Texte _valeur = new Texte(Texte.Titre);
        readonly VisualElement _ligne = new VisualElement { focusable = true };
        readonly VisualElement _rail;
        readonly VisualElement _parcouru = new Bloc("curseur__parcouru");
        // Deux pointes, tournées d'un quart de tour, font un hexagone pointe en haut : la poignée, sur son liseré.
        readonly VisualElement _poignee = new Bloc("curseur__poignee", new Pointe("curseur__lisere"), new Pointe("curseur__hexagone"));
        readonly VisualElement[] _crans = Durees.Select(_ => new Bloc("curseur__cran")).ToArray();
        DureeDePartie _duree;
        Action _annoncer;

        /// <summary>Le curseur, sur <see cref="DureeDePartie.Preselection"/>.</summary>
        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public CurseurDeDuree(IReadOnlyDictionary<string, string> textes)
        {
            _textes = textes;
            _titre = new Texte(Texte.Intertitre, textes["creerTitre"]);
            _valeur.AddToClassList("curseur__valeur");
            Add(new Bloc("curseur__entete", _titre, _valeur));

            _rail = new Bloc("curseur__rail", _parcouru);
            foreach (var element in _crans.Append(_poignee))
                _rail.Add(element);
            for (var rang = 0; rang < _crans.Length; rang++)
                _crans[rang].style.left = Place(rang);
            _ligne.AddToClassList("curseur__ligne");
            _ligne.Add(new Bloc("curseur__piste"));
            _ligne.Add(_rail);
            Add(_ligne);

            _ligne.RegisterCallback<PointerDownEvent>(Prendre);
            _ligne.RegisterCallback<PointerMoveEvent>(Suivre);
            _ligne.RegisterCallback<PointerUpEvent>(geste => _ligne.ReleasePointer(geste.pointerId));
            _ligne.RegisterCallback<NavigationMoveEvent>(SurLaFleche);
            Duree = DureeDePartie.Preselection;
        }

        /// <summary>Le joueur a choisi une autre durée que <see cref="Duree"/>.</summary>
        public event Action<DureeDePartie> DureeChoisie;

        /// <summary>La durée affichée.</summary>
        public DureeDePartie Duree
        {
            get => _duree;
            set
            {
                _duree = value;
                var choisi = Durees.IndexOf(value);
                for (var rang = 0; rang < _crans.Length; rang++)
                    _crans[rang].EnableInClassList("curseur__cran--parcouru", rang < choisi);
                _poignee.style.left = Place(choisi);
                _parcouru.style.right = Place(Durees.Count - 1 - choisi);
                _valeur.text = _textes["duree" + value.Secondes];
                _annoncer?.Invoke();
            }
        }

        /// <summary>Le cran le plus proche d'une abscisse, les extrémités au-delà du rail. Fonction pure.</summary>
        /// <param name="abscisse">Comptée du premier cran.</param>
        /// <param name="longueur">Du premier au dernier cran, au-dessus de 0, dans la même unité.</param>
        /// <param name="crans">Leur nombre, au moins deux, à intervalles égaux.</param>
        /// <returns>Son rang, à partir de 0.</returns>
        public static int CranLePlusProche(float abscisse, float longueur, int crans) =>
            Mathf.RoundToInt(Mathf.Clamp01(abscisse / longueur) * (crans - 1));

        /// <summary>
        /// Ajoute à la hiérarchie d'accessibilité de l'écran le titre, puis le curseur : un seul nœud, son nom et la
        /// durée en toutes lettres.
        /// </summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeTexte(hierarchie, _titre);
            var noeud = Accessibilite.Ajouter(hierarchie, _ligne, AccessibilityRole.Slider, () => _textes["dureeTitre"]);
            noeud.incremented += () => Avancer(1);
            noeud.decremented += () => Avancer(-1);
            void Annoncer() => noeud.value = _textes["dureeParlee" + _duree.Secondes];
            _annoncer += Annoncer;
            Annoncer();
        }

        static Length Place(int rang) => Length.Percent(100f * rang / (Durees.Count - 1));

        void Prendre(PointerDownEvent appui)
        {
            _ligne.CapturePointer(appui.pointerId);
            ChoisirSous(appui);
        }

        void Suivre(PointerMoveEvent geste)
        {
            if (!_ligne.HasPointerCapture(geste.pointerId))
                return;
            ChoisirSous(geste);
            // Un ScrollView suit aussi le doigt capturé par l'un de ses éléments, sur cet élément même, et le lui
            // reprend au premier écart vertical (sources d'Unity 6000.3, ScrollView.OnPointerCapture et
            // OnPointerMove).
            geste.StopImmediatePropagation();
        }

        void ChoisirSous(IPointerEvent geste)
        {
            var rail = _rail.worldBound;
            Choisir(CranLePlusProche(geste.position.x - rail.x, rail.width, Durees.Count));
        }

        void SurLaFleche(NavigationMoveEvent fleche)
        {
            if (fleche.direction != NavigationMoveEvent.Direction.Left && fleche.direction != NavigationMoveEvent.Direction.Right)
                return;
            Avancer(fleche.direction == NavigationMoveEvent.Direction.Right ? 1 : -1);
            // Le panneau enverrait sinon le focus à un voisin.
            focusController.IgnoreEvent(fleche);
        }

        void Avancer(int pas) => Choisir(Mathf.Clamp(Durees.IndexOf(_duree) + pas, 0, Durees.Count - 1));

        void Choisir(int cran)
        {
            if (Durees[cran] != _duree)
                DureeChoisie?.Invoke(Durees[cran]);
        }
    }
}
