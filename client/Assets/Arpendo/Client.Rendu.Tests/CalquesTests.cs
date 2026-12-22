using System.Collections;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La pile de calques et la zone sûre, mises en page (spec UX §2.2, §2.3).</summary>
    public class CalquesTests
    {
        static readonly Vector2 Centre = new Vector2(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur) / 2f;

        PanneauDeRendu _panneau;
        FauxSysteme _systeme;
        Calques _calques;

        [SetUp]
        public void Ouvrir()
        {
            _panneau = new PanneauDeRendu();
            _systeme = new FauxSysteme();
            _systeme.Appliquer();
            _calques = new Calques();
            _panneau.Racine.Add(_calques);
        }

        [TearDown]
        public void Fermer()
        {
            _systeme.Dispose();
            _panneau.Dispose();
        }

        [UnityTest]
        public IEnumerator Un_calque_couvre_l_ecran_et_celui_du_plus_haut_rang_prend_le_toucher()
        {
            yield return null;
            Assert.That(_calques.panel.Pick(Centre), Is.Null, "des calques vides laissent passer le toucher");

            foreach (var calque in new[] { Calque.Bloquant, Calque.Ecran, Calque.Modale, Calque.Bandeau })
            {
                var contenu = new VisualElement { name = calque.ToString() };
                contenu.AddToClassList("calque");
                _calques[calque].Add(contenu);
            }
            yield return null;
            Assert.That(_calques[Calque.Bloquant].worldBound, Is.EqualTo(new Rect(0f, 0f, 2f * Centre.x, 2f * Centre.y)));
            Assert.That(Touche(), Is.EqualTo(nameof(Calque.Bloquant)));

            _calques[Calque.Bloquant].style.display = DisplayStyle.None;
            yield return null;
            Assert.That(Touche(), Is.EqualTo(nameof(Calque.Modale)));
        }

        // Une encoche de 40 px en haut, une barre de gestes de 24 px en bas.
        [UnityTest]
        public IEnumerator La_zone_sure_ecarte_le_contenu_des_barres_du_systeme_et_les_suit()
        {
            var contenu = new VisualElement { style = { flexGrow = 1f } };
            var zone = new ZoneSure();
            zone.Add(contenu);
            _calques[Calque.Ecran].Add(zone);
            yield return null;
            Assert.That(contenu.worldBound, Is.EqualTo(new Rect(0f, 0f, 360f, 800f)));

            _systeme.ZoneSure = new Rect(0f, 24f, 360f, 736f);
            _systeme.Appliquer();
            yield return null;
            Assert.That(contenu.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 736f)));
        }

        string Touche() => ((VisualElement)_calques.panel.Pick(Centre))?.name;
    }
}
