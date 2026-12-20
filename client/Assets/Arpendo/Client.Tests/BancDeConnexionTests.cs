using Arpendo.Client.Banc;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests
{
    public class BancDeConnexionTests
    {
        // Un écran de 1 000 px de haut, une zone sûre qui en retire 100 en haut et 50 en bas.
        static readonly Rect ZoneSure = new Rect(20f, 50f, 600f, 850f);
        const float HauteurEcran = 1000f;

        [Test]
        public void Le_banc_occupe_la_moitie_basse_de_la_zone_sure()
        {
            var zone = BancDeConnexion.Zone(ZoneSure, HauteurEcran, 1f);

            // Le haut de la zone sûre est à 100 px du haut de l'écran : la moitié basse commence à
            // 100 + 425 = 525, et s'arrête au bas de la zone sûre, à 950.
            Assert.That(zone, Is.EqualTo(new Rect(20f, 525f, 600f, 425f)));
        }

        [Test]
        public void La_zone_se_compte_en_unites_d_IMGUI()
        {
            var zone = BancDeConnexion.Zone(ZoneSure, HauteurEcran, 2f);

            Assert.That(zone, Is.EqualTo(new Rect(10f, 262.5f, 300f, 212.5f)));
        }
    }
}
