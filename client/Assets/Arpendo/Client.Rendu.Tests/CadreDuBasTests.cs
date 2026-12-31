using System.Collections;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le bas du cadre de l'écran Jeu (spec UX §7.1), sans carte ni mention, puis avec elles.</summary>
    public class CadreDuBasTests : TestsDeRendu
    {
        CadreDuBas _cadre;

        [SetUp]
        public void Poser() => Calques[Calque.Cadre].Add(_cadre = new CadreDuBas());

        // Une barre du système qui demande moins que la hauteur ordinaire, puis plus.
        [UnityTest]
        public IEnumerator Il_a_sa_hauteur_avant_la_carte_et_grandit_avec_la_barre_du_systeme(
            [Values(360, 409, 410, 461)] int largeur, [Values(0f, 24f, 48f)] float barre)
        {
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, barre, largeur, 800f - barre));

            var hauteur = barre == 48f ? 88f : largeur < 410 ? 66f : 72f;
            Assert.That(_cadre.worldBound, Is.EqualTo(new Rect(0f, 800f - hauteur, largeur, hauteur)));
        }

        // Dans l'éditeur, la carte n'a pas de données de Mapbox, donc pas de mention.
        [UnityTest]
        public IEnumerator Il_se_touche_au_travers_et_la_carte_qui_s_ouvre_ne_le_change_pas()
        {
            yield return MiseEnPage();
            var avant = _cadre.worldBound;
            Assert.That(Calques.panel.Pick(avant.center), Is.Null);

            var habillage = new HabillageDeLaCarte(Calques, Textes.Fr, new CadreDuHaut(Textes.Fr), _cadre);
            habillage.Poser();
            habillage.Ouvrir(CameraDEssai.Creer(), logo: null);
            yield return MiseEnPage();
            Assert.That(_cadre.worldBound, Is.EqualTo(avant));
            Assert.That(Calques.panel.Pick(avant.center), Is.InstanceOf<SurfaceDeLaCarte>());
        }

        // Son fond, et son fin bord de nuit (spec UX §1.5).
        [UnityTest]
        public IEnumerator Il_se_repeint_une_fois_avec_le_mode()
        {
            yield return MiseEnPage();
            var dessins = 0;
            _cadre.Q<ContourDuCadre>().generateVisualContent += _ => dessins++;

            yield return Regler(systeme => systeme.ModeSombre = true);

            Assert.That(dessins, Is.EqualTo(1));
        }
    }
}
