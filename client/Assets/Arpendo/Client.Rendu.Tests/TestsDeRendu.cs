using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Le banc de chaque test de rendu : la pile de calques au thème du jeu, sur l'écran de référence,
    /// un système réglable, et aucun écran tactile.
    /// </summary>
    public abstract class TestsDeRendu
    {
        /// <summary>Le milieu de l'écran.</summary>
        protected static readonly Vector2 Centre = new Vector2(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur) / 2f;

        /// <summary>Les trois tailles d'écran du projet.</summary>
        protected static readonly Vector2Int[] Tailles = { new Vector2Int(360, 800), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

        /// <summary>L'écart entre deux mesures, arrondies au pixel de chaque côté.</summary>
        protected const float Pixel = 1f;

        /// <summary>Une densité où un dp n'est pas un nombre entier de pixels : l'émulateur de 1080 px à 375 dpi (PR #275,
        /// 31 décembre 2026).</summary>
        protected const float DensiteFractionnaire = 375f / 160f;

        /// <summary>Une barre d'état ordinaire d'Android.</summary>
        protected const float BarreDEtat = 24f;

        // Le pas du jeu, 30 images par seconde : une transition passe par autant d'images que sur le téléphone.
        const float DureeDUneImage = 1f / 30f;

        PanneauDeRendu _panneau;
        Touchscreen[] _ecransDuPoste;

        protected FauxSysteme Reglages { get; private set; }

        protected Calques Calques { get; private set; }

        /// <summary>Les pixels d'un dp de l'écran que donne <see cref="Redimensionner"/> : 1, sauf si le test en change.</summary>
        protected float PixelsParDp { get; set; }

        [SetUp]
        public void Ouvrir()
        {
            // Celui d'un PC tactile, ou de la vue Simulator, dirait levés les doigts que simulent les tests.
            _ecransDuPoste = InputSystem.devices.OfType<Touchscreen>().ToArray();
            foreach (var ecran in _ecransDuPoste)
                InputSystem.RemoveDevice(ecran);
            PixelsParDp = 1f;
            _panneau = new PanneauDeRendu();
            Reglages = new FauxSysteme();
            Reglages.Appliquer();
            Calques = new Calques();
            _panneau.Racine.Add(Calques);
        }

        [TearDown]
        public void Fermer()
        {
            Reglages.Dispose();
            _panneau.Dispose();
            foreach (var ecran in _ecransDuPoste)
                InputSystem.AddDevice(ecran);
        }

        /// <summary>Donne à l'écran une autre taille, en dp, sûre jusqu'aux bords ; <see cref="Regler"/> la fait lire.</summary>
        protected void Redimensionner(Vector2Int taille)
        {
            var ecran = Vector2Int.RoundToInt((Vector2)taille * PixelsParDp);
            _panneau.Redimensionner(ecran, PixelsParDp);
            (Reglages.TailleDeLEcran, Reglages.ZoneSure) = (ecran, new Rect(Vector2.zero, ecran));
        }

        /// <summary>Règle le système, puis laisse la mise en page le suivre.</summary>
        protected IEnumerator Regler(Action<FauxSysteme> reglage)
        {
            reglage(Reglages);
            Reglages.Appliquer();
            yield return MiseEnPage();
        }

        /// <summary>Met en page un écran de cette taille, sous une barre d'état, la police à cette échelle.</summary>
        protected virtual IEnumerator Montrer(Vector2Int taille, float echelle = 1f, bool clavier = false)
        {
            Redimensionner(taille);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure, systeme.HauteurDuClavier) =
                (echelle, new Rect(0f, 0f, systeme.TailleDeLEcran.x, systeme.TailleDeLEcran.y - BarreDEtat * PixelsParDp), clavier ? Clavier(taille) * PixelsParDp : 0f));
            yield return MiseEnPage();
            yield return MiseEnPage();
        }

        /// <summary>La hauteur du clavier logiciel, à proportion de celle d'un écran de cette taille.</summary>
        protected static float Clavier(Vector2Int taille) => PanneauDeRendu.Clavier / PanneauDeRendu.Hauteur * taille.y;

        // Deux passes : un écran élargi ne prend les tailles de son palier qu'à la mise en page d'après.
        protected static IEnumerator MiseEnPage()
        {
            yield return null;
            yield return null;
        }

        /// <summary>Ce que montre l'écran à la dernière image rendue ; à détruire.</summary>
        protected Texture2D Photographier()
        {
            var ecran = _panneau.Texture;
            var image = new Texture2D(ecran.width, ecran.height, TextureFormat.RGB24, mipChain: false);
            RenderTexture.active = ecran;
            image.ReadPixels(new Rect(0f, 0f, ecran.width, ecran.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            return image;
        }

        /// <summary>Laisse <see cref="ZoneSure"/> relire la hauteur du clavier, puis la mise en page la suivre.</summary>
        protected IEnumerator SuiviDuClavier()
        {
            yield return Attendre(0.05f);
            yield return MiseEnPage();
        }

        /// <summary>Attend la fin d'une transition <c>motion-base</c>.</summary>
        protected IEnumerator FinDeTransition() => Attendre(0.4f);

        /// <summary>Fait passer ce temps à l'horloge du panneau, image par image, sans l'attendre : ses transitions
        /// et son planificateur le voient passer. <see cref="Time"/> n'en compte rien.</summary>
        protected IEnumerator Attendre(float secondes)
        {
            // Ce qui vient de changer ne part qu'à l'image d'après.
            yield return null;
            // Le temps réel des images compte dans l'attente : une image lente ne l'allonge pas.
            for (var fin = _panneau.Heure + secondes; _panneau.Heure < fin;)
            {
                _panneau.Avancer(DureeDUneImage);
                yield return null;
            }
        }

        /// <summary>L'application revient d'une autre. Seul le moteur lève l'événement ; ici, sa réflexion.</summary>
        protected static void RendreLeFocusALApplication() =>
            ((Action<bool>)typeof(Application).GetField(nameof(Application.focusChanged), BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))?.Invoke(true);

        /// <summary>Attend que ce qui vient de paraître entende les doigts (<c>DoubleAppui</c>).</summary>
        protected static IEnumerator SurditePassee()
        {
            yield return new WaitForSecondsRealtime(0.6f);
        }

        /// <summary>Vérifie qu'un élément est entier dans la fenêtre du défilement qui le porte.</summary>
        protected static void VerifierVisible(VisualElement element)
        {
            var (cadre, fenetre) = (element.worldBound, element.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound);
            Assert.That(cadre.yMin >= fenetre.yMin - Pixel && cadre.yMax <= fenetre.yMax + Pixel, Is.True, $"{element}, {cadre}, sort de {fenetre}");
        }

        /// <summary>Les libellés que le lecteur d'écran lit, dans l'ordre.</summary>
        protected static IEnumerable<string> Lus(AccessibilityHierarchy hierarchie) =>
            hierarchie.rootNodes.Where(noeud => noeud.isActive).Select(noeud => noeud.label);

        /// <summary>La couleur affichée d'un texte ou d'une icône, <c>RRGGBB</c>.</summary>
        protected static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);

        /// <summary>La couleur d'une variable USS que lit une surface dessinée, <c>RRGGBB</c>, ou <c>null</c>.</summary>
        protected static string Couleur(VisualElement element, string variable) =>
            element.customStyle.TryGetValue(new CustomStyleProperty<Color>(variable), out var couleur) ? ColorUtility.ToHtmlStringRGB(couleur) : null;
    }
}
