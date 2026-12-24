using System.Collections;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'icône du message et l'indicateur d'un champ de saisie, mis en page (spec UX §4.1).</summary>
    public class ChampDeSaisieTests : TestsDeRendu
    {
        // Les couleurs du mode clair (spec UX §1.5) : on-surface-muted, accent, danger, warning.
        const string Discret = "5C6157", Accent = "123D1E", Danger = "B3261E", Alerte = "7A4F00";

        ChampDuPseudo _champ;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_champ = new ChampDuPseudo());

        Icone Icone => _champ.Q<Icone>();

        Label Message => _champ.Q<Label>(className: "champ__message");

        [UnityTest]
        public IEnumerator Chaque_sorte_de_message_a_son_icone_et_ses_couleurs()
        {
            foreach (var (sorte, glyphe, icone, message) in new[]
            {
                (IconeDuChoix.Valide, Interface.Icone.Valide, Accent, Accent),
                (IconeDuChoix.Erreur, Interface.Icone.Invalide, Danger, Danger),
                (IconeDuChoix.Avertissement, Interface.Icone.Avertissement, Alerte, Discret),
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
            _champ.AfficherLeMessage("Erreur", IconeDuChoix.Erreur);
            yield return MiseEnPage();
            Assert.That(Message.worldBound.xMin, Is.GreaterThan(place.xMin));

            _champ.AfficherLeMessage("Aide", IconeDuChoix.Aucune);
            yield return MiseEnPage();
            Assert.That(Icone.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That((Message.worldBound.xMin, Couleur(Message)), Is.EqualTo((place.xMin, Discret)));
        }

        [UnityTest]
        public IEnumerator Le_texte_saisi_garde_sa_place_quand_l_indicateur_parait_au_bord_droit()
        {
            _champ.Saisie.value = "Alexandre-le-1er";
            yield return MiseEnPage();
            var texte = _champ.Saisie.Q<TextElement>(className: "unity-text-element--inner-input-field-component");
            var place = texte.worldBound;

            _champ.EnCours = true;
            yield return MiseEnPage();
            var (saisie, indicateur) = (_champ.Saisie.worldBound, _champ.Q<Indicateur>());
            Assert.That(texte.worldBound, Is.EqualTo(place));
            Assert.That(indicateur.layout.size, Is.EqualTo(new Vector2(24f, 24f)));
            Assert.That(Vector2.Distance(indicateur.worldBound.center, new Vector2(saisie.xMax - 24f, saisie.center.y)), Is.LessThan(1f));
            Assert.That(place.xMax, Is.LessThanOrEqualTo(saisie.xMax - 36f), "le texte s'arrête avant l'indicateur");

            _champ.EnCours = false;
            yield return MiseEnPage();
            Assert.That(_champ.Q<Indicateur>(), Is.Null);
            Assert.That(texte.worldBound, Is.EqualTo(place));
        }

        static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);
    }
}
