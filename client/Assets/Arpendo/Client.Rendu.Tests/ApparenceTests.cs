using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le thème appliqué à un panneau : le mode, les durées et l'échelle de police.</summary>
    public class ApparenceTests : TestsDeRendu
    {
        // Le texte d'un champ lit --on-surface par Champs.uss : #1A1D18 en clair, #EDEAE0 en sombre
        // (spec UX §1.5).
        [UnityTest]
        public IEnumerator Le_mode_suit_le_systeme_sans_recreer_la_vue()
        {
            var saisie = new TextField();
            saisie.AddToClassList("champ__saisie");
            Calques[Calque.Ecran].Add(saisie);
            var texte = saisie.Q(className: TextField.inputUssClassName);
            yield return null;
            Assert.That(ColorUtility.ToHtmlStringRGB(texte.resolvedStyle.color), Is.EqualTo("1A1D18"));

            yield return Regler(systeme => systeme.UiMode = FauxSysteme.DeNuit);
            Assert.That(ColorUtility.ToHtmlStringRGB(texte.resolvedStyle.color), Is.EqualTo("EDEAE0"));
        }

        // La spec UX §1.2 : 16 / 24 pour type-body, 14 / 20 pour type-label, 24 / 30 pour type-title.
        [UnityTest]
        public IEnumerator Une_ligne_a_l_interligne_de_son_jeton_et_double_a_200_pour_cent(
            [Values("type-body 24", "type-label 20", "type-title 30")] string cas)
        {
            var texte = new Label("Réessayer");
            texte.AddToClassList(cas.Split(' ').First());
            texte.style.alignSelf = Align.FlexStart;
            EchelleDePolice.Suivre(texte);
            Calques[Calque.Ecran].Add(texte);
            var interligne = float.Parse(cas.Split(' ').Last());
            yield return null;
            Assert.That(texte.contentRect.height, Is.EqualTo(interligne).Within(0.5f));

            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            Assert.That(texte.contentRect.height, Is.EqualTo(2f * interligne).Within(0.5f));
        }
    }
}
