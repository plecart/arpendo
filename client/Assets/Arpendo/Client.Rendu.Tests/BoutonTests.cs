using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les boutons, mis en page au thème du jeu (spec UX §1.4, §1.5).</summary>
    public class BoutonTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Le_bouton_d_action_a_56_dp_de_haut_et_la_couleur_d_accent()
        {
            var bouton = Poser(Bouton.DAction("Réessayer"));
            yield return null;
            Assert.That(bouton.layout.height, Is.EqualTo(56f));
            Assert.That(ColorUtility.ToHtmlStringRGB(bouton.resolvedStyle.backgroundColor), Is.EqualTo("123D1E"));
            Assert.That(ColorUtility.ToHtmlStringRGB(bouton.Q<Label>().resolvedStyle.color), Is.EqualTo("FFFFFF"));
        }

        [UnityTest]
        public IEnumerator Le_bouton_flottant_est_un_rond_de_56_dp_a_icone_seule_a_toute_echelle([Values(1f, 2f)] float echelle)
        {
            var bouton = Poser(Bouton.Flottant(Icone.Recentrer, "Recentrer"));
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);

            Assert.That(bouton.layout.size, Is.EqualTo(new Vector2(56f, 56f)));
            Assert.That(bouton.resolvedStyle.borderTopLeftRadius, Is.GreaterThanOrEqualTo(28f));
            Assert.That((bouton.resolvedStyle.borderTopWidth, ColorUtility.ToHtmlStringRGB(bouton.resolvedStyle.borderTopColor)), Is.EqualTo((1f, "C7C3B5")));
            Assert.That(ColorUtility.ToHtmlStringRGB(bouton.resolvedStyle.backgroundColor), Is.EqualTo("FDFBF6"));
            var icone = bouton.Q<Icone>();
            Assert.That((icone.text, ColorUtility.ToHtmlStringRGB(icone.resolvedStyle.color)), Is.EqualTo((Icone.Recentrer, "123D1E")));
            Assert.That((icone.worldBound.center, icone.layout.size), Is.EqualTo((bouton.worldBound.center, new Vector2(24f, 24f))));
            Assert.That(bouton.Q<Texte>().worldBound.height, Is.Zero, "le libellé ne s'affiche pas");
        }

        // Animations coupées, pour lire l'état pressé sans attendre sa transition (spec UX §1.5, §1.6).
        [UnityTest]
        public IEnumerator Presse_il_retrecit_a_0_98_et_prend_son_etat_presse()
        {
            var action = Poser(Bouton.DAction("Action"));
            var sansAccent = new[] { Poser(Bouton.Secondaire("Secondaire")), Poser(Bouton.Texte("Texte")), Poser(Bouton.Google("Google")), Poser(Bouton.Flottant(Icone.Recentrer, "Flottant")) };
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            foreach (var bouton in sansAccent.Append(action))
                bouton.Appuyer();
            yield return MiseEnPage();
            Assert.That(action.resolvedStyle.scale.value.x, Is.EqualTo(0.98f));
            Assert.That(ColorUtility.ToHtmlStringRGB(action.resolvedStyle.backgroundColor), Is.EqualTo("052D11"));
            Assert.That(sansAccent.Select(bouton => bouton.Q(className: "bouton__couche").resolvedStyle.opacity), Is.All.EqualTo(0.1f));
        }

        // Le thème d'Unity estompe tout élément désactivé : le libellé n'y serait plus lisible.
        [UnityTest]
        public IEnumerator Desactive_il_ne_s_estompe_pas()
        {
            var boutons = new[] { Poser(Bouton.DAction("Action")), Poser(Bouton.Secondaire("Secondaire")), Poser(Bouton.Texte("Texte")) };
            foreach (var bouton in boutons)
                bouton.Actif = false;
            yield return MiseEnPage();
            Assert.That(boutons.Select(bouton => bouton.resolvedStyle.opacity), Is.All.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Le_bouton_secondaire_a_48_dp_de_haut_et_grandit_avec_son_libelle()
        {
            var bouton = Poser(Bouton.Secondaire("Vérifier de nouveau la disponibilité"));
            yield return MiseEnPage();
            Assert.That(bouton.layout.height, Is.EqualTo(48f));

            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            // Deux lignes de type-label à 200 %, space-2 de part et d'autre, et le contour.
            Assert.That(bouton.layout.height, Is.EqualTo(2f * 40f + 16f + 2f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator Un_bouton_texte_court_garde_une_cible_de_48_dp()
        {
            var bouton = Poser(Bouton.Texte("Ok"));
            bouton.style.alignSelf = Align.FlexStart;
            yield return null;
            Assert.That(bouton.layout.size, Is.EqualTo(new Vector2(48f, 48f)));
        }

        [UnityTest]
        public IEnumerator Un_libelle_trop_long_se_replie_et_le_bouton_grandit()
        {
            var bouton = Poser(Bouton.DAction("Se connecter avec un compte Google"));
            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            // Deux lignes de type-label à 200 %, et space-2 de part et d'autre.
            Assert.That(bouton.layout.height, Is.EqualTo(2f * 40f + 16f).Within(0.5f));
        }

        Bouton Poser(Bouton bouton)
        {
            Calques[Calque.Ecran].Add(bouton);
            return bouton;
        }
    }
}
