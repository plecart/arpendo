using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le champ du code de partie (spec UX §1.7, §5.2), dans le bloc « Rejoindre une partie » de
    /// l'Accueil : clavier ASCII sans autocorrection, <see cref="CodeDePartie.Longueur"/>
    /// caractères au plus, filtrés à la frappe par <see cref="CodeDePartie.Normaliser"/> —
    /// majuscules forcées, tout caractère hors de l'alphabet ignoré sans message. C'est le filtre qui
    /// coupe à la longueur, jamais la saisie brute : « K7M P2Q » collé garde son dernier caractère
    /// (relecture de la PR #181, passe 2). Il signale la frappe ; ce qu'il en dit lui est donné
    /// (<see cref="ChampDeSaisie.AfficherLeMessage"/>).
    /// </summary>
    /// <remarks>
    /// <see cref="TextInputBaseField{T}"/> n'a aucun crochet caractère par caractère (doc 6000.3, lue
    /// le 15 décembre 2026) : le filtre réécrit la valeur après chaque changement. La saisie est en
    /// <c>type-mono</c> (<c>Champs.uss</c>).
    /// </remarks>
    public sealed class ChampDuCode : ChampDeSaisie
    {
        // La sélection reposée à la mise à jour suivante du panneau : un changement plus récent
        // l'annule, pour ne pas ramener le curseur à une place périmée.
        IVisualElementScheduledItem _selectionReportee;

        /// <summary>Le champ, vide et sans message : son aide ne se lit qu'au lecteur d'écran (spec UX §5.2).</summary>
        /// <param name="textes">La table des textes.</param>
        public ChampDuCode(IReadOnlyDictionary<string, string> textes)
            : base(textes["rejoindreTitre"], textes["codeAide"], TouchScreenKeyboardType.ASCIICapable)
        {
            AfficherLeMessage("");
            AddToClassList(ClasseUss + "--code");
            EchelleDePolice.Suivre(Saisie.Q(className: TextField.inputUssClassName));
            Saisie.RegisterValueChangedCallback(SurLeChangement);
        }

        /// <summary>Le joueur a changé la saisie, filtrée.</summary>
        public event Action Frappe;

        /// <summary>Le code saisi, filtré ; l'écrire ne lève pas <see cref="Frappe"/>, et le même code laisse le
        /// curseur en place.</summary>
        public string Code
        {
            get => Saisie.value;
            set
            {
                if (value != Saisie.value)
                    Remplacer(value);
            }
        }

        /// <summary>
        /// La place du curseur dans le code normalisé : le nombre de caractères que la
        /// normalisation garde avant lui. Fonction pure.
        /// </summary>
        /// <param name="saisie">La valeur saisie, avant normalisation.</param>
        /// <param name="curseur">La place du curseur dans <paramref name="saisie"/>, ramenée à ses bornes.</param>
        public static int CurseurApresNormalisation(string saisie, int curseur) =>
            CodeDePartie.Normaliser(saisie.Substring(0, Mathf.Clamp(curseur, 0, saisie.Length))).Length;

        /// <summary>
        /// La place du curseur quand un code complet refuse la frappe qui l'allongeait
        /// (<see cref="CodeDePartie.Saisir"/>) : celle qu'il avait avant elle, les caractères insérés
        /// retirés. Fonction pure.
        /// </summary>
        /// <param name="saisie">La valeur saisie, refusée.</param>
        /// <param name="curseur">La place du curseur dans <paramref name="saisie"/>.</param>
        /// <param name="precedent">Le code complet qui reste affiché.</param>
        public static int CurseurApresRefus(string saisie, int curseur, string precedent)
        {
            var retenusAvant = CodeDePartie.Filtrer(saisie.Substring(0, Mathf.Clamp(curseur, 0, saisie.Length))).Length;
            var inseres = CodeDePartie.Filtrer(saisie).Length - precedent.Length;
            return Mathf.Clamp(retenusAvant - inseres, 0, precedent.Length);
        }

        // Le curseur est lu dans le rappel de changement, avant la réécriture. Sur le téléphone, le
        // clavier logiciel replaçait le curseur en fin de texte après la réécriture (banc, 18
        // décembre 2026) : la sélection se repose aussi à la mise à jour suivante du panneau. Le code filtré ne
        // s'écrit pas au clavier (Remplacer) : le filtre se rejoue chaque fois que le clavier remet son texte.
        void SurLeChangement(ChangeEvent<string> changement)
        {
            var saisie = changement.newValue;
            var code = CodeDePartie.Saisir(changement.previousValue ?? string.Empty, saisie);
            if (code != saisie)
            {
                var curseur = code == CodeDePartie.Normaliser(saisie)
                    ? CurseurApresNormalisation(saisie, Saisie.cursorIndex)
                    : CurseurApresRefus(saisie, Saisie.cursorIndex, code);
                Saisie.SetValueWithoutNotify(code);
                Saisie.SelectRange(curseur, curseur);
                _selectionReportee?.Pause();
                _selectionReportee = Saisie.schedule.Execute(() => Saisie.SelectRange(curseur, curseur));
            }

            Frappe?.Invoke();
        }
    }
}
