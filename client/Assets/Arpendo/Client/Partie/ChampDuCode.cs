using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le champ du code de partie (spec UX §1.7, §5.2), que le bloc « Rejoindre une partie » de
    /// l'Accueil reprendra : clavier ASCII sans autocorrection, <see cref="CodeDePartie.Longueur"/>
    /// caractères au plus, filtrés à la frappe par <see cref="CodeDePartie.Normaliser"/> —
    /// majuscules forcées, tout caractère hors de l'alphabet ignoré sans message. C'est le filtre qui
    /// coupe à la longueur, jamais la saisie brute : « K7M P2Q » collé garde son dernier caractère
    /// (relecture de la PR #181, passe 2). Le message d'aide
    /// ne s'affiche que champ vide : un code incomplet n'en a aucun (§5.2, « États du champ »).
    /// </summary>
    /// <remarks>
    /// <see cref="TextInputBaseField{T}"/> n'a aucun crochet caractère par caractère (doc 6000.3, lue
    /// le 15 décembre 2026) : le filtre réécrit la valeur après chaque changement. La saisie est en
    /// <c>type-mono-size</c>, dans la police du thème : aucune police à chasse fixe n'est encore dans
    /// le dépôt, et l'interlettrage de 0,20 em attend le premier écran (<c>Champs.uss</c>).
    /// </remarks>
    public sealed class ChampDuCode : ChampDeSaisie
    {
        // La sélection reposée à la mise à jour suivante du panneau : un changement plus récent
        // l'annule, pour ne pas ramener le curseur à une place périmée.
        IVisualElementScheduledItem _selectionReportee;

        /// <summary>Le champ, vide, avec son message d'aide.</summary>
        public ChampDuCode()
            : base(Textes.Fr["rejoindreTitre"], Textes.Fr["codeAide"], TouchScreenKeyboardType.ASCIICapable)
        {
            AddToClassList(ClasseUss + "--code");
            Saisie.RegisterValueChangedCallback(SurLeChangement);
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
        // décembre 2026) : la sélection se repose aussi à la mise à jour suivante du panneau.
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

            if (code.Length == 0)
                AfficherLAide();
            else
                AfficherLeMessage(string.Empty, erreur: false);
        }
    }
}
