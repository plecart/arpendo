using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un bouton de l'interface, son libellé en <c>type-body</c> gras à l'échelle de police du système et son
    /// retour d'appui <c>motion-press</c> (spec UX §1.4, §1.6, §1.9). Un appui lève <see cref="Button.clicked"/>.
    /// La cible tactile d'un bouton en pointe est son rectangle ; celle d'un bouton de la carte, son hexagone.
    /// </summary>
    public sealed class Bouton : Button
    {
        readonly Texte _libelle;
        readonly Polygone _surface;
        Action _annoncer;
        Indicateur _indicateur;
        bool _actif = true;

        Bouton(string libelle, string aspect, string style = Interface.Texte.CorpsGras, Func<string, Polygone> surface = null)
        {
            // Les styles du bouton par défaut d'Unity ne s'appliquent plus.
            ClearClassList();
            AddToClassList("bouton");
            AddToClassList(aspect);
            // Sans elle, l'échelle de l'appui fait redessiner ce que le bouton porte.
            usageHints = UsageHints.DynamicTransform;
            if (surface != null)
            {
                Add(_surface = surface("bouton__fond"));
                Add(surface("bouton__couche"));
            }
            else
                Add(new Bloc("bouton__couche"));
            // Un élément qui a un enfant ne mesure plus son propre texte : le libellé en est un aussi.
            _libelle = new Texte(style, libelle);
            _libelle.AddToClassList("bouton__libelle");
            Add(_libelle);
        }

        /// <summary>Le libellé affiché ; d'un bouton à icône seule, ce que lit le lecteur d'écran.</summary>
        public string Libelle
        {
            get => _libelle.text;
            set => _libelle.text = value;
        }

        /// <summary>La largeur sous laquelle un mot de son libellé se couperait, dans un panneau.</summary>
        public float LargeurMinimale => _libelle.LargeurDuPlusLongMot + Rembourrage;

        /// <summary>La largeur où son libellé tient sur une ligne, dans un panneau.</summary>
        public float LargeurDUneLigne => _libelle.LargeurDe(Libelle) + Rembourrage;

        float Rembourrage => resolvedStyle.paddingLeft + resolvedStyle.paddingRight;

        /// <summary>Vrai si le bouton se touche ; désactivé, il reste affiché, en retrait.</summary>
        public bool Actif
        {
            get => enabledSelf;
            set
            {
                _actif = value;
                Appliquer();
            }
        }

        /// <summary>
        /// Vrai le temps de l'action que l'appui a lancée : un <see cref="Indicateur"/> remplace le libellé
        /// (spec UX §13.2) et le bouton ne se touche plus, quel que soit <see cref="Actif"/>, sans
        /// prendre l'aspect désactivé. Ses dimensions ne changent pas, et le lecteur d'écran lit toujours
        /// son libellé.
        /// </summary>
        public bool EnCours
        {
            get => _indicateur != null;
            set
            {
                if (value == EnCours)
                    return;
                EnableInClassList("bouton--en-cours", value);
                if (value)
                    Add(_indicateur = new Indicateur());
                else
                {
                    _indicateur.RemoveFromHierarchy();
                    _indicateur = null;
                }
                Appliquer();
            }
        }

        /// <summary>Le bouton de l'action principale, en pointe : 58 ou 64 dp de haut, sur l'accent.</summary>
        public static Bouton DAction(string libelle) => new Bouton(libelle, "bouton--action", surface: EnPointe);

        /// <summary>L'action secondaire, en pointe, sans fond : 48 dp de haut, son contour et son libellé en accent.</summary>
        public static Bouton Secondaire(string libelle) => new Bouton(libelle, "bouton--secondaire", surface: EnPointe);

        /// <summary>Un bouton texte, sans fond : 48 dp au moins de côté.</summary>
        public static Bouton Texte(string libelle) => new Bouton(libelle, "bouton--texte");

        /// <summary>Un lien discret : un bouton texte en petit.</summary>
        /// <param name="libelle">Son libellé.</param>
        /// <param name="style">Le style de son libellé, celui d'un <see cref="Interface.Texte"/>.</param>
        public static Bouton Lien(string libelle, string style = Interface.Texte.Legende)
        {
            var lien = new Bouton(libelle, "bouton--texte", style);
            lien.AddToClassList("bouton--lien");
            return lien;
        }

        /// <summary>Une ligne d'une liste (spec UX §8), touchée en entier : 56 ou 62 dp de haut, sur toute la
        /// largeur.</summary>
        /// <param name="libelle">Son libellé.</param>
        /// <param name="glyphe">L'un des glyphes d'<see cref="Icone"/>, devant lui, ou <c>null</c>.</param>
        /// <param name="glypheDeFin">Celui du bout de la ligne, ou <c>null</c>.</param>
        /// <param name="style">Le style de son libellé, celui d'un <see cref="Interface.Texte"/>.</param>
        public static Bouton Ligne(string libelle, string glyphe = null, string glypheDeFin = null, string style = Interface.Texte.Corps)
        {
            var bouton = new Bouton(libelle, "bouton--ligne", style);
            var ligne = new Bloc("bouton__ligne");
            void Ajouter(string dessin, string classe)
            {
                if (dessin == null)
                    return;
                var icone = new Icone();
                icone.Montrer(dessin, classe);
                bouton._libelle.CentrerSurLaPremiereLigne(icone);
                ligne.Add(icone);
            }

            Ajouter(glyphe, "bouton__glyphe");
            ligne.Add(bouton._libelle);
            Ajouter(glypheDeFin, "bouton__glyphe-de-fin");
            bouton.Add(ligne);
            return bouton;
        }

        /// <summary>Le bouton de connexion aux règles de marque de Google (<c>Connexion.uss</c>) : 58 dp de haut.</summary>
        public static Bouton Google(string libelle)
        {
            var bouton = new Bouton(libelle, "bouton--google", Interface.Texte.Corps);
            bouton.Insert(bouton.IndexOf(bouton._libelle), new Bloc("bouton__logo"));
            return bouton;
        }

        /// <summary>
        /// Un bouton posé sur la carte, hexagonal, à icône seule (<c>Recentrer.uss</c>) : son libellé ne se lit
        /// qu'au lecteur d'écran.
        /// </summary>
        /// <param name="glyphe">L'un des glyphes d'<see cref="Icone"/>.</param>
        /// <param name="libelle">Son nom.</param>
        public static Bouton Flottant(string glyphe, string libelle) => AIconeSeule(glyphe, libelle, "bouton--flottant", classe => new SurfaceHexagonale(classe));

        /// <summary>
        /// L'action que le titre au-dessus nomme déjà (spec UX §1.8, §1.9), une flèche en pointe sur l'accent :
        /// 84 × 60 ou 90 × 66 dp.
        /// </summary>
        /// <param name="libelle">Son nom, que seul le lecteur d'écran lit.</param>
        public static Bouton Fleche(string libelle) => AIconeSeule(Icone.Fleche, libelle, "bouton--fleche", EnPointe);

        /// <summary>Un geste de convention (spec UX §1.8), une icône sans fond : 48 dp de côté.</summary>
        /// <param name="glyphe">L'un des glyphes d'<see cref="Icone"/>.</param>
        /// <param name="libelle">Son nom, que seul le lecteur d'écran lit.</param>
        public static Bouton AIcone(string glyphe, string libelle) => AIconeSeule(glyphe, libelle, "bouton--icone");

        /// <inheritdoc/>
        public override bool ContainsPoint(Vector2 localPoint) => _surface?.ContainsPoint(localPoint) ?? base.ContainsPoint(localPoint);

        /// <summary>
        /// Appuie le bouton sans le toucher, ce que fait le lecteur d'écran.
        /// </summary>
        /// <returns>Faux si le bouton était désactivé, et rien ne s'est passé.</returns>
        public bool Appuyer() => Accessibilite.Appuyer(this);

        /// <summary>
        /// Ajoute le nœud du bouton à la hiérarchie d'accessibilité de l'écran qui le porte ; dans chaque
        /// hiérarchie, il suit le libellé et <see cref="Actif"/>.
        /// </summary>
        public AccessibilityNode AjouterA(AccessibilityHierarchy hierarchie)
        {
            var noeud = Accessibilite.AjouterLeBouton(hierarchie, this, _libelle);
            void Annoncer() => noeud.state = Actif ? AccessibilityState.None : AccessibilityState.Disabled;
            _annoncer += Annoncer;
            Annoncer();
            return noeud;
        }

        static Bouton AIconeSeule(string glyphe, string libelle, string aspect, Func<string, Polygone> surface = null)
        {
            var bouton = new Bouton(libelle, aspect, surface: surface);
            bouton.AddToClassList("bouton--icone-seule");
            var icone = new Icone();
            icone.Montrer(glyphe, "bouton__icone");
            bouton.Add(icone);
            return bouton;
        }

        static Polygone EnPointe(string classe) => new Pointe(classe);

        void Appliquer()
        {
            SetEnabled(_actif && !EnCours);
            _annoncer?.Invoke();
        }
    }
}
