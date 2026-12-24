using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La boîte modale, mise en page (spec UX §2.6).</summary>
    public class ModaleTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Elle_s_ouvre_centree_a_320_dp_et_bloque_l_ecran_dessous()
        {
            var dessous = Bouton.DAction("Dessous");
            Calques[Calque.Ecran].Add(dessous);
            var modale = new Modale(null, "Ce compte ne peut plus accéder au jeu.", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            yield return MiseEnPage();
            Assert.That(modale.resolvedStyle.opacity, Is.LessThan(1f), "le voile entre en fondu");
            yield return FinDeTransition();

            var boite = modale.Q(className: "modale__boite").worldBound;
            Assert.That((boite.width, boite.center), Is.EqualTo((320f, new Vector2(180f, 400f))));
            Assert.That(modale.resolvedStyle.opacity, Is.EqualTo(1f));
            Assert.That(Calques.panel.Pick(dessous.worldBound.center), Is.SameAs(modale));
        }

        [UnityTest]
        public IEnumerator Fermee_elle_quitte_son_calque_et_ses_boutons_ne_repondent_plus_des_l_appel()
        {
            var fermer = Bouton.DAction("Fermer");
            var modale = new Modale("Titre", "Corps", fermer);
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(((VisualElement)Calques.panel.Pick(fermer.worldBound.center)), Is.SameAs(fermer));

            modale.Fermer();
            yield return null;
            Assert.That(Calques.panel.Pick(fermer.worldBound.center), Is.Not.SameAs(fermer));
            yield return FinDeTransition();
            Assert.That(Calques[Calque.Modale].childCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator L_annulation_est_a_12_dp_sous_l_action_de_sa_largeur_et_la_boite_garde_le_focus()
        {
            var (action, annulation) = (Bouton.DAction("Garder"), Bouton.Secondaire("Modifier"));
            var modale = new Modale("Titre", "Corps", action, annulation);
            modale.Ouvrir(Calques);
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(modale));
            yield return FinDeTransition();
            Assert.That(annulation.worldBound.yMin - action.worldBound.yMax, Is.EqualTo(12f));
            Assert.That((annulation.worldBound.x, annulation.worldBound.width), Is.EqualTo((action.worldBound.x, 320f - 2f * 24f)));

            action.Focus();
            modale.EnCours = true;
            yield return MiseEnPage();
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(modale), "l'action appuyée le perd, désactivée");
        }

        [UnityTest]
        public IEnumerator Ouverte_elle_est_seule_offerte_au_lecteur_d_ecran()
        {
            var ecran = new AccessibilityHierarchy();
            Calques.Offrir(Calque.Ecran, ecran);
            var modale = new Modale("Titre", "Corps", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(AssistiveSupport.activeHierarchy, Is.Not.SameAs(ecran));
            Assert.That(AssistiveSupport.activeHierarchy.rootNodes.Select(noeud => (noeud.label, noeud.frame.height > 0f)),
                Is.EqualTo(new[] { ("Titre", true), ("Corps", true), ("Fermer", true) }));

            modale.Fermer();
            Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(ecran));
        }
    }
}
