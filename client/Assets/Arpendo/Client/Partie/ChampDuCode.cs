using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le champ du code de partie (spec UX §1.7, §1.9, §5.2), avec la flèche qui s'y emboîte et leur message :
    /// clavier ASCII sans autocorrection, <see cref="CodeDePartie.Longueur"/>
    /// caractères au plus, filtrés à la frappe par <see cref="CodeDePartie.Normaliser"/> —
    /// majuscules forcées, tout caractère hors de l'alphabet ignoré sans message. C'est le filtre qui
    /// coupe à la longueur, jamais la saisie brute : « K7M P2Q » collé garde son dernier caractère
    /// (relecture de la PR #181, passe 2). Six traits disent la longueur attendue, chaque caractère prend la place du
    /// sien. Il signale la frappe et le toucher de « Coller » ; ce qu'il en dit lui est donné (<see cref="Afficher"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// La flèche a pour cible son rectangle, dont le coin entre sous la pointe du champ : la saisie et « Coller »
    /// s'arrêtent avant lui. Quand le code, en entier, n'a plus sa place à côté de « Coller », la flèche passe dessous,
    /// que le code soit tapé ou non. Et s'il n'a toujours pas la sienne, il rapetisse pour finir avant « Coller ».
    /// </para>
    /// <para>
    /// <see cref="TextInputBaseField{T}"/> n'a aucun crochet caractère par caractère (doc 6000.3, lue
    /// le 15 décembre 2026) : le filtre réécrit la valeur après chaque changement. La saisie est en
    /// <c>type-mono</c> (<c>Champs.uss</c>).
    /// </para>
    /// </remarks>
    public sealed class ChampDuCode : ChampDeSaisie
    {
        // La flèche s'emboîte à 4 dp de la pointe du champ, et les deux cibles sont à space-2 (spec UX §1.4, §1.9).
        const float Emboitement = 4f, EntreLesCibles = 8f;

        // Descendue, la flèche ne remonte que si le code a 1 dp de plus : la largeur de « Coller », arrondie au pixel selon
        // sa place, change avec elle, et la flèche pourrait sinon changer de place sans fin.
        const float PourRemonter = 1f;

        // En cadratins : l'avance d'un caractère de Roboto Mono et l'interlettrage (Champs.uss), puis un trait et le
        // creux entre le milieu de la ligne et lui, ceux du dessin validé (documents/audit-visuel/directions/g/style.css,
        // .code .lettres u).
        const float Avance = 0.60f, Interlettrage = 0.30f, Pas = Avance + Interlettrage, LargeurDuTrait = 0.56f, EpaisseurDuTrait = 2f / 24f, CreuxDuTrait = 10f / 24f;

        const string ClasseFlecheDessous = ClasseUss + "--fleche-dessous";

        static readonly CustomStyleProperty<float> AvanceeDeLaPointe = new CustomStyleProperty<float>("--code-avancee");

        readonly VisualElement _ligne;
        // Un code entier, invisible, là où il s'écrit : il dit la taille du texte et quand elle change, champ vide compris.
        readonly Texte _etalon = new Texte("champ__etalon", CodeDePartie.Alphabet.Substring(0, CodeDePartie.Longueur));
        // Le texte de la saisie, plus petit que l'étalon quand la place manque.
        readonly TextElement _texte;
        readonly Bouton _coller;
        readonly VisualElement[] _traits = Enumerable.Range(0, CodeDePartie.Longueur).Select(_ => new Bloc("champ__trait")).ToArray();
        float _avancee;

        // La sélection reposée à la mise à jour suivante du panneau : un changement plus récent
        // l'annule, pour ne pas ramener le curseur à une place périmée.
        IVisualElementScheduledItem _selectionReportee;

        /// <summary>Le champ, vide et sans message : son aide ne se lit qu'au lecteur d'écran (spec UX §5.2).</summary>
        /// <param name="textes">La table des textes.</param>
        public ChampDuCode(IReadOnlyDictionary<string, string> textes)
            : base(textes["rejoindreTitre"], textes["codeAide"], TouchScreenKeyboardType.ASCIICapable, new Pointe(ClasseUss + "__contour"))
        {
            AddToClassList(ClasseUss + "--code");
            var entree = Saisie.Q(className: TextField.inputUssClassName);
            EchelleDePolice.Suivre(entree);
            _texte = entree.Q<TextElement>();
            Saisie.Insert(Saisie.IndexOf(entree), new Bloc(ClasseUss + "__traits", _traits));
            Saisie.Insert(Saisie.IndexOf(entree), _etalon);
            Saisie.RegisterValueChangedCallback(SurLeChangement);

            _coller = Bouton.AIcone(Icone.Coller, textes["codeColler"]);
            _coller.AddToClassList(ClasseUss + "__coller");
            _coller.clicked += () => CollerDemande?.Invoke();
            Fleche = Bouton.Fleche(textes["rejoindreAction"]);
            Fleche.AddToClassList(ClasseUss + "__fleche");
            _ligne = new Bloc(ClasseUss + "__ligne", new Bloc(ClasseUss + "__cadre", Saisie, _coller), Fleche);
            Insert(0, _ligne);

            RegisterCallback<CustomStyleResolvedEvent>(resolu =>
            {
                resolu.customStyle.TryGetValue(AvanceeDeLaPointe, out _avancee);
                Disposer();
            });
            foreach (var element in new[] { _ligne, _etalon, Fleche })
                element.RegisterCallback<GeometryChangedEvent>(_ => Disposer());
        }

        /// <summary>Le joueur a changé la saisie, filtrée.</summary>
        public event Action Frappe;

        /// <summary>Le joueur a touché « Coller » : le code du presse-papiers est à qui le lit.</summary>
        public event Action CollerDemande;

        /// <summary>La flèche emboîtée, « Rejoindre ».</summary>
        public Bouton Fleche { get; }

        /// <summary>Le code saisi, filtré ; l'écrire ne lève pas <see cref="Frappe"/>, et met le curseur
        /// à sa fin, sauf le même code.</summary>
        public string Code
        {
            get => Saisie.value;
            set
            {
                if (value == Saisie.value)
                    return;
                _selectionReportee?.Pause();
                Remplacer(value);
                Saisie.SelectRange(value.Length, value.Length);
                MontrerLesTraits();
            }
        }

        /// <summary>Affiche un état du champ (spec UX §5.2).</summary>
        /// <param name="message">Le message sous le champ, ou une chaîne vide.</param>
        /// <param name="icone">L'icône devant lui ; sur <see cref="IconeDeMessage.Erreur"/>, un refus du code, le contour passe
        /// en <c>danger</c>, focus ou non.</param>
        public void Afficher(string message, IconeDeMessage icone = IconeDeMessage.Aucune)
        {
            LigneDuMessage.Afficher(message, icone);
            EnableInClassList(ClasseUss + "--erreur", icone == IconeDeMessage.Erreur);
        }

        /// <inheritdoc/>
        public override void AjouterA(AccessibilityHierarchy hierarchie)
        {
            AjouterLaSaisieA(hierarchie);
            _coller.AjouterA(hierarchie);
            Fleche.AjouterA(hierarchie);
            LigneDuMessage.AjouterA(hierarchie);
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
            _selectionReportee?.Pause();
            var saisie = changement.newValue;
            var code = CodeDePartie.Saisir(changement.previousValue ?? string.Empty, saisie);
            if (code != saisie)
            {
                var curseur = code == CodeDePartie.Normaliser(saisie)
                    ? CurseurApresNormalisation(saisie, Saisie.cursorIndex)
                    : CurseurApresRefus(saisie, Saisie.cursorIndex, code);
                Saisie.SetValueWithoutNotify(code);
                Saisie.SelectRange(curseur, curseur);
                _selectionReportee = Saisie.schedule.Execute(() => Saisie.SelectRange(curseur, curseur));
            }

            MontrerLesTraits();
            Frappe?.Invoke();
        }

        // Une lettre tapée prend la place de son trait.
        void MontrerLesTraits()
        {
            for (var rang = 0; rang < _traits.Length; rang++)
                _traits[rang].visible = rang >= Code.Length;
        }

        void Disposer()
        {
            if (!(_ligne.layout.width > 0f && Fleche.layout.width > 0f))
                return;
            var corps = _etalon.resolvedStyle.fontSize;
            var place = PoserLaFleche(corps);
            // Une mise en page de passage peut n'en laisser aucune.
            if (place > 0f)
                PoserLesTraits(_texte.Ajuster(corps, place, _etalon.text));
        }

        void PoserLesTraits(float corps)
        {
            for (var rang = 0; rang < _traits.Length; rang++)
            {
                var trait = _traits[rang].style;
                (trait.left, trait.width) = ((rang * Pas + (Avance - LargeurDuTrait) / 2f) * corps, LargeurDuTrait * corps);
                (trait.marginTop, trait.height) = (CreuxDuTrait * corps, EpaisseurDuTrait * corps);
            }
        }

        // Rend la place qui reste au code, jusqu'à « Coller ».
        float PoserLaFleche(float corps)
        {
            // De la pointe du champ, ce que la flèche recouvre à côté de lui, et où ses cibles s'arrêtent avant elle.
            var (recouvrement, retrait) = (_avancee - Emboitement, _avancee - Emboitement + EntreLesCibles);
            var place = _ligne.layout.width - (_etalon.worldBound.x - _ligne.worldBound.x) - _coller.layout.width;
            var aCote = place - Fleche.layout.width + recouvrement - retrait;
            var marge = ClassListContains(ClasseFlecheDessous) ? PourRemonter : 0f;
            var dessous = (CodeDePartie.Longueur * Pas - Interlettrage) * corps + marge > aCote;
            EnableInClassList(ClasseFlecheDessous, dessous);
            if (dessous)
                (recouvrement, retrait) = (0f, _avancee);
            Fleche.style.marginLeft = -recouvrement;
            Saisie.style.marginRight = retrait;
            _coller.style.right = retrait;
            Saisie.Q<Pointe>().style.right = -retrait;
            return dessous ? place - retrait : aCote;
        }
    }
}
