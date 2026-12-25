using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'attribution Mapbox, mise en page (spec UX §7.0, et §1.4, « L'exception »).</summary>
    public class AttributionTests : TestsDeRendu
    {
        readonly List<string> _ouvertes = new List<string>();
        Texture2D _logo;
        VueDeLAttribution _vue;

        [SetUp]
        public void Poser()
        {
            _ouvertes.Clear();
            // Les dimensions du logo du SDK.
            _logo = new Texture2D(254, 63);
            _vue = new VueDeLAttribution(Textes.Fr, _logo, _ouvertes.Add);
            Calques[Calque.Attribution].Add(_vue);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        Rect Plaque => _vue.Plaque.worldBound;

        List<Bouton> Liens => _vue.Query<Bouton>().ToList();

        // 24 dp de barre de gestes : elle est au bas de la zone sûre, et non de l'écran.
        [UnityTest]
        public IEnumerator Elle_tient_sur_une_ligne_de_32_dp_tout_en_bas_de_la_zone_sure()
        {
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, 360f, 776f));

            Assert.That(_vue.Plaque.layout.height, Is.EqualTo(32f));
            Assert.That(Plaque.yMax, Is.EqualTo(776f));
            Assert.That(Plaque.xMin, Is.EqualTo(16f));
            Assert.That(Plaque.xMax, Is.LessThanOrEqualTo(344f));
            Assert.That(Liens.Select(lien => lien.worldBound.y).Distinct().Count(), Is.EqualTo(1), "une ligne");
        }

        [UnityTest]
        public IEnumerator Les_liens_gardent_leur_zone_tactile_et_leur_ecart_a_toute_echelle([Values(1f, 1.3f, 2f)] float echelle)
        {
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);

            Assert.That(Plaque.xMax, Is.LessThanOrEqualTo(344f));
            Assert.That(Liens.Count, Is.EqualTo(3));
            foreach (var lien in Liens.Select(lien => lien.worldBound))
            {
                Assert.That(lien.height, Is.GreaterThanOrEqualTo(32f));
                Assert.That((lien.yMin >= Plaque.yMin, lien.yMax <= Plaque.yMax), Is.EqualTo((true, true)), "sur la plaque");
            }
            foreach (var (un, autre) in Liens.Zip(Liens.Skip(1), (un, autre) => (un.worldBound, autre.worldBound)))
                Assert.That(Mathf.Max(autre.xMin - un.xMax, autre.yMin - un.yMax), Is.GreaterThanOrEqualTo(8f));
        }

        [UnityTest]
        public IEnumerator Le_logo_garde_ses_proportions_sans_teinte()
        {
            yield return MiseEnPage();

            var logo = _vue.Q<Image>();
            Assert.That(logo.image, Is.SameAs(_logo));
            Assert.That(logo.tintColor, Is.EqualTo(Color.white));
            Assert.That(logo.scaleMode, Is.EqualTo(ScaleMode.ScaleToFit));
            Assert.That(logo.layout.width * 63f / 254f, Is.EqualTo(12f).Within(0.5f), "sa hauteur à cette largeur");
        }

        [UnityTest]
        public IEnumerator Le_toucher_s_arrete_a_la_plaque_et_passe_a_cote()
        {
            yield return MiseEnPage();

            Assert.That(Calques.panel.Pick(_vue.Q<Image>().worldBound.center), Is.SameAs(_vue.Plaque));
            Assert.That(Calques.panel.Pick(new Vector2(180f, Plaque.yMin - 1f)), Is.Null);
            Assert.That(Calques.panel.Pick(new Vector2(8f, Plaque.center.y)), Is.Null);
        }

        [UnityTest]
        public IEnumerator Chaque_lien_a_son_noeud_et_ouvre_son_adresse()
        {
            var hierarchie = new AccessibilityHierarchy();
            _vue.AjouterA(hierarchie);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "© Mapbox", "© OpenStreetMap", "Improve this map" }));

            foreach (var lien in Liens)
                lien.Appuyer();
            Assert.That(_ouvertes, Is.EqualTo(new[]
            {
                "https://www.mapbox.com/about/maps",
                "https://www.openstreetmap.org/copyright",
                "https://apps.mapbox.com/feedback/",
            }));
        }
    }
}
