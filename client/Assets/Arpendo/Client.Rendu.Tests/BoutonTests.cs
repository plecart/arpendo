using System.Collections;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les boutons, mis en page au thème du jeu (spec UX §1.4, §1.5).</summary>
    public class BoutonTests
    {
        PanneauDeRendu _panneau;
        FauxSysteme _systeme;

        [SetUp]
        public void Ouvrir()
        {
            _panneau = new PanneauDeRendu();
            _systeme = new FauxSysteme();
            _systeme.Appliquer();
            _panneau.Racine.Add(new Calques());
        }

        [TearDown]
        public void Fermer()
        {
            _systeme.Dispose();
            _panneau.Dispose();
        }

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
            _systeme.EchelleDePolice = 2f;
            _systeme.Appliquer();
            var bouton = Poser(Bouton.DAction("Se connecter avec un compte Google"));
            yield return null;
            yield return null;
            // Deux lignes de type-label à 200 %, et space-2 de part et d'autre.
            Assert.That(bouton.layout.height, Is.EqualTo(2f * 40f + 16f).Within(0.5f));
        }

        Bouton Poser(Bouton bouton)
        {
            _panneau.Racine.Q<Calques>()[Calque.Ecran].Add(bouton);
            return bouton;
        }
    }
}
