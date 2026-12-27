using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Ce qui entoure la carte, avant et après son ouverture (spec UX §3.2, « États », et §7.0).</summary>
    public class HabillageDeLaCarteTests : TestsDeRendu
    {
        readonly CameraDeCarte _camera = new CameraDeCarte(new PointDeCarte(48.86745, 2.36350), 16, 60, () => 0);
        Texture2D _logo;
        HabillageDeLaCarte _habillage;

        [SetUp]
        public void Poser()
        {
            _logo = new Texture2D(254, 63);
            _habillage = new HabillageDeLaCarte(Calques, Textes.Fr);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        [UnityTest]
        public IEnumerator Avant_la_carte_le_bandeau_dit_pourquoi_puis_se_tait_a_l_ouverture()
        {
            yield return MiseEnPage();
            Assert.That(Lus(), Is.Empty);

            _habillage.Signaler(ConditionDuBandeau.PasDeReseau);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.EqualTo(new[] { "Pas de réseau. La reprise est automatique." }));

            _habillage.Signaler(ConditionDuBandeau.ServeurInjoignable);
            yield return MiseEnPage();
            Assert.That(Lus(), Is.EqualTo(new[] { "Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique." }));

            _habillage.Signaler(null);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.Empty);

            _habillage.Signaler(ConditionDuBandeau.ServeurInjoignable);
            _habillage.Ouvrir(_camera, _logo);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.EqualTo(new[] { "© Mapbox", "© OpenStreetMap", "Improve this map" }));
        }

        [UnityTest]
        public IEnumerator Une_carte_sans_donnees_de_Mapbox_n_a_pas_d_attribution()
        {
            _habillage.Ouvrir(_camera, logo: null);
            yield return MiseEnPage();

            Assert.That(Calques[Calque.Attribution].childCount, Is.Zero);
        }

        // Ce que le lecteur d'écran lit de la seule hiérarchie que la pile lui offre.
        static IEnumerable<string> Lus() => Lus(AssistiveSupport.activeHierarchy);
    }
}
