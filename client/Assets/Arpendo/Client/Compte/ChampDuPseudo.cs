using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le champ du pseudo (spec UX §4.1) : clavier texte sans autocorrection,
    /// <see cref="Pseudo.LongueurMaximale"/> caractères au plus, et le compteur à droite du message. Il
    /// signale la frappe et la validation ; ce qu'il en dit lui est donné
    /// (<see cref="ChampDeSaisie.AfficherLeMessage"/>).
    /// </summary>
    /// <remarks>
    /// <see cref="TouchScreenKeyboard"/> n'a aucun réglage d'autocapitalisation (doc 6000.3, lue le
    /// 15 décembre 2026) : « sans majuscule automatique » se mesure sur le téléphone, avec le clavier
    /// <see cref="TouchScreenKeyboardType.Default"/>.
    /// </remarks>
    public sealed class ChampDuPseudo : ChampDeSaisie
    {
        readonly Texte _compteur = new Texte(Texte.Legende);
        readonly string _formatDuCompteur;

        /// <summary>Le champ, vide, avec son message d'aide.</summary>
        /// <param name="textes">La table des textes.</param>
        public ChampDuPseudo(IReadOnlyDictionary<string, string> textes)
            : base(textes["pseudoTitre"], textes["pseudoAide"], TouchScreenKeyboardType.Default, Pseudo.LongueurMaximale)
        {
            _formatDuCompteur = textes["pseudoCompteur"];
            _compteur.AddToClassList(ClasseUss + "__compteur");
            AjouterAuPied(_compteur);
            Compter();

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
                Saisie.SetValueWithoutNotify(value);
                Compter();
            }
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

        /// <inheritdoc/>
        public override void AjouterA(AccessibilityHierarchy hierarchie)
        {
            base.AjouterA(hierarchie);
            Accessibilite.AjouterLeTexte(hierarchie, _compteur);
        }

        void SurLaFrappe()
        {
            Compter();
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

        // « 7 / 16 ».
        void Compter() => _compteur.text = string.Format(_formatDuCompteur, Saisie.value.Length, Pseudo.LongueurMaximale);
    }
}
