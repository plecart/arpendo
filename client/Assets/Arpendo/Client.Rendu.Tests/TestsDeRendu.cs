using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Une barre d'état ordinaire d'Android.</summary>
        protected const float BarreDEtat = 24f;

        // Le pas du jeu, 30 images par seconde : une transition passe par autant d'images que sur le téléphone.
        const float DureeDUneImage = 1f / 30f;

        PanneauDeRendu _panneau;
        Touchscreen[] _ecransDuPoste;

        protected FauxSysteme Reglages { get; private set; }

        protected Calques Calques { get; private set; }

        [SetUp]
        public void Ouvrir()
        {
            // Celui d'un PC tactile, ou de la vue Simulator, dirait levés les doigts que simulent les tests.
            _ecransDuPoste = InputSystem.devices.OfType<Touchscreen>().ToArray();
            foreach (var ecran in _ecransDuPoste)
                InputSystem.RemoveDevice(ecran);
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

        /// <summary>Donne à l'écran une autre taille, sûre jusqu'aux bords ; <see cref="Regler"/> la fait lire.</summary>
        protected void Redimensionner(Vector2Int taille)
        {
            _panneau.Redimensionner(taille);
            (Reglages.TailleDeLEcran, Reglages.ZoneSure) = (taille, new Rect(Vector2.zero, taille));
        }

        /// <summary>Règle le système, puis laisse la mise en page le suivre.</summary>
        protected IEnumerator Regler(Action<FauxSysteme> reglage)
        {
            reglage(Reglages);
            Reglages.Appliquer();
            yield return MiseEnPage();
        }

        // Deux passes : un écran élargi ne prend les tailles de son palier qu'à la mise en page d'après.
        protected static IEnumerator MiseEnPage()
        {
            yield return null;
            yield return null;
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

        /// <summary>Les libellés que le lecteur d'écran lit, dans l'ordre.</summary>
        protected static IEnumerable<string> Lus(AccessibilityHierarchy hierarchie) =>
            hierarchie.rootNodes.Where(noeud => noeud.isActive).Select(noeud => noeud.label);

        /// <summary>La couleur affichée d'un texte ou d'une icône, <c>RRGGBB</c>.</summary>
        protected static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);
    }
}
