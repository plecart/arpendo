using System;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un champ de saisie des écrans : la saisie, réglée pour le clavier logiciel, et sous elle son message. Ses
    /// styles sont les classes de <c>Champs.uss</c>. La taille du texte saisi et ce que l'état change sont à chaque champ.
    /// </summary>
    public abstract class ChampDeSaisie : VisualElement
    {
        /// <summary>La classe USS du champ.</summary>
        public const string ClasseUss = "champ";

        /// <summary>La valeur de <see cref="TextInputBaseField{T}.maxLength"/> qui ne borne rien.</summary>
        public const int SansLimite = -1;

        readonly string _libelle;
        readonly string _aide;
        Action _suivreLaSaisie;

        /// <param name="libelle">Le titre du champ, que le lecteur d'écran annonce.</param>
        /// <param name="aide">Le message d'aide, que le lecteur d'écran ajoute en indication.</param>
        /// <param name="clavier">Le clavier logiciel du champ.</param>
        /// <param name="contour">Le dessin derrière la saisie, de la classe <c>champ__contour</c> : son trait, et son fond s'il en a un.</param>
        /// <param name="longueurMaximale">
        /// Le nombre maximal de caractères de la saisie brute, ou <see cref="SansLimite"/> : un champ
        /// qui filtre ce qu'on y tape ne se borne pas avant son filtre, qui couperait un collage.
        /// </param>
        protected ChampDeSaisie(string libelle, string aide, TouchScreenKeyboardType clavier, VisualElement contour, int longueurMaximale = SansLimite)
        {
            _libelle = libelle;
            _aide = aide;
            AddToClassList(ClasseUss);

            // hideMobileInput vrai : la valeur retenue au banc, les sept seuils tenus (issue #158,
            // décision 7 ; mesure du 18 décembre 2026, PR #181).
            Saisie = new TextField { keyboardType = clavier, autoCorrection = false, maxLength = longueurMaximale, hideMobileInput = true };
            Saisie.AddToClassList(ClasseUss + "__saisie");
            Saisie.Insert(0, contour);
            Add(Saisie);
            Add(LigneDuMessage);

            EcrireAuClavier = saisie =>
            {
                if (Saisie.touchScreenKeyboard is TouchScreenKeyboard ouvert)
                    ouvert.text = saisie;
            };
        }

        /// <summary>
        /// La saisie : sa valeur, ses événements et son focus.
        /// </summary>
        public TextField Saisie { get; }

        /// <summary>Remplace le texte du clavier logiciel, s'il est ouvert ; un test, qui n'en a pas, met le sien.</summary>
        public Action<string> EcrireAuClavier { get; set; }

        /// <summary>Le message affiché sous la saisie.</summary>
        public string Message => LigneDuMessage.Message;

        protected LigneDeMessage LigneDuMessage { get; } = new LigneDeMessage();

        /// <summary>
        /// Ôte le focus à la saisie : le clavier se ferme. À appeler avant de retirer le champ de son panneau,
        /// qui ne le prévient pas qu'il le perd (sources d'Unity 6000.3, FocusController.IsLocalElement) : le
        /// clavier resterait ouvert sur l'écran suivant.
        /// </summary>
        public void FermerLeClavier() => Saisie.Blur();

        /// <summary>
        /// Ajoute à la hiérarchie d'accessibilité de l'écran la saisie
        /// (<see cref="Accessibilite.AjouterLeChamp"/>), puis ce qui la suit.
        /// </summary>
        public virtual void AjouterA(AccessibilityHierarchy hierarchie)
        {
            AjouterLaSaisieA(hierarchie);
            LigneDuMessage.AjouterA(hierarchie);
        }

        protected void AjouterLaSaisieA(AccessibilityHierarchy hierarchie)
        {
            var noeud = Accessibilite.AjouterLeChamp(hierarchie, Saisie, _libelle, _aide);
            _suivreLaSaisie += () => noeud.value = Saisie.value;
        }

        /// <summary>
        /// Remplace la saisie par un texte que l'application décide, sans lever de changement. Le lecteur d'écran et le
        /// clavier logiciel le reçoivent aussi : celui-ci, ouvert, remet son propre texte dans la saisie toutes les 100 ms (sources d'Unity
        /// 6000.3, TouchScreenTextEditorEventHandler.DoPollTouchScreenKeyboard).
        /// </summary>
        protected void Remplacer(string saisie)
        {
            Saisie.SetValueWithoutNotify(saisie);
            EcrireAuClavier(saisie);
            _suivreLaSaisie?.Invoke();
        }
    }
}
