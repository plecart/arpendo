using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un <see cref="TextField"/> dont le texte passe par un filtre, sans que la frappe filtrée s'écrive aussitôt au
    /// clavier logiciel : l'écriture remplace tout le texte du clavier, et perdrait une lettre tapée depuis le dernier relevé.
    /// </summary>
    /// <remarks>
    /// Clavier ouvert, Unity relève son texte et le donne à <see cref="value"/> toutes les 100 ms (sources d'Unity 6000.3,
    /// TouchScreenTextEditorEventHandler.DoPollTouchScreenKeyboard) : le filtre se rejoue. Un texte retenu d'une autre
    /// longueur que celui du clavier finit par s'y écrire, une fois la frappe finie : effacer y toucherait sinon un caractère
    /// que le champ ne montre pas.
    /// </remarks>
    public sealed class SaisieFiltree : TextField
    {
        const long DelaiDeLAccordMs = 500;

        readonly Func<string, int, (string Texte, int Curseur)> _filtrer;

        // Le texte du clavier à remplacer, ou null ; l'écriture attend qu'il n'ait pas changé de tout le délai.
        string _aRemplacer;
        IVisualElementScheduledItem _accord;

        /// <param name="filtrer">De la saisie brute et de la place du curseur, le texte retenu et celle du curseur.</param>
        public SaisieFiltree(Func<string, int, (string Texte, int Curseur)> filtrer)
        {
            _filtrer = filtrer;
            LireLeClavier = () => touchScreenKeyboard?.text;
            EcrireAuClavier = texte =>
            {
                if (touchScreenKeyboard is TouchScreenKeyboard ouvert)
                    ouvert.text = texte;
            };
            // Unity copie au clavier la place touchée, qui est celle du texte affiché, et le relevé déplace la sélection sous le
            // doigt tant que les deux textes diffèrent, même de casse. Un clavier que le filtre ramène au texte affiché
            // n'a pas de frappe à relever.
            RegisterCallback<PointerDownEvent>(_ =>
            {
                var clavier = LireLeClavier();
                if (clavier != null && clavier != text && _filtrer(clavier, cursorIndex).Texte == text)
                    _aRemplacer = clavier;
                if (_aRemplacer != null)
                    FinirLAccord();
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Le texte du clavier logiciel, <c>null</c> s'il est fermé ; un test, qui n'en a pas, met le sien.</summary>
        public Func<string> LireLeClavier { get; set; }

        /// <summary>Remplace le texte du clavier logiciel, s'il est ouvert ; un test, qui n'en a pas, met le sien.</summary>
        public Action<string> EcrireAuClavier { get; set; }

        /// <summary>Le texte retenu ; l'écrire le filtre, et ne lève un changement que s'il change.</summary>
        public override string value
        {
            get => base.value;
            set
            {
                var precedent = base.value;
                var saisie = value ?? string.Empty;
                var (retenu, curseur) = _filtrer(saisie, cursorIndex);
                SetValueWithoutNotify(retenu);
                // Pas par SelectRange, qui déplace aussi le curseur du clavier, dans un texte encore différent.
                if (retenu.Length != saisie.Length)
                    (cursorIndex, selectIndex) = (curseur, curseur);
                SuivreLeClavier();

                if (retenu == precedent || panel == null)
                    return;
                using var changement = ChangeEvent<string>.GetPooled(precedent, retenu);
                changement.target = this;
                SendEvent(changement);
            }
        }

        /// <summary>Écrit sans attendre le texte affiché au clavier logiciel.</summary>
        public void AccorderLeClavier()
        {
            OublierLAccord();
            EcrireAuClavier(text);
        }

        // Le texte affiché, et non la valeur reçue : Unity l'a déjà coupé à maxLength.
        void SuivreLeClavier()
        {
            var clavier = LireLeClavier();
            if (clavier == null || clavier.Length == text.Length)
                OublierLAccord();
            else if (clavier != _aRemplacer)
            {
                OublierLAccord();
                _aRemplacer = clavier;
                (_accord = schedule.Execute(FinirLAccord)).ExecuteLater(DelaiDeLAccordMs);
            }
        }

        void FinirLAccord()
        {
            // Une frappe que le relevé n'a pas encore lue : il relancera le délai.
            if (LireLeClavier() != _aRemplacer)
            {
                OublierLAccord();
                return;
            }
            AccorderLeClavier();
            // Écrire le texte du clavier déplace son curseur, que le relevé suivant reprendrait.
            SelectRange(Mathf.Min(cursorIndex, text.Length), Mathf.Min(selectIndex, text.Length));
        }

        void OublierLAccord()
        {
            _accord?.Pause();
            _aRemplacer = null;
        }
    }
}
