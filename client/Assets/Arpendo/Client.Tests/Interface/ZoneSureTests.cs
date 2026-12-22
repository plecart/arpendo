using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Les marges de la zone sûre (spec UX §2.3).</summary>
    public class ZoneSureTests
    {
        // Un écran de 1080 × 2400 px à 3 px par unité : 120 px d'encoche en haut, 60 px de gestes en bas.
        [Test]
        public void Les_marges_sont_en_unites_du_panneau_et_l_origine_du_systeme_en_bas()
        {
            Assert.That(ZoneSure.Marges(new Rect(30f, 60f, 1035f, 2220f), new Vector2(1080f, 2400f), pixelsParUnite: 3f),
                Is.EqualTo((40f, 5f, 20f, 10f)));
        }

        // Pas encore mis en page, le panneau n'a pas d'échelle : aucune marge ne se calcule sur elle.
        [Test]
        public void Avant_la_mise_en_page_aucune_marge_n_est_posee()
        {
            var zone = new ZoneSure();
            using var panneau = new PanneauDeTest(zone);
            Assert.That(zone.style.paddingTop.keyword, Is.EqualTo(UnityEngine.UIElements.StyleKeyword.Null));
        }
    }
}
