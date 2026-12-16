using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>
    /// Le passage du panneau à l'écran, où se mesurent le cadre d'un nœud d'accessibilité et la
    /// zone sûre.
    /// </summary>
    public class EcranTests
    {
        [Test]
        public void Un_cadre_du_panneau_se_mesure_en_pixels_d_ecran()
        {
            Assert.That(Ecran.VersLEcran(new Rect(10f, 20f, 30f, 40f), pixelsParUnite: 2f), Is.EqualTo(new Rect(20f, 40f, 60f, 80f)));
        }

        [Test]
        public void Hors_d_un_panneau_le_cadre_est_vide()
        {
            Assert.That(Ecran.CadreALEcran(new VisualElement()), Is.EqualTo(Rect.zero));
        }
    }
}
