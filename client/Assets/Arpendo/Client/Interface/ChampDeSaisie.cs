using System;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un champ de saisie des écrans : la saisie, réglée pour le clavier logiciel, et sous elle une
    /// ligne qui porte le message, son icône devant lui s'il en a une. Ses styles sont les classes de
    /// <c>Champs.uss</c> ; ses textes suivent l'échelle de police du système
    /// (<see cref="EchelleDePolice"/>).
    /// </summary>
    public abstract class ChampDeSaisie : VisualElement
    {
        /// <summary>La classe USS du champ.</summary>
        public const string ClasseUss = "champ";

        /// <summary>La valeur de <see cref="TextInputBaseField{T}.maxLength"/> qui ne borne rien.</summary>
        public const int SansLimite = -1;

        readonly Icone _icone = new Icone();
        readonly Texte _message = new Texte(Texte.Corps);
        readonly Indicateur _indicateur = new Indicateur();
        readonly VisualElement _pied;
        readonly string _libelle;
        readonly string _aide;

        /// <param name="libelle">Le titre du champ, que le lecteur d'écran annonce.</param>
        /// <param name="aide">
        /// Le message d'aide : affiché sous la saisie à la construction, et ajouté par le lecteur
        /// d'écran en indication.
        /// </param>
        /// <param name="clavier">Le clavier logiciel du champ.</param>
        /// <param name="longueurMaximale">
        /// Le nombre maximal de caractères de la saisie brute, ou <see cref="SansLimite"/> : un champ
        /// qui filtre ce qu'on y tape ne se borne pas avant son filtre, qui couperait un collage.
        /// </param>
        protected ChampDeSaisie(string libelle, string aide, TouchScreenKeyboardType clavier, int longueurMaximale = SansLimite)
        {
            _libelle = libelle;
            _aide = aide;
            AddToClassList(ClasseUss);

            // hideMobileInput vrai : la valeur retenue au banc, les sept seuils tenus (issue #158,
            // décision 7 ; mesure du 18 décembre 2026, PR #181).
            Saisie = new TextField { keyboardType = clavier, autoCorrection = false, maxLength = longueurMaximale, hideMobileInput = true };
            Saisie.AddToClassList(ClasseUss + "__saisie");
            Saisie.Add(new Bloc(ClasseUss + "__contour"));
            _message.AddToClassList(ClasseUss + "__message");
            _message.CentrerSurLaPremiereLigne(_icone);
            _pied = new Bloc(ClasseUss + "__pied", _icone, _message);
            // Un message vide garde sa ligne : ce qui est dessous ne bouge pas à la frappe.
            _message.RegisterCallback<GeometryChangedEvent>(_ => _pied.style.minHeight = _message.HauteurDeLigne);
            Add(Saisie);
            Add(_pied);

            EchelleDePolice.Suivre(Saisie.Q(className: TextField.inputUssClassName));
            EcrireAuClavier = saisie =>
            {
                if (Saisie.touchScreenKeyboard is TouchScreenKeyboard ouvert)
                    ouvert.text = saisie;
            };
            AfficherLeMessage(aide);
        }

        /// <summary>
        /// La saisie : sa valeur, ses événements et son focus.
        /// </summary>
        public TextField Saisie { get; }

        /// <summary>Remplace le texte du clavier logiciel, s'il est ouvert ; un test, qui n'en a pas, met le sien.</summary>
        public Action<string> EcrireAuClavier { get; set; }

        /// <summary>Le message affiché sous la saisie.</summary>
        public string Message => _message.text;

        /// <summary>
        /// Vrai le temps d'une vérification : un <see cref="Indicateur"/> au bord droit de la saisie, dans une
        /// place qui lui est toujours gardée.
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
        /// Ôte le focus à la saisie : le clavier se ferme. À appeler avant de retirer le champ de son panneau,
        /// qui ne le prévient pas qu'il le perd (sources d'Unity 6000.3, FocusController.IsLocalElement) : le
        /// clavier resterait ouvert sur l'écran suivant.
        /// </summary>
        public void FermerLeClavier() => Saisie.Blur();

        /// <summary>
        /// Remplace la saisie par un texte que l'application décide, sans lever de changement. Le clavier logiciel
        /// le reçoit aussi : ouvert, il remet son propre texte dans la saisie toutes les 100 ms (sources d'Unity
        /// 6000.3, TouchScreenTextEditorEventHandler.DoPollTouchScreenKeyboard).
        /// </summary>
        protected void Remplacer(string saisie)
        {
            Saisie.SetValueWithoutNotify(saisie);
            EcrireAuClavier(saisie);
        }

        /// <summary>Ajoute à droite du message un texte d'une ligne, centré sur sa première ligne.</summary>
        protected void AjouterAuPied(Texte texte)
        {
            _pied.Add(texte);
            _message.CentrerSurLaPremiereLigne(texte);
        }

        /// <summary>
        /// Ajoute à la hiérarchie d'accessibilité de l'écran la saisie
        /// (<see cref="Accessibilite.AjouterLeChamp"/>), puis ce qui est affiché sous elle.
        /// </summary>
        public virtual void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Accessibilite.AjouterLeChamp(hierarchie, Saisie, _libelle, _aide);
            Accessibilite.AjouterLeTexte(hierarchie, _message);
        }

        /// <summary>
        /// Remplace le message sous la saisie et son icône. Le message prend la couleur de ✓ et de ✕ ; à côté
        /// de ⚠, il garde la sienne. Le contour de la saisie prend celle de ✕.
        /// </summary>
        public void AfficherLeMessage(string texte, IconeDeMessage icone = IconeDeMessage.Aucune)
        {
            _message.text = texte;
            EnableInClassList(ClasseUss + "--erreur", icone == IconeDeMessage.Erreur);
            _message.EnableInClassList(ClasseUss + "__message--valide", icone == IconeDeMessage.Valide);
            _message.EnableInClassList(ClasseUss + "__message--erreur", icone == IconeDeMessage.Erreur);
            var (glyphe, couleur) = Dessin(icone);
            _icone.Montrer(glyphe, couleur);
        }

        static (string Glyphe, string Couleur) Dessin(IconeDeMessage icone) => icone switch
        {
            IconeDeMessage.Aucune => (null, null),
            IconeDeMessage.Valide => (Icone.Valide, ClasseUss + "__icone--valide"),
            IconeDeMessage.Erreur => (Icone.Invalide, ClasseUss + "__icone--erreur"),
            IconeDeMessage.Avertissement => (Icone.Avertissement, ClasseUss + "__icone--avertissement"),
            _ => throw new ArgumentOutOfRangeException(nameof(icone), icone, null),
        };
    }
}
