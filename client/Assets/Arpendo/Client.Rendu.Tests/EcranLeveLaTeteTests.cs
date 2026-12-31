using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>« Lève la tête », mise en page aux trois tailles d'écran du projet (spec UX §6).</summary>
    public class EcranLeveLaTeteTests : TestsDeRendu
    {
        static readonly string Injoignable = Textes.Fr["attenteServeurInjoignable"];

        readonly List<string> _ouvertes = new List<string>();
        EcranLeveLaTete _ecran;

        [SetUp]
        public void Poser()
        {
            _ouvertes.Clear();
            Calques[Calque.Ecran].Add(_ecran = new EcranLeveLaTete(Textes.Fr, "https://exemple.fr/cgu", _ouvertes.Add));
        }

        Rect Image => _ecran.Q<Horizon>().worldBound;

        Texte Titre => _ecran.Q<Texte>(className: "type-hero");

        Bouton Jouer => _ecran.Query<Bouton>().First();

        Bouton Lien => _ecran.Query<Bouton>().Last();

        ScrollView Defilement => _ecran.Q<ScrollView>();

        LigneDeMessage Message => _ecran.Q<LigneDeMessage>(className: "leve__message");

        [UnityTest]
        public IEnumerator L_image_va_du_haut_de_l_ecran_a_3_pour_cent_au_dessus_du_titre_sans_vide([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            Assert.That((Image.position, Image.width), Is.EqualTo((Vector2.zero, (float)taille.x)));
            Assert.That(Titre.worldBound.y - Image.yMax, Is.EqualTo(0.03f * taille.y).Within(Pixel));
            if (echelle == 1f)
                Assert.That(Defilement.verticalScroller.highValue, Is.LessThanOrEqualTo(Pixel), "tout tient");
            Assert.That(Defilement.worldBound.yMax, Is.EqualTo(taille.y - 30f).Within(Pixel));
        }

        // Le soleil entier, et le village jusque sous ses fenêtres (décision 15 de #251).
        [UnityTest]
        public IEnumerator Le_soleil_et_le_village_se_voient_et_aucun_texte_ne_passe_sur_l_image([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            _ecran.Afficher(message: Injoignable);
            yield return Montrer(taille, echelle);
            var (fond, devant) = (Horizon.Cadrer(Image.size, auBas: false), Horizon.Cadrer(Image.size, auBas: true));
            float Hauteur((float Echelle, Vector2 Coin) cadrage, float y) => cadrage.Coin.y + cadrage.Echelle * y;
            Assert.That(Hauteur(fond, Horizon.Soleil.Centre.y - Horizon.Soleil.Rayon), Is.GreaterThanOrEqualTo(0f));
            var toits = Horizon.Village.Min(maison => Hauteur(devant, maison.Y - maison.Toit));
            Assert.That(toits, Is.GreaterThan(Hauteur(fond, Horizon.Soleil.Centre.y)), "le village ne monte pas sur le soleil");
            Assert.That(Horizon.Village.Max(maison => Hauteur(devant, maison.Y + 13f)), Is.LessThan(Image.height));

            foreach (var place in new[] { 0f, Defilement.verticalScroller.highValue })
            {
                Defilement.scrollOffset = new Vector2(0f, place);
                yield return MiseEnPage();
                Assert.That(Defilement.contentViewport.worldBound.y, Is.GreaterThan(Image.yMax), "le texte défile sous elle");
            }
            Assert.That(_ecran.Query<Texte>().ToList().Where(texte => texte.GetFirstAncestorOfType<ScrollView>() == null), Is.Empty);
        }

        [UnityTest]
        public IEnumerator Le_titre_est_en_tres_grand_sur_deux_lignes_quelle_que_soit_la_police([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            Assert.That(Titre.text, Is.EqualTo("Lève\nla tête"));
            Assert.That(Titre.resolvedStyle.fontSize, Is.EqualTo(0.27f * taille.x).Within(0.01f));
            Assert.That(Titre.layout.height, Is.EqualTo((1.05f + 0.98f) * 0.27f * taille.x).Within(Pixel), "une ligne, et l'interligne du dessin validé");
            Assert.That(Titre.LargeurDe("la tête"), Is.LessThanOrEqualTo(Titre.layout.width));
        }

        // L'échec tient dans l'écart, ou sa place y est déjà : rien ne bouge (spec UX §5.3).
        [UnityTest]
        public IEnumerator L_echec_parait_entre_les_regles_et_jouer_sans_rien_deplacer([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            var fixes = new VisualElement[] { Titre, _ecran.Q(className: "leve__regles"), Jouer, Lien };
            var places = fixes.Select(element => element.worldBound).ToArray();
            _ecran.Afficher(message: Injoignable);
            yield return MiseEnPage();
            yield return MiseEnPage();
            var defile = Defilement.scrollOffset.y;
            Assert.That(fixes.Select(element => element.worldBound.y + defile), Is.EqualTo(places.Select(place => place.y)).Within(Pixel));
            var message = Message.worldBound;
            Assert.That(message.y, Is.GreaterThanOrEqualTo(fixes[1].worldBound.yMax - Pixel));
            Assert.That(Jouer.worldBound.y - message.yMax, Is.EqualTo(4f).Within(Pixel));
            Assert.That((Message.Q<Icone>().text, Couleur(Message.Q<Icone>())), Is.EqualTo((Icone.Avertissement, "F5C77E")));
            if (echelle == 1f)
                Assert.That(defile, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Jouer_et_le_lien_ont_leur_cible_et_leur_ecart_hors_des_coins([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            Assert.That((Jouer.worldBound.x, Jouer.worldBound.xMax), Is.EqualTo((20f, taille.x - 20f)));
            Assert.That(Jouer.worldBound.height, Is.GreaterThanOrEqualTo(taille.x == 360 ? 58f : 64f));
            Assert.That(Mathf.Min(Lien.worldBound.width, Lien.worldBound.height), Is.GreaterThanOrEqualTo(48f));
            Assert.That(Lien.worldBound.y - Jouer.worldBound.yMax, Is.EqualTo(8f).Within(Pixel));
            foreach (var bouton in new[] { Jouer, Lien })
            {
                Defilement.ScrollTo(bouton);
                yield return MiseEnPage();
                Assert.That(bouton.worldBound.yMax, Is.LessThanOrEqualTo(taille.y - 30f + Pixel));
                Assert.That(Calques.panel.Pick(bouton.worldBound.center), Is.SameAs(bouton));
            }
            Doigt.Toucher(Calques.panel, Lien.worldBound.center);
            Assert.That(_ouvertes, Is.EqualTo(new[] { "https://exemple.fr/cgu" }));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_l_avertissement_et_l_image_est_muette()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Lève la tête", "Jamais au volant", "Jamais dans un lieu privé", "Jouer", "Conditions d'utilisation" }));

            _ecran.Afficher(message: Injoignable);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie).ElementAt(3), Is.EqualTo(Injoignable));
            Assert.That((_ecran.Q<Horizon>().pickingMode, _ecran.Q<Horizon>().childCount), Is.EqualTo((PickingMode.Ignore, 0)));
        }

        // Le jour, l'accent est la couleur de la page : l'action lancée s'y perdrait.
        [UnityTest]
        public IEnumerator En_attente_jouer_garde_son_fond_et_son_indicateur_s_y_lit([Values] bool sombre)
        {
            Color Fond()
            {
                Assert.That(Jouer.Q<Pointe>(className: "bouton__fond").customStyle.TryGetValue(new CustomStyleProperty<Color>("--pointe-fond"), out var fond), Is.True);
                return fond;
            }

            yield return Regler(systeme => systeme.ModeSombre = sombre);
            var normal = Fond();
            Assert.That(ColorUtility.ToHtmlStringRGB(normal), Is.EqualTo(sombre ? "C9F7BE" : "FDFBF6"));
            _ecran.Afficher(enCours: true);
            yield return MiseEnPage();
            Assert.That((Fond(), Couleur(Jouer.Q<Indicateur>())), Is.EqualTo((normal, sombre ? "101310" : "123D1E")));
        }

        // Le jour, le ciel est celui de la brume, la nuit celui du fond (§6) ; le maillage ne se refait qu'au changement.
        [UnityTest]
        public IEnumerator L_image_se_dessine_une_fois_et_suit_le_mode()
        {
            var dessins = 0;
            _ecran.Q<Horizon>().generateVisualContent += _ => dessins++;
            yield return Montrer(Tailles[0]);
            Assert.That(ColorUtility.ToHtmlStringRGB(_ecran.Q<Horizon>().resolvedStyle.backgroundColor), Is.EqualTo("C3CEC1"));
            var avant = dessins;
            _ecran.Afficher(enCours: true);
            yield return FinDeTransition();
            Assert.That(dessins, Is.EqualTo(avant), "l'indicateur tourne, l'image non");

            yield return Regler(systeme => systeme.ModeSombre = true);
            Assert.That(ColorUtility.ToHtmlStringRGB(_ecran.Q<Horizon>().resolvedStyle.backgroundColor), Is.EqualTo("101310"));
            Assert.That(dessins, Is.EqualTo(avant + 1));
        }

        IEnumerator Montrer(Vector2Int taille, float echelle = 1f)
        {
            Redimensionner(taille);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (echelle, new Rect(0f, 0f, taille.x, taille.y - BarreDEtat)));
            yield return MiseEnPage();
            yield return MiseEnPage();
        }
    }
}
