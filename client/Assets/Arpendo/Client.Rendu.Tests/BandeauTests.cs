using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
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
        public IEnumerator Il_se_pose_sous_la_ligne_qu_on_lui_donne_la_suit_et_remonte_sans_elle()
        {
            var ligne = new VisualElement { style = { height = 40f, marginTop = 30f } };
            Calques[Calque.Ecran].Add(ligne);
            _vue.LigneAuDessus = ligne;
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.PasDeReseau, UneLigne));
            yield return MiseEnPage();
            Assert.That(Cadre.worldBound.y, Is.EqualTo(70f + 16f));

            ligne.style.height = 90f;
            yield return MiseEnPage();
            Assert.That(Cadre.worldBound.y, Is.EqualTo(120f + 16f));

            _vue.LigneAuDessus = null;
            ligne.style.height = 40f;
            yield return MiseEnPage();
            Assert.That(Cadre.worldBound.y, Is.EqualTo(16f));
        }

        [UnityTest]
        public IEnumerator Il_montre_la_condition_prioritaire_puis_la_suivante_puis_se_retire()
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.PasDeReseau, "réseau"), (ConditionDuBandeau.SessionPerdueAuDemarrage, "session"));
            yield return FinDeTransition();
            Assert.That(_vue.Q<Texte>().text, Is.EqualTo("session"));
            Assert.That(Boite.worldBound.y, Is.EqualTo(16f), "le bandeau est entré");
            Assert.That(Cadre.Contains(Calques.panel.Pick(Boite.worldBound.center)), Is.True, "le toucher ne le traverse pas");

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
            Assert.That(libelle.layout.height, Is.EqualTo(24f * echelle));
        }

        // La rangée fait 296 dp (spec UX §2.4) : 148 pour l'action, puis 252 à partager avec le message.
        static readonly (string Message, string Libelle, float Echelle, bool Dessous)[] Places =
        {
            ("Sans ta position, Arpendo ne sait pas où tu marches.", "Réglages", 1f, false),
            ("Sans ta position, Arpendo ne sait pas où tu marches.", "Réglages", 1.3f, false),
            ("Sans ta position, Arpendo ne sait pas où tu marches.", "Réglages", 2f, true),
            ("Oui.", "Réglages", 2f, false),
            ("Oui.", "Réglages du téléphone", 1.6f, false),
            ("Oui.", "Anticonstitutionnellement", 1f, true),
            ("Anticonstitutionnellement.", "Réglages", 1f, true),
        };

        [UnityTest]
        public IEnumerator Une_action_seule_descend_sous_le_message_quand_un_mot_s_y_couperait([ValueSource(nameof(Places))] (string Message, string Libelle, float Echelle, bool Dessous) cas)
        {
            _vue = new VueDuBandeau(new Dictionary<ActionDuBandeau, string> { [ActionDuBandeau.Reglages] = cas.Libelle });
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.LocalisationRefusee, cas.Message));
            yield return Regler(systeme => systeme.EchelleDePolice = cas.Echelle);
            yield return FinDeTransition();
            var (message, action) = (_vue.Q<Texte>(className: "bandeau__message"), _vue.Q<Bouton>());
            if (cas.Dessous)
            {
                Assert.That((action.worldBound.yMin - message.worldBound.yMax, action.worldBound.xMax), Is.EqualTo((8f, 328f)), "dessous, à droite");
                Assert.That(message.worldBound.xMax, Is.EqualTo(328f), "le message reprend toute la largeur");
            }
            else
            {
                Assert.That(action.worldBound.xMin - message.worldBound.xMax, Is.EqualTo(8f), "à côté");
                Assert.That(action.worldBound.width, Is.LessThanOrEqualTo(148f));
            }
            Assert.That((message.LargeurDuPlusLongMot <= message.contentRect.width + 0.5f, action.LargeurMinimale <= action.layout.width + 0.5f), Is.EqualTo((true, true)), "aucun mot ne se coupe");
        }

        [UnityTest]
        public IEnumerator L_action_revient_a_cote_quand_la_police_rapetisse_ou_que_le_message_change()
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.LocalisationRefusee, "Anticonstitutionnellement."));
            yield return MiseEnPage();
            Assert.That(ADroiteDuMessage(), Is.False);
            Montrer((ConditionDuBandeau.LocalisationRefusee, "Oui."));
            yield return MiseEnPage();
            Assert.That(ADroiteDuMessage(), Is.True);

            Montrer((ConditionDuBandeau.LocalisationRefusee, "Sans ta position"));
            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            Assert.That(ADroiteDuMessage(), Is.False);
            yield return Regler(systeme => systeme.EchelleDePolice = 1f);
            Assert.That(ADroiteDuMessage(), Is.True);
        }

        [UnityTest]
        public IEnumerator Trop_haut_il_s_arrete_a_la_zone_sure_et_defile_jusqu_a_son_action()
        {
            Calques[Calque.Bandeau].Add(_vue);
            Montrer((ConditionDuBandeau.LocalisationRefusee, string.Join(" ", Enumerable.Repeat(DeuxLignes, 6))));
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (2f, new Rect(0f, 48f, 360f, 728f)));
            yield return FinDeTransition();
            Assert.That((Cadre.worldBound.yMin, Cadre.worldBound.yMax), Is.EqualTo((24f + 16f, 800f - 48f - 16f)));
            Assert.That(Boite.worldBound, Is.EqualTo(Cadre.worldBound));

            var action = _vue.Q<Bouton>();
            _vue.Q<ScrollView>().ScrollTo(action);
            yield return MiseEnPage();
            Assert.That(action.worldBound.yMax, Is.LessThanOrEqualTo(Cadre.worldBound.yMax - 16f + 0.5f));
            Assert.That(Calques.panel.Pick(action.worldBound.center), Is.SameAs(action));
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

        bool ADroiteDuMessage() => _vue.Q<Bouton>().worldBound.xMin >= _vue.Q<Texte>(className: "bandeau__message").worldBound.xMax;

        void Montrer(params (ConditionDuBandeau Condition, string Texte)[] conditions) =>
            _vue.Afficher(conditions.ToDictionary(vraie => vraie.Condition, vraie => vraie.Texte));
    }
}
