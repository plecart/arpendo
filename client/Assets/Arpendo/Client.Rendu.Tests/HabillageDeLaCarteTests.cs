using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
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
        readonly CameraDeCarte _camera = CameraDEssai.Creer();
        Texture2D _logo;
        HabillageDeLaCarte _habillage;

        [SetUp]
        public void Poser()
        {
            _logo = new Texture2D(254, 63);
            var cadre = new CadreDuBas();
            Calques[Calque.Cadre].Add(cadre);
            _habillage = new HabillageDeLaCarte(Calques, Textes.Fr, cadre);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        [UnityTest]
        public IEnumerator Le_bandeau_dit_ce_qu_on_lui_signale_et_la_carte_qui_s_ouvre_ajoute_sa_mention()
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
