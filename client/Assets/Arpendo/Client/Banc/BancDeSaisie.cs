#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Banc
{
    /// <summary>
    /// Le banc du prototype 2 de l'ADR client-05 (issue #158, décisions 2, 6 et 7) : les deux champs
    /// sur le téléphone, par-dessus la carte, pour mesurer la saisie. <see cref="Amorce"/> ne le
    /// monte que dans une build de développement ; compilé aussi dans l'éditeur, il n'y est pas monté.
    /// </summary>
    /// <remarks>
    /// Il affiche une liste fixe de 20 saisies à taper à la main, la courante en gras ; un bouton
    /// compare la valeur du champ à la saisie attendue, compte les identiques et passe à la
    /// suivante. Une bascule règle <c>hideMobileInput</c> sur les deux champs, sans seconde build.
    /// Un journal à l'écran, doublé dans <see cref="Debug.Log(object)"/> sous le préfixe
    /// <c>[Banc]</c>, relève ce que reçoivent les champs. Ses libellés sont de l'instrumentation de
    /// développement, absente du produit : des constantes, pas des clés de <see cref="Textes"/>.
    /// </remarks>
    public sealed class BancDeSaisie : VisualElement
    {
        // Décision 6 : 10 pseudos avec é, è, ç, ô et des chiffres, hors du jeu à dessein — on mesure
        // l'exactitude de la frappe, pas la validité —, puis 10 codes de l'alphabet, en majuscules.
        static readonly string[] Pseudos =
        {
            "rené75", "mère2", "garçon9", "hôtel88", "élève12",
            "façade3", "côté007", "crème41", "ça_va5", "rôle-64",
        };

        static readonly string[] Codes =
        {
            "K7MP2Q", "AC3D4E", "HJ5LN6", "WX78YT", "RQ9P2M",
            "FE4C6A", "U3V5W7", "N8L2K4", "TY6XW9", "D2H4J8",
        };

        static readonly string[] Saisies = Pseudos.Concat(Codes).ToArray();

        const int LignesDuJournal = 12;
        const float Marge = 16f;

        // Instrumentation, hors de la spec : un fond qui rend le banc lisible sur la carte.
        static readonly Color Fond = new Color(1f, 1f, 1f, 0.92f);

        readonly ChampDuPseudo _pseudo = new ChampDuPseudo();
        readonly ChampDuCode _code = new ChampDuCode();
        readonly Label _attendue = new Label();
        readonly Label _liste = new Label();
        readonly Label _compte = new Label();
        readonly Label _journal = new Label();
        readonly Button _comparer;
        readonly Queue<string> _lignes = new Queue<string>();
        readonly Calques _calques;
        readonly AccessibilityHierarchy _hierarchie = new AccessibilityHierarchy();
        readonly AccessibilityNode _noeudDuPseudo;
        int _courante;
        int _identiques;

        /// <summary>Le banc, à la première saisie, <c>hideMobileInput</c> vrai.</summary>
        /// <param name="calques">La pile qui offre ses champs au lecteur d'écran, le temps qu'il est
        /// monté.</param>
        public BancDeSaisie(Calques calques)
        {
            _calques = calques;
            style.backgroundColor = Fond;
            style.paddingLeft = Marge;
            style.paddingRight = Marge;
            style.paddingBottom = Marge;

            _comparer = new Button(Comparer) { text = "Comparer, puis suivante" };
            var bascule = new Toggle("hideMobileInput") { value = true };
            bascule.RegisterValueChangedCallback(changement => MasquerLaSaisieNative(changement.newValue));
            _journal.style.whiteSpace = WhiteSpace.Normal;
            _liste.style.whiteSpace = WhiteSpace.Normal;

            Add(Titre(Textes.Fr["pseudoTitre"]));
            Add(_pseudo);
            Add(Titre(Textes.Fr["rejoindreTitre"]));
            Add(_code);
            Add(_attendue);
            Add(_comparer);
            Add(_compte);
            Add(bascule);
            Add(_liste);
            Add(_journal);

            MasquerLaSaisieNative(true);
            Instrumenter(_pseudo.Saisie, "pseudo");
            Instrumenter(_code.Saisie, "code");
            _noeudDuPseudo = JournaliserLActivation(_pseudo.AjouterA(_hierarchie), "pseudo");
            JournaliserLActivation(_code.AjouterA(_hierarchie), "code");

            RegisterCallback<AttachToPanelEvent>(_ => Monter());
            RegisterCallback<DetachFromPanelEvent>(_ => Demonter());
            RegisterCallback<GeometryChangedEvent>(_ => SuivreLaZoneSure());
            AfficherLaSaisie();
        }

        static Label Titre(string texte)
        {
            var titre = new Label(texte);
            EchelleDePolice.Suivre(titre);
            return titre;
        }

        void Monter()
        {
            AccessibilitySettings.fontScaleChanged += SurLaPolice;
            _calques.Offrir(Calque.Ecran, _hierarchie);
            AssistiveSupport.notificationDispatcher.SendScreenChanged(_noeudDuPseudo);
            Noter($"monté : fontScale {AccessibilitySettings.fontScale:0.00}, lecteur d'écran {AssistiveSupport.isScreenReaderEnabled}");
        }

        void Demonter()
        {
            AccessibilitySettings.fontScaleChanged -= SurLaPolice;
            _calques.Offrir(Calque.Ecran, null);
        }

        void SurLaPolice(float echelle) => Noter($"fontScaleChanged {echelle:0.00}");

        // L'écran est rendu sous la barre d'état (androidRenderOutsideSafeArea) : le banc descend
        // sous la zone non sûre du haut.
        void SuivreLaZoneSure()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            if (pixelsParUnite <= 0f)
                return;
            var haut = (Screen.height - Screen.safeArea.yMax) / pixelsParUnite + Marge;
            if (Mathf.Abs(resolvedStyle.paddingTop - haut) > 0.5f)
                style.paddingTop = haut;
        }

        void MasquerLaSaisieNative(bool masquer)
        {
            _pseudo.Saisie.hideMobileInput = masquer;
            _code.Saisie.hideMobileInput = masquer;
            Noter($"hideMobileInput {masquer}");
        }

        void Instrumenter(TextField saisie, string champ)
        {
            saisie.RegisterCallback<KeyDownEvent>(touche => Noter($"{champ} KeyDown {touche.keyCode} U+{(int)touche.character:X4}"), TrickleDown.TrickleDown);
            saisie.RegisterCallback<NavigationSubmitEvent>(_ => Noter($"{champ} NavigationSubmit"));
            saisie.RegisterCallback<FocusInEvent>(_ => Noter($"{champ} FocusIn"));
            saisie.RegisterCallback<FocusOutEvent>(_ => Noter($"{champ} FocusOut"));
        }

        AccessibilityNode JournaliserLActivation(AccessibilityNode noeud, string champ)
        {
            noeud.invoked += () =>
            {
                Noter($"{champ} invoked");
                return true;
            };
            return noeud;
        }

        // La saisie courante se tape dans le champ du pseudo : les pseudos viennent en premier.
        bool AuPseudo => _courante < Pseudos.Length;

        void Comparer()
        {
            var attendue = Saisies[_courante];
            var saisie = AuPseudo ? _pseudo.Saisie : _code.Saisie;
            var identique = saisie.value == attendue;
            if (identique)
                _identiques++;
            Noter($"saisie {_courante + 1} : « {saisie.value} » {(identique ? "identique" : $"différente de « {attendue} »")}");
            saisie.value = string.Empty;
            _courante++;
            AfficherLaSaisie();
        }

        void AfficherLaSaisie()
        {
            var fini = _courante == Saisies.Length;
            _comparer.SetEnabled(!fini);
            _attendue.text = fini
                ? $"Les {Saisies.Length} saisies sont faites."
                : $"Saisie {_courante + 1} / {Saisies.Length}, champ du {(AuPseudo ? "pseudo" : "code")} : <b>{Saisies[_courante]}</b>";
            _compte.text = $"{_identiques} / {Saisies.Length} identiques";
            _liste.text = string.Join("  ", Saisies.Select((attendue, indice) => indice == _courante ? $"<b><u>{attendue}</u></b>" : attendue));
        }

        void Noter(string ligne)
        {
            Debug.Log("[Banc] " + ligne);
            _lignes.Enqueue(ligne);
            while (_lignes.Count > LignesDuJournal)
                _lignes.Dequeue();
            _journal.text = string.Join("\n", _lignes);
        }
    }
}
#endif
