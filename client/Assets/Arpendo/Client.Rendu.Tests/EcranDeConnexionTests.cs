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

        [UnityTest]
        public IEnumerator La_marque_est_dans_le_tiers_haut_et_l_action_en_bande_basse_un_message_ne_les_deplace_pas()
        {
            yield return MiseEnPage();
            var (marque, connexion) = (_ecran.Q<BlocDeMarque>().worldBound, Connexion.worldBound);
            Assert.That(_ecran.Q(className: "bloc-de-marque__signe").worldBound.yMax, Is.LessThan(800f / 3f));
            Assert.That(connexion, Is.EqualTo(new Rect(16f, 672f, 328f, 56f)));
            Assert.That(Liens.Select(lien => (lien.worldBound.y, lien.worldBound.height)), Is.EqualTo(new[] { (736f, 48f), (736f, 48f) }));
            Assert.That(Liens[1].worldBound.xMin - Liens[0].worldBound.xMax, Is.GreaterThanOrEqualTo(8f));

            _ecran.Afficher(message: Textes.Fr["connexionEchec"]);
            yield return MiseEnPage();
            var message = _ecran.Query<Texte>().Where(texte => texte.text == Textes.Fr["connexionEchec"]).First();
            Assert.That(message.worldBound.yMax, Is.EqualTo(connexion.yMin - 16f));
            Assert.That((_ecran.Q<BlocDeMarque>().worldBound, Connexion.worldBound), Is.EqualTo((marque, connexion)));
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
            Assert.That(Connexion.Q<Texte>().resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));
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
            Assert.That((_demandes, Connexion.Actif), Is.EqualTo((0, false)));
            Assert.That(Connexion.Q<Texte>().resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_marque_le_message_puis_les_actions_et_le_bouton_en_cours_garde_son_libelle()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain", "Se connecter avec Google", "Politique de confidentialité", "CGU" }));

            _ecran.Afficher(enCours: true, message: "message");
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain", "message", "Se connecter avec Google", "Politique de confidentialité", "CGU" }));
            Assert.That(hierarchie.rootNodes.Where(noeud => noeud.state == AccessibilityState.Disabled).Select(noeud => noeud.label),
                Is.EqualTo(new[] { "Se connecter avec Google" }));
        }

        static IEnumerable<string> Lus(AccessibilityHierarchy hierarchie) =>
            hierarchie.rootNodes.Where(noeud => noeud.isActive).Select(noeud => noeud.label);
    }
}
