using System;
using Arpendo.Domaine.Compte;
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
            Add(Saisie);
            Add(_pied);

            EchelleDePolice.Suivre(Saisie.Q(className: TextField.inputUssClassName));
            AfficherLAide();
        }

        /// <summary>
        /// La saisie : sa valeur, ses événements, et <see cref="TextInputBaseField{T}.hideMobileInput"/>,
        /// la barre de saisie native au-dessus du clavier, réglable de l'extérieur.
        /// </summary>
        public TextField Saisie { get; }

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

        /// <summary>Affiche le message d'aide sous la saisie.</summary>
        protected void AfficherLAide() => AfficherLeMessage(_aide);

        /// <summary>
        /// Remplace le message sous la saisie et son icône. Le message prend la couleur de ✓ et de ✕ ; à côté
        /// de ⚠, il garde la sienne. Le contour de la saisie prend celle de ✕.
        /// </summary>
        public void AfficherLeMessage(string texte, IconeDuChoix icone = IconeDuChoix.Aucune)
        {
            _message.text = texte;
            EnableInClassList(ClasseUss + "--erreur", icone == IconeDuChoix.Erreur);
            _message.EnableInClassList(ClasseUss + "__message--valide", icone == IconeDuChoix.Valide);
            _message.EnableInClassList(ClasseUss + "__message--erreur", icone == IconeDuChoix.Erreur);
            var (glyphe, couleur) = Dessin(icone);
            _icone.Montrer(glyphe, couleur);
        }

        static (string Glyphe, string Couleur) Dessin(IconeDuChoix icone) => icone switch
        {
            IconeDuChoix.Aucune => (null, null),
            IconeDuChoix.Valide => (Icone.Valide, ClasseUss + "__icone--valide"),
            IconeDuChoix.Erreur => (Icone.Invalide, ClasseUss + "__icone--erreur"),
            IconeDuChoix.Avertissement => (Icone.Avertissement, ClasseUss + "__icone--avertissement"),
            _ => throw new ArgumentOutOfRangeException(nameof(icone), icone, null),
        };
    }
}
