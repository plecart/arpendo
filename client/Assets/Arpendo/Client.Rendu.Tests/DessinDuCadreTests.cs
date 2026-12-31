using System.Collections;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Le contour du cadre de l'écran Jeu, tel qu'il se dessine (spec UX §7.1). Sans carte graphique, comme au palier 1 de
    /// <c>just test-unity</c>, il s'ignore.
    /// </summary>
    public class DessinDuCadreTests : TestsDeRendu
    {
        const string Carte = "FF00FF";

        Texture2D _image;

        [SetUp]
        public void Installer()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Rien ne se rend sans carte graphique (client/README.md, « Tests »).");
            var carte = new VisualElement { style = { backgroundColor = Color.magenta } };
            carte.AddToClassList("calque");
            Calques[Calque.Ecran].Add(carte);
            CadreDEssai.Poser(Calques, Textes.Fr);
        }

        [TearDown]
        public void Ranger() => Object.DestroyImmediate(_image);

        string Vu(float x, float y) => ColorUtility.ToHtmlStringRGB(_image.GetPixel((int)x, _image.height - 1 - (int)y));

        // Les coins rentrants laissent du cadre dans l'angle, les saillants de la carte ; la nuit, un trait de 1 dp suit tout
        // le bord, juste en dedans.
        [UnityTest]
        public IEnumerator Le_cadre_entoure_la_carte_de_coins_tournes_vers_l_interieur([Values] bool sombre, [Values(1f, 2f)] float police)
        {
            yield return Regler(systeme => (systeme.ModeSombre, systeme.EchelleDePolice) = (sombre, police));
            _image = Photographier();

            var (cadre, trait) = sombre ? ("173F21", "7FA386") : ("123D1E", "123D1E");
            var haut = Calques.Q<CadreDuHaut>().worldBound.yMax;
            var bas = Calques.Q<CadreDuBas>().worldBound.yMin;
            var empile = police == 2f;
            var finDuScore = Mathf.Max(Calques.Q(className: "cadre__partie--score").worldBound.xMax, empile ? Calques.Q(className: "cadre__partie--temps").worldBound.xMax : 0f);

            foreach (var (x, y) in new[] { (180f, 5f), (2f, haut + 1f), (finDuScore + 1f, 30f), (357f, empile ? 30f : haut + 1f), (2f, bas - 3f), (357f, bas - 3f), (180f, 795f) })
                Assert.That(Vu(x, y), Is.EqualTo(cadre), $"du cadre en {x}, {y}");
            foreach (var (x, y) in new[] { (finDuScore + 25f, 30f), (18f, haut + 3f), (finDuScore - 2f, haut - 2f), (180f, 400f), (18f, bas - 3f), (341f, bas - 3f) })
                Assert.That(Vu(x, y), Is.EqualTo(Carte), $"de la carte en {x}, {y}");
            foreach (var (x, y) in new[] { (finDuScore + 25f, 27f), (30f, haut - 1f), (180f, bas) })
                Assert.That(Vu(x, y), Is.EqualTo(trait), $"du trait en {x}, {y}");
        }
    }
}
