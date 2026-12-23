using System.Collections;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le fond de la caméra, aux couleurs de <c>surface-dim</c> (spec UX §1.5).</summary>
    public class FondDeLaCameraTests : TestsDeRendu
    {
        Camera _camera;

        [SetUp]
        public void PoserLaCamera() => _camera = new GameObject("Caméra").AddComponent<Camera>();

        [TearDown]
        public void RetirerLaCamera() => Object.DestroyImmediate(_camera.gameObject);

        [UnityTest]
        public IEnumerator La_camera_s_efface_sur_la_couleur_unie_du_mode_et_le_suit()
        {
            FondDeLaCamera.Suivre(Calques, _camera);
            yield return MiseEnPage();
            Assert.That(_camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(ColorUtility.ToHtmlStringRGB(_camera.backgroundColor), Is.EqualTo("F1EDE2"));

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(ColorUtility.ToHtmlStringRGB(_camera.backgroundColor), Is.EqualTo("101310"));

            yield return Regler(systeme => systeme.ModeSombre = false);
            Assert.That(ColorUtility.ToHtmlStringRGB(_camera.backgroundColor), Is.EqualTo("F1EDE2"));
        }
    }
}
