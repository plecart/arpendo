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
    /// <summary>La feuille modale, mise en page, et ses trois fermetures (spec UX §2.3, §2.5).</summary>
    public class FeuilleModaleTests : TestsDeRendu
    {
        public enum Geste
        {
            Glissement,
            GesteVif,
            Voile,
            Retour,
        }

        /// <summary>Ce qui met fin au glissement avant le doigt.</summary>
        public enum Interruption
        {
            Fermeture,
            FermetureEtRetraitImmediat,
            FermetureEtReouvertureImmediate,
            AutreContenu,
            NonAnnulable,
        }

        public enum Suite
        {
            Rouverte,
            AutreContenuOuverte,
            AutreContenuFermee,
        }

        static readonly Vector2 Poignee = new Vector2(180f, 384f);

        FeuilleModale _feuille;
        Bouton _bouton;
        int _demandes;

        [SetUp]
        public void Poser()
        {
            _demandes = 0;
            _bouton = Bouton.DAction("Entrer");
            _feuille = new FeuilleModale(Contenu("Titre", "Corps", _bouton));
            _feuille.FermetureDemandee += () => _demandes++;
        }

        [UnityTest]
        public IEnumerator Elle_entre_par_le_bas_jusqu_a_55_pour_cent_au_dessus_du_bandeau_et_sous_la_modale()
        {
            var bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
            Calques[Calque.Bandeau].Add(bandeau);
            bandeau.Afficher(new Dictionary<ConditionDuBandeau, string> { [ConditionDuBandeau.PasDeReseau] = "Pas de réseau." });
            _feuille.Ouvrir(Calques);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.GreaterThan(360f), "elle glisse");
            yield return FinDeTransition();

            Assert.That(Panneau, Is.EqualTo(new Rect(0f, 360f, 360f, 440f)));
            Assert.That(Calques.panel.Pick(bandeau.Q(className: "bandeau").worldBound.center), Is.SameAs(_feuille.Q(className: "feuille__voile")));

            var modale = new Modale(null, "Corps", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Calques.panel.Pick(Panneau.center + 150f * Vector2.up), Is.SameAs(modale));
        }

        [UnityTest]
        public IEnumerator Chaque_geste_demande_la_fermeture_sauf_non_annulable_et_elle_reste_a_sa_place([Values] Geste geste, [Values] bool annulable)
        {
            _feuille.Annulable = annulable;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();

            yield return Faire(geste, annulable);
            Assert.That(_demandes, Is.EqualTo(annulable ? 1 : 0));

            yield return FinDeTransition();
            Assert.That(Panneau.y, Is.EqualTo(360f), "qui la tient ne l'a pas fermée");
        }

        [UnityTest]
        public IEnumerator Un_glissement_court_ou_repris_par_le_systeme_la_ramene_sans_rien_demander([Values] bool repris)
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var place = Poignee + (repris ? 300f : 40f) * Vector2.up;
            Doigt.Poser(Calques.panel, Poignee);
            yield return new WaitForSecondsRealtime(0.2f);
            Doigt.Bouger(Calques.panel, place);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.EqualTo(360f + (place - Poignee).y), "sous le doigt");

            if (repris)
                Doigt.Reprendre(Calques.panel, place);
            else
                Doigt.Lever(Calques.panel, place);
            yield return FinDeTransition();
            Assert.That((_demandes, Panneau.y), Is.EqualTo((0, 360f)));
        }

        // Le doigt reste posé : ni la feuille ni la poignée n'en gardent rien.
        [UnityTest]
        public IEnumerator Un_glissement_interrompu_s_abandonne_et_la_poignee_resert([Values] Interruption interruption)
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var place = Poignee + 200f * Vector2.up;
            Doigt.Glisser(Calques.panel, Poignee, place);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.EqualTo(560f), "sous le doigt");

            Interrompre(interruption);
            Doigt.Bouger(Calques.panel, place);
            yield return FinDeTransition();
            _feuille.Annulable = true;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Panneau.y, Is.EqualTo(360f), "le doigt posé ne la tient plus");
            Doigt.Lever(Calques.panel, place);
            Assert.That(_demandes, Is.Zero);

            yield return Faire(Geste.Glissement, suivie: true);
            Assert.That(_demandes, Is.EqualTo(1));
        }

        void Interrompre(Interruption interruption)
        {
            switch (interruption)
            {
                case Interruption.Fermeture:
                    _feuille.Fermer();
                    break;
                case Interruption.FermetureEtRetraitImmediat:
                    _feuille.Fermer();
                    _feuille.RemoveFromHierarchy();
                    break;
                case Interruption.FermetureEtReouvertureImmediate:
                    _feuille.Fermer();
                    _feuille.Ouvrir(Calques);
                    break;
                case Interruption.AutreContenu:
                    _feuille.Montrer(Contenu(null, "Autre corps", action: null));
                    break;
                case Interruption.NonAnnulable:
                    _feuille.Annulable = false;
                    break;
            }
        }

        [UnityTest]
        public IEnumerator Rouverte_ou_sur_un_autre_contenu_elle_repart_du_haut([Values] Suite suite)
        {
            _feuille.Montrer(ContenuTropHaut());
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var defilement = _feuille.Q<ScrollView>();
            defilement.scrollOffset = new Vector2(0f, 300f);
            yield return MiseEnPage();
            Assert.That(defilement.scrollOffset.y, Is.EqualTo(300f));

            if (suite != Suite.AutreContenuOuverte)
            {
                _feuille.Fermer();
                yield return FinDeTransition();
            }
            if (suite != Suite.Rouverte)
                _feuille.Montrer(ContenuTropHaut());
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That((defilement.scrollOffset.y, defilement.contentContainer.worldBound.y), Is.EqualTo((0f, defilement.contentViewport.worldBound.y)));
        }

        static ContenuDeFeuille ContenuTropHaut() => new ContenuDeFeuille(null, new VisualElement { style = { height = 1000f } }, null, _ => { });

        [UnityTest]
        public IEnumerator Fermee_elle_quitte_son_calque_et_ne_repond_plus_des_l_appel()
        {
            var appuis = 0;
            _bouton.clicked += () => appuis++;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();

            _feuille.Fermer();
            Doigt.Toucher(Calques.panel, _bouton.worldBound.center);
            Retour();
            Assert.That((appuis, _demandes), Is.EqualTo((0, 0)));
            yield return FinDeTransition();
            Assert.That(Calques[Calque.Feuille].childCount, Is.Zero);
        }

        // Le panneau n'envoie le retour Android qu'à l'élément qui a le focus.
        [UnityTest]
        public IEnumerator Elle_entend_le_retour_apres_un_toucher_du_corps_un_bouton_desactive_et_une_modale_refermee()
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, _feuille.Q(className: Texte.Corps).worldBound.center);
            Retour();
            Assert.That(_demandes, Is.EqualTo(1), "le corps ne prend pas le focus");

            _bouton.Focus();
            _bouton.EnCours = true;
            Retour();
            Assert.That(_demandes, Is.EqualTo(2), "le bouton désactivé le perd");

            var modale = new Modale(null, "Corps", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            Retour();
            Assert.That(_demandes, Is.EqualTo(2), "la boîte l'a pris");
            modale.Fermer();
            Retour();
            Assert.That(_demandes, Is.EqualTo(3), "la boîte l'a rendu");
        }

        [UnityTest]
        public IEnumerator Son_contenu_se_remplace_sans_la_fermer_et_le_lecteur_d_ecran_ne_lit_que_lui()
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Titre", "Corps", "Entrer" }));

            _bouton.Focus();
            _feuille.Montrer(Contenu(null, "Autre corps", action: null));
            yield return MiseEnPage();
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Autre corps" }));
            Assert.That(_feuille.Query<Texte>().ToList().Select(texte => texte.text), Is.EqualTo(new[] { "Autre corps" }));
            Retour();
            Assert.That(_demandes, Is.EqualTo(1), "le bouton retiré avait le focus");

            _feuille.Fermer();
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
            yield return FinDeTransition();
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Autre corps" }));
        }

        // Une encoche de 40 px en haut, une barre de gestes de 24 px en bas.
        [UnityTest]
        public IEnumerator Son_action_reste_au_dessus_de_la_barre_de_gestes_et_du_clavier()
        {
            _feuille.Ouvrir(Calques);
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, 360f, 736f));
            yield return FinDeTransition();
            Assert.That(_bouton.worldBound.yMax, Is.EqualTo(800f - 24f - 16f));
            Assert.That(_feuille.Q(className: "feuille__prise").worldBound.y, Is.EqualTo(360f), "l'encoche ne la concerne pas");

            Reglages.HauteurDuClavier = 200f;
            yield return SuiviDuClavier();
            Assert.That(_bouton.worldBound.yMax, Is.EqualTo(800f - 200f - 16f));
        }

        Rect Panneau => _feuille.Q(className: "feuille__panneau").worldBound;

        IEnumerator Faire(Geste geste, bool suivie)
        {
            switch (geste)
            {
                case Geste.Voile:
                    Doigt.Toucher(Calques.panel, new Vector2(180f, 200f));
                    break;
                case Geste.Retour:
                    Retour();
                    break;
                default:
                    var place = Poignee + (geste == Geste.GesteVif ? 60f : 150f) * Vector2.up;
                    Doigt.Poser(Calques.panel, Poignee);
                    if (geste == Geste.Glissement)
                        yield return new WaitForSecondsRealtime(0.5f);
                    Doigt.Bouger(Calques.panel, place);
                    yield return null;
                    Assert.That(Panneau.y, Is.EqualTo(suivie ? 360f + (place - Poignee).y : 360f));
                    Doigt.Lever(Calques.panel, place);
                    break;
            }
        }

        void Retour()
        {
            using var retour = NavigationCancelEvent.GetPooled();
            Calques.panel.visualTree.SendEvent(retour);
        }

        static ContenuDeFeuille Contenu(string titre, string corps, Bouton action)
        {
            var texte = new Texte(Texte.Corps, corps);
            return new ContenuDeFeuille(titre, texte, action, hierarchie =>
            {
                Accessibilite.AjouterLeTexte(hierarchie, texte);
                action?.AjouterA(hierarchie);
            });
        }
    }
}
