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
            _habillage = CadreDEssai.Poser(Calques, Textes.Fr);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_logo);

        [UnityTest]
        public IEnumerator Le_bandeau_dit_ce_qu_on_lui_signale_et_la_carte_qui_s_ouvre_ajoute_sa_mention()
        {
            yield return MiseEnPage();
            Assert.That(Lus(), Is.EqualTo(DuCadre), "le cadre n'attend pas la carte");

            _habillage.Signaler(ConditionDuBandeau.PasDeReseau);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.EqualTo(DuCadre.Append("Pas de réseau. La reprise est automatique.")));

            _habillage.Signaler(ConditionDuBandeau.ServeurInjoignable);
            yield return MiseEnPage();
            Assert.That(Lus(), Is.EqualTo(DuCadre.Append("Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique.")));

            _habillage.Signaler(null);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.EqualTo(DuCadre));

            _habillage.Ouvrir(_camera, _logo);
            yield return FinDeTransition();
            Assert.That(Lus(), Is.EqualTo(DuCadre.Concat(new[] { "© Mapbox", "© OpenStreetMap", "Improve this map" })));
        }

        [UnityTest]
        public IEnumerator Une_carte_sans_donnees_de_Mapbox_n_a_pas_d_attribution()
        {
            _habillage.Ouvrir(_camera, logo: null);
            yield return MiseEnPage();

            Assert.That(Calques[Calque.Attribution].childCount, Is.Zero);
        }

        // Le bandeau garde sous le cadre la marge qu'il a sous une ligne de titre, à toute taille de police.
        [UnityTest]
        public IEnumerator Le_bandeau_se_pose_sous_le_cadre_du_haut([Values(1f, 2f)] float police)
        {
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            _habillage.Signaler(ConditionDuBandeau.PasDeReseau);
            yield return FinDeTransition();

            var bandeau = Calques[Calque.Bandeau].Q(className: "bandeau").worldBound;
            Assert.That(bandeau.yMin, Is.EqualTo(Calques.Q<CadreDuHaut>().worldBound.yMax + 16f));
        }

        // Ce qui se lit du cadre, d'abord.
        static readonly string[] DuCadre = { "Score pas encore reçu", "Temps restant : 2 jours et 4 heures" };

        // Ce que le lecteur d'écran lit de la seule hiérarchie que la pile lui offre.
        static IEnumerable<string> Lus() => Lus(AssistiveSupport.activeHierarchy);
    }
}
