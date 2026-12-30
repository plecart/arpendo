using System.Collections;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Les champs de saisie, mis en page (spec UX §1.7, §1.9) : le trait de chacun, le message et l'indicateur du
    /// code. La ligne du pseudo est à l'écran qui la dimensionne (<see cref="EcranDuPseudoTests"/>).
    /// </summary>
    public class ChampDeSaisieTests : TestsDeRendu
    {
        // Les couleurs du mode clair (spec UX §1.5) : on-surface-muted, accent, danger, warning, stroke, outline.
        const string Discret = "5C6157", Accent = "123D1E", Danger = "B3261E", Alerte = "7A4F00", Trait = "5C6157", Contour = "C7C3B5";

        ChampDuCode _code;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_code = new ChampDuCode(Textes.Fr));

        Icone Icone => _code.Q<Icone>();

        TextElement Texte => _code.Saisie.Q<TextElement>(className: "unity-text-element--inner-input-field-component");

        Label Message => _code.Q<Label>(className: "champ__message");

        [UnityTest]
        public IEnumerator Chaque_sorte_de_message_a_son_icone_et_ses_couleurs()
        {
            foreach (var (sorte, glyphe, icone, message) in new[]
            {
                (IconeDeMessage.Erreur, Interface.Icone.Invalide, Danger, Danger),
                (IconeDeMessage.Avertissement, Interface.Icone.Avertissement, Alerte, Discret),
            })
            {
                _code.AfficherLeMessage("Message", sorte);
                yield return MiseEnPage();
                Assert.That((Icone.text, Couleur(Icone), Couleur(Message)), Is.EqualTo((glyphe, icone, message)), sorte.ToString());
                Assert.That(Icone.layout.size, Is.EqualTo(new Vector2(24f, 24f)));
                Assert.That(Message.worldBound.xMin, Is.EqualTo(Icone.worldBound.xMax + 4f), "space-1, sur la même ligne");
            }
        }

        [UnityTest]
        public IEnumerator L_aide_enleve_l_icone_et_rend_sa_place_au_message()
        {
            yield return MiseEnPage();
            var place = Message.worldBound;
            _code.AfficherLeMessage("Erreur", IconeDeMessage.Erreur);
            yield return MiseEnPage();
            Assert.That(Message.worldBound.xMin, Is.GreaterThan(place.xMin));

            _code.AfficherLeMessage("Aide", IconeDeMessage.Aucune);
            yield return MiseEnPage();
            Assert.That(Icone.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That((Message.worldBound.xMin, Couleur(Message)), Is.EqualTo((place.xMin, Discret)));
        }

        [UnityTest]
        public IEnumerator L_icone_est_centree_sur_la_premiere_ligne_du_message([Values(1f, 2f)] float police)
        {
            _code.AfficherLeMessage(Textes.Fr["pseudoAide"], IconeDeMessage.Avertissement);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            var ligne = 24f * police;
            Assert.That(Message.layout.height, Is.GreaterThanOrEqualTo(2f * ligne - 0.5f), "plusieurs lignes");
            Assert.That(Icone.worldBound.center.y, Is.EqualTo(Message.worldBound.yMin + ligne / 2f).Within(0.5f));
        }

        // Le code, un contour qui s'épaissit ; le pseudo, un trait de 3 dp sous sa ligne, dans tous les états (spec UX §1.9).
        [UnityTest]
        public IEnumerator Le_trait_dit_le_focus_et_le_refus_sans_deplacer_ni_le_texte_ni_la_hauteur([Values] bool pseudo, [Values] bool refus)
        {
            var champ = pseudo ? (ChampDeSaisie)new ChampDuPseudo(Textes.Fr) : _code;
            Calques[Calque.Ecran].Add(champ);
            (champ as ChampDuPseudo)?.Dimensionner(360f);
            champ.Saisie.value = "K7M";
            champ.AfficherLeMessage("Message", refus ? IconeDeMessage.Erreur : IconeDeMessage.Aucune);
            yield return MiseEnPage();
            var trait = champ.Q(className: "champ__contour");
            var texte = champ.Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();
            (float, float, string) Trace() => (trait.resolvedStyle.borderTopWidth, trait.resolvedStyle.borderBottomWidth, ColorUtility.ToHtmlStringRGB(trait.resolvedStyle.borderBottomColor));
            var (saisie, place) = (champ.Saisie.worldBound, texte.worldBound);
            Assert.That(Trace(), Is.EqualTo(pseudo ? (0f, 3f, refus ? Danger : Trait) : (1f, 1f, refus ? Danger : Contour)));
            Assert.That(trait.worldBound, Is.EqualTo(saisie));

            champ.Saisie.Focus();
            yield return MiseEnPage();
            Assert.That(Trace(), Is.EqualTo(pseudo ? (0f, 3f, refus ? Danger : Accent) : (2f, 2f, refus ? Danger : Accent)));
            Assert.That((trait.worldBound, champ.Saisie.worldBound, texte.worldBound), Is.EqualTo((saisie, saisie, place)));
        }

        [UnityTest]
        public IEnumerator Le_texte_saisi_garde_sa_place_quand_l_indicateur_parait_au_bord_droit()
        {
            _code.Saisie.value = "K7MP2Q";
            yield return MiseEnPage();
            var place = Texte.worldBound;

            _code.EnCours = true;
            yield return MiseEnPage();
            var (saisie, indicateur) = (_code.Saisie.worldBound, _code.Q<Indicateur>());
            Assert.That(Texte.worldBound, Is.EqualTo(place));
            Assert.That(indicateur.layout.size, Is.EqualTo(new Vector2(24f, 24f)));
            Assert.That(Vector2.Distance(indicateur.worldBound.center, new Vector2(saisie.xMax - 24f, saisie.center.y)), Is.LessThan(1f));
            Assert.That(place.xMax, Is.LessThanOrEqualTo(saisie.xMax - 36f), "le texte s'arrête avant l'indicateur");

            _code.EnCours = false;
            yield return MiseEnPage();
            Assert.That(_code.Q<Indicateur>(), Is.Null);
            Assert.That(Texte.worldBound, Is.EqualTo(place));
        }

        // Le champ du code réécrit la frappe sans lever de second changement.
        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_valeur_affichee_et_non_la_frappe_brute()
        {
            var hierarchie = new AccessibilityHierarchy();
            _code.AjouterA(hierarchie);
            _code.Saisie.value = "k7m";
            yield return null;
            Assert.That((_code.Saisie.value, hierarchie.rootNodes[0].value), Is.EqualTo(("K7M", "K7M")));
        }

        // type-mono (spec UX §1.2, §1.7) : 24 / 30, tout caractère à la même chasse, de 0,60 em plus 0,30 em d'interlettrage.
        [UnityTest]
        public IEnumerator Le_code_se_saisit_en_chasse_fixe_interlettree([Values(1f, 2f)] float police)
        {
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            Vector2 Mesurer(string texte) => Texte.MeasureTextSize(texte, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            float Largeur(string texte) => Mesurer(texte).x;

            Assert.That((Texte.resolvedStyle.fontSize, Mesurer("K").y), Is.EqualTo((24f * police, 30f * police)));
            Assert.That(Largeur("WWWWWW"), Is.EqualTo(Largeur("JJJJJJ")));
            Assert.That(Largeur("K7MP2Q") - Largeur("K7M"), Is.EqualTo(3f * 0.90f * 24f * police).Within(1.5f));
        }

        static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);
    }
}
