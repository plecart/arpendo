using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le champ du pseudo (spec UX §4.1), que l'écran du choix du pseudo reprendra : clavier texte
    /// sans autocorrection, <see cref="Pseudo.LongueurMaximale"/> caractères au plus, et sous la
    /// saisie le message et le compteur. Il dit le format du pseudo ; la disponibilité, son délai et
    /// le bouton sont à l'écran.
    /// </summary>
    /// <remarks>
    /// Le message suit les « États du champ » : l'aide pendant la frappe ; le verdict de format
    /// (<see cref="Pseudo.Valider"/>) après <see cref="Pseudo.InactiviteDeFrappeMs"/> sans frappe,
    /// ou à la validation — touche d'action, soumission de navigation, perte du focus. Un champ vide
    /// garde l'aide. <see cref="TouchScreenKeyboard"/> n'a aucun réglage d'autocapitalisation
    /// (doc 6000.3, lue le 15 décembre 2026) : « sans majuscule automatique » se mesure sur le
    /// téléphone, avec le clavier <see cref="TouchScreenKeyboardType.Default"/>.
    /// </remarks>
    public sealed class ChampDuPseudo : ChampDeSaisie
    {
        readonly Label _compteur = new Label();
        IVisualElementScheduledItem _verdictApresLaFrappe;

        /// <summary>Le champ, vide, avec son message d'aide.</summary>
        public ChampDuPseudo()
            : base(Textes.Fr["pseudoTitre"], Textes.Fr["pseudoAide"], TouchScreenKeyboardType.Default, Pseudo.LongueurMaximale)
        {
            _compteur.AddToClassList(ClasseUss + "__compteur");
            Pied.Add(_compteur);
            EchelleDePolice.Suivre(_compteur);

            Saisie.RegisterValueChangedCallback(_ => SurLaFrappe());
            Saisie.RegisterCallback<KeyDownEvent>(SurLaTouche, TrickleDown.TrickleDown);
            Saisie.RegisterCallback<NavigationSubmitEvent>(_ => RendreLeVerdict());
            Saisie.RegisterCallback<FocusOutEvent>(_ => RendreLeVerdict());
            AfficherLaSaisie();
        }

        /// <summary>Le verdict de format sur la valeur de la saisie.</summary>
        public VerdictDuPseudo Verdict => Pseudo.Valider(Saisie.value);

        /// <summary>
        /// Affiche le verdict de format maintenant : ce que font l'inactivité de frappe et la
        /// validation.
        /// </summary>
        public void RendreLeVerdict()
        {
            _verdictApresLaFrappe?.Pause();
            var (texte, erreur) = MessageDuVerdict(Saisie.value, Verdict);
            AfficherLeMessage(texte, erreur);
        }

        void SurLaFrappe()
        {
            AfficherLaSaisie();
            if (_verdictApresLaFrappe == null)
                _verdictApresLaFrappe = schedule.Execute(RendreLeVerdict).StartingIn(Pseudo.InactiviteDeFrappeMs);
            else
                _verdictApresLaFrappe.ExecuteLater(Pseudo.InactiviteDeFrappeMs);
        }

        // La touche d'action du clavier logiciel : aucun événement ne lui est dédié (doc 6000.3,
        // TextInputBaseField). Sa forme se lit au journal du banc de saisie.
        void SurLaTouche(KeyDownEvent touche)
        {
            if (touche.keyCode == KeyCode.Return || touche.keyCode == KeyCode.KeypadEnter || touche.character == '\n')
                RendreLeVerdict();
        }

        // Pendant la frappe : l'aide, et le compteur, « 7 / 16 ».
        void AfficherLaSaisie()
        {
            AfficherLeMessage(Textes.Fr["pseudoAide"], erreur: false);
            _compteur.text = string.Format(Textes.Fr["pseudoCompteur"], Saisie.value.Length, Pseudo.LongueurMaximale);
        }

        // Le message d'un verdict, et s'il dit une erreur. Un élément fautif sans glyphe ne peut pas
        // s'afficher dans « Pas de … dans un pseudo. ».
        static (string texte, bool erreur) MessageDuVerdict(string valeur, VerdictDuPseudo verdict)
        {
            if (valeur.Length == 0)
                return (Textes.Fr["pseudoAide"], false);
            switch (verdict.Nature)
            {
                case NatureDuVerdict.HorsDuJeu:
                    return (verdict.ElementFautifVisible ? string.Format(Textes.Fr["pseudoHorsDuJeu"], verdict.ElementFautif) : Textes.Fr["pseudoEspace"], true);
                case NatureDuVerdict.TropCourt:
                    return (Textes.Fr["pseudoTropCourt"], true);
                default:
                    return (Textes.Fr["pseudoAide"], false);
            }
        }
    }
}
