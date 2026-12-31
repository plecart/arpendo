using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le champ du pseudo (spec UX §1.9, §4.1) : clavier texte sans autocorrection,
    /// <see cref="Pseudo.LongueurMaximale"/> caractères au plus, en très grand sur un trait, l'icône de l'état au bout
    /// de la ligne. Il signale la frappe et la validation ; ce qu'il en dit lui est donné (<see cref="Afficher"/>).
    /// </summary>
    /// <remarks>
    /// <para>Le texte suit la largeur de l'écran, jamais l'échelle de police (§1.2), et rapetisse, mesuré, pour que la
    /// ligne tienne entière. Le trait garde sa place.</para>
    /// <para><see cref="TouchScreenKeyboard"/> n'a aucun réglage d'autocapitalisation (doc 6000.3, lue le
    /// 15 décembre 2026) : « sans majuscule automatique » se mesure sur le téléphone, avec le clavier
    /// <see cref="TouchScreenKeyboardType.Default"/>.</para>
    /// </remarks>
    public sealed class ChampDuPseudo : ChampDeSaisie
    {
        // Le corps du pseudo, en part de la largeur de l'écran, et la ligne qui le porte, en part du corps : ceux du
        // dessin validé (documents/audit-visuel/directions/g/style.css, .grand-nom), sous les 27 % de la spec UX §1.2.
        const float Corps = 0.24f, Interligne = 1.05f;

        // Sous la ligne : 4 dp de vide et le trait (Champs.uss).
        const float SousLaLigne = 7f;

        // Ce que le texte laisse au bout de la ligne : 3 dp au curseur, qu'UI Toolkit dessine après lui, et à l'arrondi de
        // sa mesure, puis --space-2 et l'icône de 24 dp.
        const float AuBout = 35f;

        readonly Icone _icone = new Icone();
        readonly Indicateur _indicateur = new Indicateur();
        readonly string _definitif;
        readonly TextElement _texte;
        float _corps;

        /// <summary>Le champ, vide, avec son message d'aide.</summary>
        /// <param name="textes">La table des textes.</param>
        public ChampDuPseudo(IReadOnlyDictionary<string, string> textes)
            : base(textes["pseudoTitre"], textes["pseudoAide"], TouchScreenKeyboardType.Default, new Bloc(ClasseUss + "__contour"), Pseudo.LongueurMaximale)
        {
            AddToClassList(ClasseUss + "--pseudo");
            _definitif = textes["pseudoDefinitif"];
            Saisie.Add(_icone);
            _texte = Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();
            Saisie.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());

            // Le focus rendu garde le curseur, au lieu de tout sélectionner.
            Saisie.selectAllOnFocus = false;
            Saisie.RegisterValueChangedCallback(_ => SurLaFrappe());
            Saisie.RegisterCallback<KeyDownEvent>(SurLaTouche, TrickleDown.TrickleDown);
            Saisie.RegisterCallback<NavigationSubmitEvent>(_ => Validation?.Invoke());
            Saisie.RegisterCallback<FocusOutEvent>(_ => Validation?.Invoke());
        }

        /// <summary>Le joueur a changé <see cref="Valeur"/>.</summary>
        public event Action Frappe;

        /// <summary>La touche d'action du clavier, la soumission de navigation, ou la perte du focus.</summary>
        public event Action Validation;

        /// <summary>Le texte saisi ; l'écrire ne lève pas <see cref="Frappe"/>.</summary>
        public string Valeur
        {
            get => Saisie.value;
            set
            {
                Remplacer(value);
                Ajuster();
            }
        }

        /// <summary>
        /// Vrai le temps d'une vérification : un <see cref="Indicateur"/> au bout de la ligne, à la place de l'icône.
        /// </summary>
        public bool EnCours
        {
            get => _indicateur.parent != null;
            set
            {
                if (value)
                    Saisie.Add(_indicateur);
                else
                    _indicateur.RemoveFromHierarchy();
            }
        }

        /// <summary>
        /// Affiche un état du champ. À côté de ✓, la coche suffit : « Définitif », précédé de son cadenas, prend la
        /// place du message, que le lecteur d'écran seul annonce.
        /// </summary>
        public void Afficher(string message, IconeDeMessage icone)
        {
            _icone.Montrer(icone);
            EnableInClassList(ClasseUss + "--erreur", icone == IconeDeMessage.Erreur);
            EnableInClassList(ClasseUss + "--avertissement", icone == IconeDeMessage.Avertissement);
            if (icone == IconeDeMessage.Valide)
                LigneDuMessage.Afficher(_definitif, Icone.Cadenas, ClasseUss + "__cadenas");
            else
                LigneDuMessage.Afficher(message);
        }

        /// <summary>Donne au pseudo et à sa ligne la taille qui va à la largeur de l'écran.</summary>
        public void Dimensionner(float largeurDeLEcran)
        {
            _corps = Corps * largeurDeLEcran;
            Saisie.style.height = Interligne * _corps + SousLaLigne;
            Ajuster();
        }

        /// <summary>
        /// Donne le focus à la saisie, le curseur en fin de texte : le clavier s'ouvre. Sans effet si elle l'a
        /// déjà : le curseur reste où il est.
        /// </summary>
        public void PrendreLeFocus()
        {
            if (Saisie.focusController?.focusedElement == Saisie)
                return;
            Saisie.Focus();
            CurseurEnFin();
            // Le clavier logiciel peut replacer le curseur en s'ouvrant (ChampDuCode).
            Saisie.schedule.Execute(CurseurEnFin);
        }

        // Du plus grand au premier corps où il tient : le résultat ne dépend pas de la taille précédente. La largeur
        // n'est pas tout à fait proportionnelle au corps (3 % de plus à 36 dp qu'à 86, 6000.3.30f1) : elle se remesure.
        void Ajuster()
        {
            var place = Saisie.contentRect.width - AuBout;
            if (!(place > 0f && _corps > 0f))
                return;
            float Largeur(float corps)
            {
                _texte.style.fontSize = corps;
                return _texte.MesurerSurUneLigne(Saisie.value).x;
            }

            var (corps, largeur) = (_corps, Largeur(_corps));
            while (largeur > place)
                largeur = Largeur(corps *= place / largeur);
            PreparerLeCurseur();
        }

        // Unity dessine le curseur à la hauteur du texte qu'il garde en cache, sinon à celle du dernier texte mesuré, n'importe
        // lequel (sources 6000.3, TextElement.DrawCaret et TextHandle.textInfo). Il l'y met à la prise du focus, sauf
        // avant la première mise en page, où le champ n'a pas encore sa police : c'est l'arrivée sur la page. Lire la
        // place du curseur l'y met.
        void PreparerLeCurseur() => _ = ((ITextSelection)_texte).cursorPosition;

        void SurLaFrappe()
        {
            Ajuster();
            Frappe?.Invoke();
        }

        // La touche d'action du clavier logiciel : aucun événement ne lui est dédié (doc 6000.3,
        // TextInputBaseField).
        void SurLaTouche(KeyDownEvent touche)
        {
            if (touche.keyCode == KeyCode.Return || touche.keyCode == KeyCode.KeypadEnter || touche.character == '\n')
                Validation?.Invoke();
        }

        void CurseurEnFin() => Saisie.SelectRange(Saisie.value.Length, Saisie.value.Length);
    }
}
