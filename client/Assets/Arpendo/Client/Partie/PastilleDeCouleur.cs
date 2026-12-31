using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Une pastille du choix de la couleur (spec UX §5.3) : un hexagone plein sur sa tranche ; choisie, un contour
    /// écarté et une coche ; prise, rayé, sans tranche, et sans effet au toucher. Sa cible est l'hexagone, pas le rectangle
    /// qui l'entoure (§1.4) ; la tranche et le contour en débordent.
    /// </summary>
    sealed class PastilleDeCouleur : Button
    {
        // La tranche (§1.3) et le contour (§5.3), en dp.
        const float Tranche = 4f, Contour = 3f;

        // Le reste est au dessin validé (documents/audit-visuel/directions/g/script.js, jeton et foncer) : la part de noir
        // de la tranche, le trait d'une pastille rayée en dp, et en parts de sa largeur, l'écart du contour et une rayure,
        // aussi large que le vide qui la suit.
        const float Ombre = 0.32f, Trait = 1.5f, Ecart = 6.5f / 56f, Rayure = 4f / 56f;

        // Les rayures montent vers la droite.
        static readonly Vector2 TraversDesRayures = Vector2.one.normalized;

        static readonly CustomStyleProperty<Color> CouleurDuContour = new CustomStyleProperty<Color>("--pastille-contour");

        readonly string _nom;
        readonly string _nomPrise;
        readonly Color _couleur;
        readonly Bloc _contour = new Bloc("pastille__contour");
        Color _couleurDuContour;
        bool _choisie;
        Action _annoncer;

        public PastilleDeCouleur(int colorId, IReadOnlyDictionary<string, string> textes)
        {
            ColorId = colorId;
            _nom = textes["couleur" + colorId];
            _nomPrise = _nom + ", " + textes["couleurPrise"];
            _couleur = CouleurDuJoueur.Lire(colorId);

            // Les styles du bouton par défaut d'Unity ne s'appliquent plus.
            ClearClassList();
            AddToClassList("pastille");
            var (pleine, rayee) = (new Bloc("pastille__pleine"), new Bloc("pastille__rayee"));
            pleine.generateVisualContent += contexte => DessinerPleine(contexte.painter2D);
            rayee.generateVisualContent += contexte => DessinerRayee(contexte.painter2D);
            _contour.generateVisualContent += contexte => DessinerLeContour(contexte.painter2D);
            var coche = new Icone();
            coche.Montrer(Icone.Coche, CouleurDuJoueur.EstClaire(_couleur) ? "pastille__coche--foncee" : "pastille__coche--claire");
            foreach (var dessin in new VisualElement[] { pleine, rayee, _contour, coche })
                Add(dessin);
            RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                resolu.customStyle.TryGetValue(CouleurDuContour, out var couleur);
                if (couleur == _couleurDuContour)
                    return;
                _couleurDuContour = couleur;
                _contour.MarkDirtyRepaint();
            });
        }

        public int ColorId { get; }

        // La pointe haute de l'hexagone, dans la pastille.
        Vector2 Pointe => new Vector2(layout.width / 2f, 0f);

        /// <inheritdoc/>
        public override bool ContainsPoint(Vector2 localPoint) => Hexagone.Contient(localPoint, layout.width);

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

        void DessinerPleine(Painter2D crayon)
        {
            void Remplir(float bas, Color couleur)
            {
                crayon.fillColor = couleur;
                crayon.TracerLeContour(Hexagone.Sommets(Pointe + bas * Vector2.up, layout.width));
                crayon.Fill();
            }

            Remplir(Tranche, Color.Lerp(_couleur, Color.black, Ombre));
            Remplir(0f, _couleur);
        }

        void DessinerRayee(Painter2D crayon)
        {
            (crayon.fillColor, crayon.strokeColor, crayon.lineWidth) = (_couleur, _couleur, Trait);
            var hexagone = Hexagone.Sommets(Pointe, layout.width);
            var (rayure, bout) = (Rayure * layout.width, hexagone.Max(sommet => Vector2.Dot(sommet, TraversDesRayures)));
            for (var bord = 0f; bord < bout; bord += 2f * rayure)
            {
                var bande = Hexagone.Couper(Hexagone.Couper(hexagone, -TraversDesRayures, -bord), TraversDesRayures, bord + rayure);
                if (bande.Count < 3)
                    continue;
                crayon.TracerLeContour(bande);
                crayon.Fill();
            }
            crayon.TracerLeContour(hexagone);
            crayon.Stroke();
        }

        // Il entoure aussi la tranche.
        void DessinerLeContour(Painter2D crayon)
        {
            var ecart = Ecart * layout.width;
            (crayon.strokeColor, crayon.lineWidth) = (_couleurDuContour, Contour);
            crayon.TracerLeContour(Hexagone.Sommets(Pointe + ecart * Hexagone.Hauteur * Vector2.down, layout.width + 2f * ecart, Tranche));
            crayon.Stroke();
        }
    }
}
