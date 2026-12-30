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
    /// <summary>Le contour, l'indicateur et le message d'un champ de saisie, mis en page (spec UX §4.1).</summary>
    public class ChampDeSaisieTests : TestsDeRendu
    {
        // Les couleurs du mode clair (spec UX §1.5) : on-surface-muted, accent, danger, warning.
        const string Discret = "5C6157", Accent = "123D1E", Danger = "B3261E", Alerte = "7A4F00";

        ChampDuPseudo _champ;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_champ = new ChampDuPseudo(Textes.Fr));

        Icone Icone => _champ.Q<Icone>();

        TextElement Texte => _champ.Saisie.Q<TextElement>(className: "unity-text-element--inner-input-field-component");

        Label Message => _champ.Q<Label>(className: "champ__message");

        [UnityTest]
        public IEnumerator Chaque_sorte_de_message_a_son_icone_et_ses_couleurs()
        {
            foreach (var (sorte, glyphe, icone, message) in new[]
            {
                (IconeDeMessage.Valide, Interface.Icone.Valide, Accent, Accent),
                (IconeDeMessage.Erreur, Interface.Icone.Invalide, Danger, Danger),
                (IconeDeMessage.Avertissement, Interface.Icone.Avertissement, Alerte, Discret),
            })
            {
                _champ.AfficherLeMessage("Message", sorte);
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
            _champ.AfficherLeMessage("Erreur", IconeDeMessage.Erreur);
            yield return MiseEnPage();
            Assert.That(Message.worldBound.xMin, Is.GreaterThan(place.xMin));

            _champ.AfficherLeMessage("Aide", IconeDeMessage.Aucune);
            yield return MiseEnPage();
            Assert.That(Icone.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That((Message.worldBound.xMin, Couleur(Message)), Is.EqualTo((place.xMin, Discret)));
        }

        [UnityTest]
        public IEnumerator L_icone_et_le_compteur_sont_centres_sur_la_premiere_ligne_du_message([Values(1f, 2f)] float police)
        {
            _champ.AfficherLeMessage(Textes.Fr["pseudoAide"], IconeDeMessage.Avertissement);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            var ligne = 24f * police;
            Assert.That(Message.layout.height, Is.GreaterThanOrEqualTo(2f * ligne - 0.5f), "plusieurs lignes");
            foreach (var voisin in new[] { Icone, _champ.Q<Label>(className: "champ__compteur") })
                Assert.That(voisin.worldBound.center.y, Is.EqualTo(Message.worldBound.yMin + ligne / 2f).Within(0.5f), voisin.text);
        }

        [UnityTest]
        public IEnumerator Le_contour_s_epaissit_au_focus_sans_deplacer_ni_le_texte_ni_la_hauteur([Values] bool refus)
        {
            _champ.Saisie.value = "Alex";
            _champ.AfficherLeMessage("Message", refus ? IconeDeMessage.Erreur : IconeDeMessage.Aucune);
            yield return MiseEnPage();
            var contour = _champ.Q(className: "champ__contour");
            var (saisie, texte) = (_champ.Saisie.worldBound, Texte.worldBound);
            Assert.That((contour.resolvedStyle.borderTopWidth, contour.worldBound), Is.EqualTo((1f, saisie)));

            _champ.PrendreLeFocus();
            yield return MiseEnPage();
            Assert.That((contour.resolvedStyle.borderTopWidth, contour.worldBound), Is.EqualTo((2f, saisie)));
            Assert.That((_champ.Saisie.worldBound, Texte.worldBound), Is.EqualTo((saisie, texte)));
        }

        [UnityTest]
        public IEnumerator Le_texte_saisi_garde_sa_place_quand_l_indicateur_parait_au_bord_droit()
        {
            _champ.Saisie.value = "Alexandre-le-1er";
            yield return MiseEnPage();
            var place = Texte.worldBound;

            _champ.EnCours = true;
            yield return MiseEnPage();
            var (saisie, indicateur) = (_champ.Saisie.worldBound, _champ.Q<Indicateur>());
            Assert.That(Texte.worldBound, Is.EqualTo(place));
            Assert.That(indicateur.layout.size, Is.EqualTo(new Vector2(24f, 24f)));
            Assert.That(Vector2.Distance(indicateur.worldBound.center, new Vector2(saisie.xMax - 24f, saisie.center.y)), Is.LessThan(1f));
            Assert.That(place.xMax, Is.LessThanOrEqualTo(saisie.xMax - 36f), "le texte s'arrête avant l'indicateur");

            _champ.EnCours = false;
            yield return MiseEnPage();
            Assert.That(_champ.Q<Indicateur>(), Is.Null);
            Assert.That(Texte.worldBound, Is.EqualTo(place));
        }

        // Le champ du code réécrit la frappe sans lever de second changement.
        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_valeur_affichee_et_non_la_frappe_brute()
        {
            var (hierarchie, code) = (new AccessibilityHierarchy(), new ChampDuCode(Textes.Fr));
            Calques[Calque.Ecran].Add(code);
            code.AjouterA(hierarchie);
            code.Saisie.value = "k7m";
            yield return null;
            Assert.That((code.Saisie.value, hierarchie.rootNodes[0].value), Is.EqualTo(("K7M", "K7M")));
        }

        // type-mono (spec UX §1.2, §1.7) : 24 / 30, tout caractère à la même chasse, de 0,60 em plus 0,30 em d'interlettrage.
        [UnityTest]
        public IEnumerator Le_code_se_saisit_en_chasse_fixe_interlettree([Values(1f, 2f)] float police)
        {
            var code = new ChampDuCode(Textes.Fr);
            Calques[Calque.Ecran].Add(code);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            var saisie = code.Q<TextElement>(className: "unity-text-element--inner-input-field-component");
            Vector2 Mesurer(string texte) => saisie.MeasureTextSize(texte, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            float Largeur(string texte) => Mesurer(texte).x;

            Assert.That((saisie.resolvedStyle.fontSize, Mesurer("K").y), Is.EqualTo((24f * police, 30f * police)));
            Assert.That(Largeur("WWWWWW"), Is.EqualTo(Largeur("JJJJJJ")));
            Assert.That(Largeur("K7MP2Q") - Largeur("K7M"), Is.EqualTo(3f * 0.90f * 24f * police).Within(1.5f));
        }

        static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);
    }
}
