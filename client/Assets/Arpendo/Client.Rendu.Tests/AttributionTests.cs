using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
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
        CameraDeCarte _camera;
        VueDeLAttribution _vue;

        [SetUp]
        public void Poser()
        {
            _ouvertes.Clear();
            // Les dimensions du logo du SDK.
            _logo = new Texture2D(254, 63);
            _camera = CameraDEssai.Creer();
            var surface = new SurfaceDeLaCarte(_camera);
            Calques[Calque.Ecran].Add(surface);
            _vue = new VueDeLAttribution(Textes.Fr, _logo, surface, _ouvertes.Add);
            Calques[Calque.Attribution].Add(_vue);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        Rect Plaque => _vue.Plaque.worldBound;

        List<Bouton> Liens => _vue.Query<Bouton>().ToList();

        IPanel Panneau => Calques.panel;

        // « © OpenStreetMap », assez large pour y glisser de 23 dp.
        Vector2 SurLeLien => Liens[1].worldBound.min + new Vector2(8f, 16f);

        // Le logo, sur la plaque et hors des liens.
        Vector2 SurLaPlaque => _vue.Q<Image>().worldBound.min + new Vector2(8f, 16f);

        List<Bouton> Presses => _vue.Query<Bouton>().Active().ToList();

        // Une barre de gestes de 24 dp laisse 30 dp sous la plaque, une barre à boutons de 48 dp sa hauteur seule.
        [UnityTest]
        public IEnumerator Elle_tient_sur_une_ligne_de_32_dp_au_dessus_de_la_barre_et_a_30_dp_du_bord([Values(24f, 48f)] float barre)
        {
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, barre, 360f, 800f - barre));

            Assert.That(_vue.Plaque.layout.height, Is.EqualTo(32f));
            Assert.That(Plaque.yMax, Is.EqualTo(barre == 24f ? 770f : 752f));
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

        // Barres du système masquées : la zone sûre descend jusqu'au bord.
        [UnityTest]
        public IEnumerator Le_logo_et_les_liens_sont_hors_des_coins_arrondis(
            [ValueSource(nameof(Ecrans))] Vector2Int ecran,
            [Values(1f, 2f)] float police,
            [Values(null, 48f, 80f)] float? rayon)
        {
            Redimensionner(ecran);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.RayonDesCoins) = (police, rayon));

            Assert.That(Calques.worldBound.size, Is.EqualTo((Vector2)ecran), "la taille rendue");
            var contenus = Liens.Prepend<VisualElement>(_vue.Q<Image>()).Select(element => element.worldBound).ToList();
            Assert.That(contenus.Count, Is.EqualTo(4));
            foreach (var contenu in contenus)
            {
                Assert.That((contenu.xMin >= 0f, contenu.yMin >= 0f, contenu.xMax <= ecran.x), Is.EqualTo((true, true, true)), "entier dans l'écran");
                Assert.That(ecran.y - contenu.yMax, Is.GreaterThanOrEqualTo(30f), "au bord du bas");
                Assert.That(EcartALArc(contenu, ecran, rayon ?? 48f), Is.GreaterThanOrEqualTo(8f), "à l'arc");
            }
        }

        // Un écran à 2 px par dp : 160 px de rayon en font 80 dp.
        [UnityTest]
        public IEnumerator Le_rayon_des_coins_se_lit_en_pixels()
        {
            yield return Regler(systeme => (systeme.TailleDeLEcran, systeme.ZoneSure, systeme.RayonDesCoins) = (new Vector2(720f, 1600f), new Rect(0f, 0f, 720f, 1600f), 160f));

            Assert.That(Plaque.yMax, Is.EqualTo(753f).Within(0.1f));
        }

        // Les tailles où tout écran se regarde (spec UX §0).
        static readonly Vector2Int[] Ecrans = { new Vector2Int(360, 800), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

        // L'écart à l'arc des deux coins du bas, négatif au-delà. Un cadre s'en approche le plus par son coin bas ;
        // au-dessus de l'arc, ou entre les deux, c'est l'écart au bord qui compte.
        static float EcartALArc(Rect contenu, Vector2Int ecran, float rayon)
        {
            var sousLeCentre = contenu.yMax - (ecran.y - rayon);
            var versLeCote = Mathf.Max(rayon - contenu.xMin, contenu.xMax - (ecran.x - rayon));
            return rayon - new Vector2(Mathf.Max(0f, versLeCote), Mathf.Max(0f, sousLeCentre)).magnitude;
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
            Assert.That(Calques.panel.Pick(new Vector2(180f, Plaque.yMin - 1f)), Is.InstanceOf<SurfaceDeLaCarte>());
            Assert.That(Calques.panel.Pick(new Vector2(8f, Plaque.center.y)), Is.InstanceOf<SurfaceDeLaCarte>());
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

        [UnityTest]
        public IEnumerator Un_tap_sur_un_lien_l_ouvre_et_sur_la_plaque_ne_fait_rien()
        {
            yield return MiseEnPage();

            Doigt.Glisser(Panneau, SurLeLien, SurLeLien + new Vector2(23f, 0f));
            Doigt.Lever(Panneau, SurLeLien + new Vector2(23f, 0f));
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://www.openstreetmap.org/copyright" }));

            Doigt.Glisser(Panneau, SurLaPlaque, SurLaPlaque + new Vector2(23f, 0f));
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.SameAs(_vue.Plaque));
            Doigt.Lever(Panneau, SurLaPlaque + new Vector2(23f, 0f));
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Null);
            Assert.That((_ouvertes.Count, _camera.Etat), Is.EqualTo((1, EtatDeCamera.Suivi)));

            // Posé ailleurs, il ne fait que passer.
            Doigt.Bouger(Panneau, SurLaPlaque + new Vector2(25f, 0f));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        [UnityTest]
        public IEnumerator La_plaque_relache_aussi_la_souris_de_l_editeur()
        {
            yield return MiseEnPage();

            using (var appui = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = SurLaPlaque }))
                Panneau.visualTree.SendEvent(appui);
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.SameAs(_vue.Plaque));
            using (var levee = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = SurLaPlaque }))
                Panneau.visualTree.SendEvent(levee);
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.Null);
        }

        [UnityTest]
        public IEnumerator A_24_dp_un_glissement_va_a_la_carte_et_n_ouvre_rien([Values] bool duLien)
        {
            yield return MiseEnPage();
            var depart = duLien ? SurLeLien : SurLaPlaque;
            Doigt.Poser(Panneau, depart);
            Assert.That(Presses.Contains(Liens[1]), Is.EqualTo(duLien), "pressé à l'appui");

            // Vers le bas, hors du lien et de la plaque : le contrôle suit le doigt qu'il tient.
            Doigt.Bouger(Panneau, depart + new Vector2(0f, 23f));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
            var vue = _camera.Vue;
            Doigt.Bouger(Panneau, depart + new Vector2(0f, 24f));
            Assert.That((_camera.Etat, _camera.Vue), Is.EqualTo((EtatDeCamera.Libre, vue)), "la carte part de là");
            Assert.That(Presses, Is.Empty);
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.InstanceOf<SurfaceDeLaCarte>());

            // Le doigt revient sur le lien : il est toujours à la carte.
            Doigt.Bouger(Panneau, depart);
            Assert.That(_camera.Vue, Is.Not.EqualTo(vue));
            Doigt.Lever(Panneau, depart);
            Assert.That(_ouvertes, Is.Empty);

            Doigt.Toucher(Panneau, SurLeLien);
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://www.openstreetmap.org/copyright" }), "le tap suivant");
        }

        [UnityTest]
        public IEnumerator Un_glissement_parti_d_un_lien_rejoint_le_doigt_deja_sur_la_carte()
        {
            yield return MiseEnPage();
            Doigt.Poser(Panneau, new Vector2(SurLeLien.x, 400f), doigt: 1);

            Doigt.Glisser(Panneau, SurLeLien, SurLeLien + new Vector2(0f, -24f));
            Assert.That((_camera.Etat, _camera.Vue.Zoom), Is.EqualTo((EtatDeCamera.Suivi, 16d)));
            Doigt.Bouger(Panneau, new Vector2(SurLeLien.x, (SurLeLien.y - 24f + 400f) / 2f));

            Assert.That(_camera.Vue.Zoom, Is.EqualTo(15).Within(1e-6), "l'écart divisé par deux");
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }
    }
}
