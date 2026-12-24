using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le bandeau, mis en page (spec UX §2.4).</summary>
    public class BandeauTests : TestsDeRendu
    {
        const string UneLigne = "Pas de réseau.";
        const string DeuxLignes = "Pas de réseau. La reprise est automatique.";

        // Les cinq cas courants de la spec UX §2.4, « La hauteur est un résultat ».
        static readonly (ConditionDuBandeau Condition, string Message, float Hauteur)[] Hauteurs =
        {
            (ConditionDuBandeau.PasDeReseau, UneLigne, 56f),
            (ConditionDuBandeau.PasDeReseau, DeuxLignes, 80f),
            (ConditionDuBandeau.CoupureDeCinqMinutesOuPlus, UneLigne, 80f),
            (ConditionDuBandeau.ArrierePlanRefuse, UneLigne, 112f),
            (ConditionDuBandeau.ArrierePlanRefuse, DeuxLignes, 136f),
        };

        VueDuBandeau _vue;

        [SetUp]
        public void Construire() => _vue = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>
        {
            [ActionDuBandeau.Reessayer] = "Réessayer",
            [ActionDuBandeau.Reglages] = "Réglages",
            [ActionDuBandeau.MasquerPourCettePartie] = "Masquer pour cette partie",
        });

        VisualElement Cadre => _vue.Q(className: "bandeau");

        VisualElement Boite => _vue.Q(className: "bandeau__boite");

        [UnityTest]
        public IEnumerator Sa_hauteur_resulte_du_message_et_des_actions(
            [ValueSource(nameof(Hauteurs))] (ConditionDuBandeau Condition, string Message, float Hauteur) cas)
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((cas.Condition, cas.Message));
            yield return MiseEnPage();
            Assert.That(Cadre.layout.height, Is.EqualTo(cas.Hauteur));
            Assert.That((Cadre.worldBound.x, Cadre.worldBound.y, Cadre.worldBound.width), Is.EqualTo((16f, 16f, 328f)));
        }

        [UnityTest]
        public IEnumerator Il_montre_la_condition_prioritaire_puis_la_suivante_puis_se_retire()
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.PasDeReseau, "réseau"), (ConditionDuBandeau.SessionPerdueAuDemarrage, "session"));
            yield return FinDeTransition();
            Assert.That(_vue.Q<Texte>().text, Is.EqualTo("session"));
            Assert.That(Boite.worldBound.y, Is.EqualTo(16f), "le bandeau est entré");
            Assert.That(Calques.panel.Pick(Boite.worldBound.center), Is.SameAs(Cadre), "le toucher ne le traverse pas");

            Montrer((ConditionDuBandeau.PasDeReseau, "réseau"));
            Assert.That(_vue.Q<Texte>().text, Is.EqualTo("réseau"));

            Montrer();
            yield return MiseEnPage();
            Assert.That(Cadre.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "il sort, il ne disparaît pas");
            yield return FinDeTransition();
            Assert.That(Cadre.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator L_icone_est_centree_sur_la_premiere_ligne_du_message(
            [Values(1f, 2f)] float echelle,
            [Values(ConditionDuBandeau.PasDeReseau, ConditionDuBandeau.CoupureDeCinqMinutesOuPlus)] ConditionDuBandeau condition)
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((condition, DeuxLignes));
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            var message = _vue.Q<Texte>().worldBound;
            Assert.That(message.height, Is.GreaterThanOrEqualTo(48f * echelle - 0.5f), "plusieurs lignes");
            Assert.That(_vue.Q<Icone>().worldBound.center.y, Is.EqualTo(message.yMin + 12f * echelle).Within(0.5f));
        }

        // L'écran a la place d'une ligne : le message se replie, le mot de l'action reste entier.
        [UnityTest]
        public IEnumerator Le_libelle_d_une_action_ne_se_coupe_pas_dans_un_mot(
            [Values(1f, 2f)] float echelle,
            [Values(ConditionDuBandeau.LocalisationRefusee, ConditionDuBandeau.ArrierePlanRefuse)] ConditionDuBandeau condition)
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((condition, "Ton compte est connecté sur un autre téléphone."));
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            var libelle = _vue.Q<Bouton>().Q<Texte>();
            Assert.That(libelle.text, Is.EqualTo("Réglages"));
            Assert.That(libelle.layout.height, Is.EqualTo(20f * echelle));
        }

        [UnityTest]
        public IEnumerator Animations_coupees_il_est_en_place_aussitot()
        {
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.PasDeReseau, "réseau"));
            yield return MiseEnPage();
            Assert.That(Boite.worldBound.y, Is.EqualTo(16f));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_ce_qui_est_affiche_et_appuie_sur_l_action()
        {
            var demandees = new List<ActionDuBandeau>();
            _vue.ActionDemandee += demandees.Add;
            var hierarchie = new AccessibilityHierarchy();
            _vue.AjouterA(hierarchie);
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.CoupureDeCinqMinutesOuPlus, "coupure"));
            yield return FinDeTransition();
            var lus = hierarchie.rootNodes.Where(noeud => noeud.isActive).ToArray();
            Assert.That(lus.Select(noeud => noeud.label), Is.EqualTo(new[] { "coupure", "Réessayer" }));
            Assert.That(lus.Select(noeud => noeud.frame.y), Is.All.GreaterThan(16f));

            _vue.Query<Bouton>().First().Appuyer();
            Assert.That(demandees, Is.EqualTo(new[] { ActionDuBandeau.Reessayer }));
        }

        void Montrer(params (ConditionDuBandeau Condition, string Texte)[] conditions) =>
            _vue.Afficher(conditions.ToDictionary(vraie => vraie.Condition, vraie => vraie.Texte));
    }
}
