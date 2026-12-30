using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'écran Connexion, mis en page (spec UX §4).</summary>
    public class EcranDeConnexionTests : TestsDeRendu
    {
        readonly List<string> _ouvertes = new List<string>();
        EcranDeConnexion _ecran;
        int _demandes;

        [SetUp]
        public void Poser()
        {
            _ouvertes.Clear();
            _demandes = 0;
            _ecran = new EcranDeConnexion(Textes.Fr, "confidentialite", "cgu", _ouvertes.Add);
            _ecran.ConnexionDemandee += () => _demandes++;
            Calques[Calque.Ecran].Add(_ecran);
        }

        Bouton Connexion => _ecran.Q<Bouton>(className: "bouton--google");

        Bouton[] Liens => _ecran.Query<Bouton>(className: "bouton--lien").ToList().ToArray();

        // Les couleurs de sa marque, sur le vert de jour comme de nuit (spec UX §1.9, §4).
        [UnityTest]
        public IEnumerator Le_bouton_de_Google_est_blanc_dans_les_deux_modes([Values] bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            Assert.That((ColorUtility.ToHtmlStringRGB(Connexion.resolvedStyle.backgroundColor), ColorUtility.ToHtmlStringRGB(Connexion.Q<Texte>().resolvedStyle.color)),
                Is.EqualTo(("FFFFFF", "1F1F1F")));
        }

        [UnityTest]
        public IEnumerator Trop_larges_les_liens_passent_l_un_sous_l_autre_a_8_dp()
        {
            foreach (var lien in Liens)
                lien.Libelle = "Un libellé long pour un lien";
            yield return MiseEnPage();
            var (haut, bas) = (Liens[0].worldBound, Liens[1].worldBound);
            Assert.That((haut.x, bas.x, bas.yMin - haut.yMax), Is.EqualTo((20f, 20f, 8f)));
        }

        // L'indicateur tourne animations coupées : un état, pas une transition (spec UX §1.6).
        [UnityTest]
        public IEnumerator En_cours_l_indicateur_tourne_a_la_place_du_libelle_et_seul_le_bouton_se_desactive()
        {
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            _ecran.Afficher(enCours: true);
            yield return MiseEnPage();
            var indicateur = Connexion.Q<Indicateur>();
            var angle = indicateur.resolvedStyle.rotate.angle.value;
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(indicateur.resolvedStyle.rotate.angle.value, Is.Not.EqualTo(angle));
            Assert.That(new[] { Connexion.Q<Texte>(), Connexion.Q(className: "bouton__logo") }.Select(element => element.resolvedStyle.visibility), Is.All.EqualTo(Visibility.Hidden));
            Assert.That((Connexion.Actif, Connexion.resolvedStyle.opacity), Is.EqualTo((false, 1f)));

            Connexion.Appuyer();
            Assert.That(_demandes, Is.Zero);
            foreach (var lien in Liens)
                lien.Appuyer();
            Assert.That(_ouvertes, Is.EqualTo(new[] { "confidentialite", "cgu" }));

            _ecran.Afficher();
            yield return MiseEnPage();
            Assert.That(Connexion.Q<Indicateur>(), Is.Null);
            Assert.That(Connexion.Q<Texte>().resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Connexion.Appuyer();
            Assert.That(_demandes, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Hors_ligne_le_bouton_est_desactive_et_garde_son_libelle()
        {
            _ecran.Afficher(horsLigne: true);
            yield return MiseEnPage();
            Connexion.Appuyer();
            Assert.That((_demandes, Connexion.Actif, Connexion.resolvedStyle.opacity), Is.EqualTo((0, false, 0.38f)));
            Assert.That(Connexion.Q<Texte>().resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_page_de_haut_en_bas_et_le_bouton_en_cours_garde_son_libelle()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            yield return MiseEnPage();
            var sousLAccroche = new[] { "Se connecter avec Google", "En te connectant, tu acceptes les conditions d'utilisation.", "Confidentialité", "CGU" };
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain" }.Concat(sousLAccroche)));

            _ecran.Afficher(enCours: true, message: "message");
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "message" }.Concat(sousLAccroche)));
            Assert.That(hierarchie.rootNodes.Where(noeud => noeud.state == AccessibilityState.Disabled).Select(noeud => noeud.label),
                Is.EqualTo(new[] { "Se connecter avec Google" }));
        }
    }
}
