using System.Collections;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arpendo.Carte.Tests
{
    /// <summary>
    /// Une carte sans SDK ni jeton, rendue hors écran : les vrais matériaux de <see cref="ReglagesCarte"/>, sur des formes
    /// posées à la main. Sans carte graphique, comme au palier 1 de <c>just test-unity</c>, ses tests s'ignorent.
    /// </summary>
    public abstract class BancDeLaCarte : TestsDeRendu
    {
        RenderTexture _ecran;
        Texture2D _image;
        GameObject _scene;

        protected ReglagesCarte Materiaux { get; private set; }

        protected Camera Oeil { get; private set; }

        /// <summary>Les pixels de l'image par dp de la vue.</summary>
        protected virtual int PixelsParDp => 1;

        [SetUp]
        public void Installer()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Rien ne se rend sans carte graphique (client/README.md, « Tests »).");
            Materiaux = Resources.Load<ReglagesCarte>(nameof(ReglagesCarte));
            _ecran = new RenderTexture(PanneauDeRendu.Largeur * PixelsParDp, PanneauDeRendu.Hauteur * PixelsParDp, 24) { antiAliasing = 4 };
            _image = new Texture2D(_ecran.width, _ecran.height, TextureFormat.RGB24, mipChain: false);
            _scene = new GameObject("Scène");
            Oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();
            Oeil.targetTexture = _ecran;
            FondDeLaCamera.Suivre(Calques, Oeil);
            FondDeCarte.Suivre(Calques);
        }

        [TearDown]
        public void Ranger()
        {
            if (_scene == null)
                return;
            Object.DestroyImmediate(_scene);
            Object.DestroyImmediate(Oeil.gameObject);
            Object.DestroyImmediate(_ecran);
            Object.DestroyImmediate(_image);
        }

        /// <summary>Un objet de la scène, qui disparaît avec elle.</summary>
        protected T Ajouter<T>() where T : Component
        {
            var objet = new GameObject(typeof(T).Name);
            objet.transform.SetParent(_scene.transform);
            return objet.AddComponent<T>();
        }

        /// <summary>Un des matériaux de <see cref="ReglagesCarte"/>, par son nom : le SDK garde les siens dans ses
        /// couches.</summary>
        protected static Material Matiere(string nom) => Resources.FindObjectsOfTypeAll<Material>()
            .Single(materiau => materiau.name == nom && materiau.shader.name.StartsWith("Arpendo/"));

        /// <summary>Un rectangle plat, à cette hauteur, ou un bloc posé au sol s'il a une épaisseur.</summary>
        /// <param name="taille">Sa largeur, son épaisseur et sa profondeur, en unités du monde.</param>
        protected void Poser(Material materiau, Vector3 centre, Vector3 taille)
        {
            var plat = taille.y == 0f;
            var forme = GameObject.CreatePrimitive(plat ? PrimitiveType.Plane : PrimitiveType.Cube);
            forme.transform.SetParent(_scene.transform);
            // Un plan de Unity a dix unités de côté.
            forme.transform.localScale = plat ? taille / 10f + Vector3.up : taille;
            forme.transform.position = centre + Vector3.up * taille.y / 2f;
            forme.GetComponent<Renderer>().sharedMaterial = materiau;
        }

        /// <summary>Laisse la scène se mettre à jour, puis la rend.</summary>
        protected IEnumerator Rendre()
        {
            yield return MiseEnPage();
            Oeil.Render();
            RenderTexture.active = _ecran;
            _image.ReadPixels(new Rect(0, 0, _ecran.width, _ecran.height), 0, 0);
            _image.Apply();
            RenderTexture.active = null;
        }

        /// <summary>La couleur que montre la dernière image à ce point du monde.</summary>
        protected Color32 Vu(Vector3 point)
        {
            var place = Oeil.WorldToScreenPoint(point);
            return _image.GetPixel((int)place.x, (int)place.y);
        }

        /// <summary>La dernière image, entière.</summary>
        protected Color32[] Image() => _image.GetPixels32();

        protected static Color Hexadecimale(string couleur)
        {
            ColorUtility.TryParseHtmlString(couleur, out var lue);
            return lue;
        }

        protected static void Attendre(Color32 vue, Color attendue, string quoi, int tolerance = 0)
        {
            var (a, v) = ((Color32)attendue, vue);
            Assert.That(Mathf.Max(Mathf.Abs(a.r - v.r), Mathf.Abs(a.g - v.g), Mathf.Abs(a.b - v.b)), Is.LessThanOrEqualTo(tolerance),
                $"{quoi} : #{ColorUtility.ToHtmlStringRGB(vue)} au lieu de #{ColorUtility.ToHtmlStringRGB(attendue)}");
        }
    }
}
