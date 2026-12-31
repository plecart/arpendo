using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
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
        CadreDuBas _cadre;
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
            Calques[Calque.Cadre].Add(_cadre = new CadreDuBas());
            _vue = new VueDeLAttribution(Textes.Fr, _logo, surface, _cadre, _ouvertes.Add);
            Calques[Calque.Attribution].Add(_vue);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        Rect Cadre => _cadre.worldBound;

        VisualElement Bande => _vue.Q(className: "attribution__bande");

        List<Bouton> Liens => _vue.Query<Bouton>().ToList();

        IPanel Panneau => Calques.panel;

        // « © OpenStreetMap », assez large pour y glisser de 23 dp.
        Vector2 SurLeLien => Liens[1].worldBound.min + new Vector2(8f, 16f);

        // La mention : le logo, puis les liens.
        List<Rect> Mention => Liens.Prepend<VisualElement>(_vue.Q<Image>()).Select(element => element.worldBound).ToList();

        // Le logo, sur la bande et hors des liens.
        Vector2 SurLaBande => _vue.Q<Image>().worldBound.min + new Vector2(8f, 16f);

        List<Bouton> Presses => _vue.Query<Bouton>().Active().ToList();

        // Une barre de gestes de 24 dp laisse 30 dp sous la mention, une barre à boutons de 48 dp sa hauteur seule.
        [UnityTest]
        public IEnumerator Elle_tient_sur_une_ligne_de_32_dp_au_dessus_de_la_barre_et_a_30_dp_du_bord([Values(24f, 48f)] float barre)
        {
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, barre, 360f, 800f - barre));

            Assert.That(Mention.Select(contenu => (contenu.height, contenu.yMax)).Distinct(), Is.EqualTo(new[] { (32f, barre == 24f ? 770f : 752f) }));
            Assert.That(Cadre.height, Is.EqualTo(barre == 24f ? 66f : 88f), "la zone sûre et 40 dp, au-delà de 66");
        }

        [UnityTest]
        public IEnumerator Le_cadre_grandit_avec_la_mention_et_la_bande_s_arrete_sous_la_pointe_de_Partie(
            [ValueSource(nameof(Ecrans))] Vector2Int ecran,
            [Values(1f, 2f)] float police,
            [Values(null, 48f, 80f)] float? rayon)
        {
            Redimensionner(ecran);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.RayonDesCoins) = (police, rayon));

            Assert.That((Cadre.xMin, Cadre.xMax, Cadre.yMax), Is.EqualTo((0f, (float)ecran.x, (float)ecran.y)));
            var normale = ecran.x == 360 ? 66f : 72f;
            Assert.That(Cadre.height, police == 1f && rayon != 80f ? Is.EqualTo(normale) : Is.GreaterThan(normale));
            // La pointe mord de 9 dp sur un cadre de 66, de 10 sur un cadre de 72 (spec UX §7.2), et monte avec lui.
            var pointe = ecran.x == 360 ? 9f : 10f;
            Assert.That(Bande.worldBound, Is.EqualTo(Rect.MinMaxRect(0f, Cadre.yMin + pointe, ecran.x, ecran.y)));
            foreach (var haut in Liens.Select(HautDesLettres).Append(_vue.Q<Image>().worldBound.center.y - 6f))
                Assert.That(haut, Is.GreaterThanOrEqualTo(Bande.worldBound.yMin - 0.5f), "la mention se lit sur la bande, même sous un voile");
        }

        // Le haut des plus hautes lettres d'un lien, sous le blanc de sa ligne.
        static float HautDesLettres(Bouton lien)
        {
            var texte = lien.Q<Texte>();
            var (police, taille) = (texte.resolvedStyle.unityFontDefinition.fontAsset, texte.resolvedStyle.fontSize);
            var blanc = police.faceInfo.ascentLine - police.Lettres(texte.text).Max(lettre => lettre.horizontalBearingY);
            return texte.worldBound.yMin + blanc * taille / police.faceInfo.pointSize;
        }

        [UnityTest]
        public IEnumerator Chaque_ligne_de_la_mention_est_centree([ValueSource(nameof(Ecrans))] Vector2Int ecran, [Values(1f, 2f)] float police)
        {
            Redimensionner(ecran);
            yield return Regler(systeme => systeme.EchelleDePolice = police);

            var lignes = Mention.GroupBy(contenu => contenu.yMin).ToList();
            Assert.That(lignes.Count, police == 1f ? Is.EqualTo(1) : Is.GreaterThan(1));
            foreach (var ligne in lignes)
                Assert.That((ligne.Min(contenu => contenu.xMin) + ligne.Max(contenu => contenu.xMax)) / 2f, Is.EqualTo(ecran.x / 2f).Within(1f));
        }

        // on-frame, dans chaque mode (spec UX §1.5).
        [UnityTest]
        public IEnumerator Les_liens_et_leur_appui_sont_a_la_couleur_du_cadre_dans_chaque_mode()
        {
            yield return MiseEnPage();
            VerifierLesCouleurs("FDFBF6");

            yield return Regler(systeme => systeme.ModeSombre = true);
            VerifierLesCouleurs("EDEAE0");
        }

        void VerifierLesCouleurs(string surLeCadre)
        {
            var couleurs = Liens.SelectMany(lien => new[] { lien.Q<Texte>().resolvedStyle.color, lien.Q(className: "bouton__couche").resolvedStyle.backgroundColor });
            Assert.That(couleurs.Select(ColorUtility.ToHtmlStringRGB), Is.All.EqualTo(surLeCadre));
        }

        [UnityTest]
        public IEnumerator Les_liens_gardent_leur_zone_tactile_et_leur_ecart_a_toute_echelle([Values(1f, 1.3f, 2f)] float echelle)
        {
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);

            Assert.That(Liens.Count, Is.EqualTo(3));
            foreach (var lien in Liens.Select(lien => lien.worldBound))
            {
                Assert.That(lien.height, Is.GreaterThanOrEqualTo(32f));
                Assert.That((lien.xMin >= 16f, lien.xMax <= 344f), Is.EqualTo((true, true)), "à 16 dp des côtés");
                Assert.That(lien.yMin, Is.GreaterThanOrEqualTo(Cadre.yMin + 4f), "sur le cadre");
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
            Assert.That(Mention.Count, Is.EqualTo(4));
            foreach (var contenu in Mention)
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

            Assert.That(Mention.Select(contenu => contenu.yMax), Is.All.EqualTo(753f).Within(0.1f));
        }

        // Les tailles où tout écran se regarde, et le palier de 410 dp (spec UX §0).
        static readonly Vector2Int[] Ecrans = { new Vector2Int(360, 800), new Vector2Int(410, 912), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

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
        public IEnumerator Le_toucher_s_arrete_a_la_bande_et_traverse_le_reste_du_cadre()
        {
            yield return MiseEnPage();

            var haut = Bande.worldBound.yMin;
            foreach (var surLaBande in new[] { _vue.Q<Image>().worldBound.center, new Vector2(1f, haut + 1f), new Vector2(359f, 799f) })
                Assert.That(Panneau.Pick(surLaBande), Is.SameAs(Bande), $"{surLaBande}");
            foreach (var x in new[] { 1f, 359f })
                Assert.That(Panneau.Pick(new Vector2(x, haut - 1f)), Is.InstanceOf<SurfaceDeLaCarte>(), $"au-dessus, à {x}");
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
        public IEnumerator Un_tap_sur_un_lien_l_ouvre_et_sur_la_bande_ne_fait_rien()
        {
            yield return MiseEnPage();

            Doigt.Glisser(Panneau, SurLeLien, SurLeLien + new Vector2(23f, 0f));
            Doigt.Lever(Panneau, SurLeLien + new Vector2(23f, 0f));
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://www.openstreetmap.org/copyright" }));

            Doigt.Glisser(Panneau, SurLaBande, SurLaBande + new Vector2(23f, 0f));
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.SameAs(Bande));
            Doigt.Lever(Panneau, SurLaBande + new Vector2(23f, 0f));
            Assert.That(Panneau.GetCapturingElement(PointerId.touchPointerIdBase), Is.Null);
            Assert.That((_ouvertes.Count, _camera.Etat), Is.EqualTo((1, EtatDeCamera.Suivi)));

            // Posé ailleurs, il ne fait que passer.
            Doigt.Bouger(Panneau, SurLaBande + new Vector2(25f, 0f));
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi));
        }

        [UnityTest]
        public IEnumerator La_bande_relache_aussi_la_souris_de_l_editeur()
        {
            yield return MiseEnPage();

            using (var appui = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = SurLaBande }))
                Panneau.visualTree.SendEvent(appui);
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.SameAs(Bande));
            using (var levee = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = SurLaBande }))
                Panneau.visualTree.SendEvent(levee);
            Assert.That(Panneau.GetCapturingElement(PointerId.mousePointerId), Is.Null);
        }

        [UnityTest]
        public IEnumerator A_24_dp_un_glissement_va_a_la_carte_et_n_ouvre_rien([Values] bool duLien)
        {
            yield return MiseEnPage();
            var depart = duLien ? SurLeLien : SurLaBande;
            Doigt.Poser(Panneau, depart);
            Assert.That(Presses.Contains(Liens[1]), Is.EqualTo(duLien), "pressé à l'appui");

            // Vers le bas, hors du lien : le contrôle suit le doigt qu'il tient.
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

        // Au-dessus du voile (spec UX §2.2), sans rien prendre à la boîte : ni la lecture, ni le focus, ni la carte.
        [UnityTest]
        public IEnumerator Sous_une_boite_modale_la_mention_se_touche_encore_et_ne_prend_rien_a_la_boite()
        {
            var ecran = new AccessibilityHierarchy();
            _vue.AjouterA(ecran);
            Calques.Offrir(Calque.Ecran, ecran);
            var modale = new Modale("Titre", "Corps", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Titre", "Corps", "Fermer" }));

            Doigt.Toucher(Panneau, SurLeLien);
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://www.openstreetmap.org/copyright" }));
            Assert.That(Panneau.focusController.focusedElement, Is.SameAs(modale));

            foreach (var depart in new[] { SurLeLien, SurLaBande })
            {
                Doigt.Glisser(Panneau, depart, depart + new Vector2(0f, -40f));
                Doigt.Lever(Panneau, depart + new Vector2(0f, -40f));
            }
            Assert.That(_camera.Etat, Is.EqualTo(EtatDeCamera.Suivi), "la carte ne bouge pas sous le voile");
        }
    }
}
