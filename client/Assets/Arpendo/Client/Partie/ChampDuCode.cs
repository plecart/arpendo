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
    /// majuscules forcées, tout caractère hors de l'alphabet ignoré sans message. Le message d'aide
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
        /// <summary>Le champ, vide, avec son message d'aide.</summary>
        public ChampDuCode()
            : base(Textes.Fr["rejoindreTitre"], Textes.Fr["codeAide"], TouchScreenKeyboardType.ASCIICapable, CodeDePartie.Longueur)
        {
            AddToClassList(ClasseUss + "--code");
            Saisie.RegisterValueChangedCallback(SurLeChangement);
            AfficherLeMessage(Textes.Fr["codeAide"], erreur: false);
        }

        /// <summary>
        /// La place du curseur dans le code normalisé : le nombre de caractères que la
        /// normalisation garde avant lui. Fonction pure.
        /// </summary>
        /// <param name="saisie">La valeur saisie, avant normalisation.</param>
        /// <param name="curseur">La place du curseur dans <paramref name="saisie"/>, ramenée à ses bornes.</param>
        public static int CurseurApresNormalisation(string saisie, int curseur) =>
            CodeDePartie.Normaliser(saisie.Substring(0, Mathf.Clamp(curseur, 0, saisie.Length))).Length;

        // Collage et insertion au milieu compris, le curseur est lu avant la réécriture, dans le
        // rappel de changement : que l'édition l'y ait déjà avancé n'est pas vérifié, le banc de
        // saisie le mesure sur le téléphone.
        void SurLeChangement(ChangeEvent<string> changement)
        {
            var saisie = changement.newValue;
            var code = CodeDePartie.Normaliser(saisie);
            if (code != saisie)
            {
                var curseur = CurseurApresNormalisation(saisie, Saisie.cursorIndex);
                Saisie.SetValueWithoutNotify(code);
                Saisie.SelectRange(curseur, curseur);
            }

            AfficherLeMessage(code.Length == 0 ? Textes.Fr["codeAide"] : string.Empty, erreur: false);
        }
    }
}
