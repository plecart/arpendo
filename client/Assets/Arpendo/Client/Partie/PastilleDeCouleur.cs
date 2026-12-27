using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Une pastille du choix de la couleur (spec UX §5.3) : un disque de 56 dp ; choisie, un contour épais
    /// et une coche ; prise, estompée, barrée, et sans effet au toucher.
    /// </summary>
    sealed class PastilleDeCouleur : Button
    {
        readonly string _nom;
        readonly string _nomPrise;
        bool _choisie;
        Action _annoncer;

        /// <param name="colorId">Le <c>color_id</c>.</param>
        /// <param name="textes">La table des textes.</param>
        public PastilleDeCouleur(int colorId, IReadOnlyDictionary<string, string> textes)
        {
            ColorId = colorId;
            _nom = textes["couleur" + colorId];
            _nomPrise = _nom + ", " + textes["couleurPrise"];
            var couleur = CouleurDuJoueur.Lire(colorId);

            // Les styles du bouton par défaut d'Unity ne s'appliquent plus.
            ClearClassList();
            AddToClassList("pastille");
            var disque = new Bloc("pastille__disque");
            disque.style.backgroundColor = couleur;
            Add(disque);
            Add(new Bloc("pastille__contour"));
            Add(new Bloc("pastille__barre"));
            var coche = new Icone();
            coche.Montrer(Icone.Coche, CouleurDuJoueur.EstClaire(couleur) ? "pastille__coche--foncee" : "pastille__coche--claire");
            Add(coche);
        }

        /// <summary>Le <c>color_id</c>.</summary>
        public int ColorId { get; }

        /// <summary>Montre l'état de la couleur.</summary>
        /// <param name="prise">Un autre joueur l'a.</param>
        /// <param name="choisie">Le joueur l'a choisie.</param>
        public void Afficher(bool prise, bool choisie)
        {
            _choisie = choisie;
            SetEnabled(!prise);
            EnableInClassList("pastille--prise", prise);
            EnableInClassList("pastille--choisie", choisie);
            _annoncer?.Invoke();
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité de l'écran le nom de la couleur et son état.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            string Libelle() => enabledSelf ? _nom : _nomPrise;
            var noeud = Accessibilite.Ajouter(hierarchie, this, AccessibilityRole.Button, Libelle);
            noeud.invoked += () => Accessibilite.Appuyer(this);
            void Annoncer()
            {
                noeud.label = Libelle();
                noeud.state = !enabledSelf ? AccessibilityState.Disabled : _choisie ? AccessibilityState.Selected : AccessibilityState.None;
            }

            _annoncer += Annoncer;
            Annoncer();
        }
    }
}
