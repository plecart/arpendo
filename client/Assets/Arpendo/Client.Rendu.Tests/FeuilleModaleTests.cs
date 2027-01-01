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
            NonAnnulable,
        }

        // Sous 410 dp de large, la bande ; et la marge du bas, sans barre du système : ce que la feuille ajoute à son corps.
        const float Bande = 56f, Bas = 30f;

        // À 360 × 800, une feuille de 55 % commence ici.
        const float Haut = 360f;

        FeuilleModale _feuille;
        VisualElement _corps;
        Bouton _bouton;
        int _demandes;

        [SetUp]
        public void Poser()
        {
            _demandes = 0;
            _bouton = Bouton.DAction("Entrer");
            var texte = new Texte(Texte.Corps, "Corps");
            _corps = new VisualElement { style = { flexShrink = 0f } };
            _corps.Add(texte);
            _corps.Add(_bouton);
            _feuille = new FeuilleModale("Titre", _corps, hierarchie =>
            {
                Accessibilite.AjouterLeTexte(hierarchie, texte);
                _bouton.AjouterA(hierarchie);
            });
            _feuille.FermetureDemandee += () => _demandes++;
        }

        [UnityTest]
        public IEnumerator Elle_entre_par_le_bas_au_dessus_du_bandeau_et_sous_la_modale()
        {
            var bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
            Calques[Calque.Bandeau].Add(bandeau);
            bandeau.Afficher(new Dictionary<ConditionDuBandeau, string> { [ConditionDuBandeau.PasDeReseau] = "Pas de réseau." });
            _feuille.Ouvrir(Calques);
            yield return MiseEnPage();
            Assert.That(Panneau.yMax, Is.GreaterThan(800f), "elle glisse");
            yield return FinDeTransition();

            Assert.That((Panneau.x, Panneau.xMax, Panneau.yMax), Is.EqualTo((0f, 360f, 800f)));
            Assert.That(Calques.panel.Pick(bandeau.Q(className: "bandeau").worldBound.center), Is.SameAs(Voile));

            var modale = new Modale(null, "Corps", Bouton.DAction("Fermer"));
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Calques.panel.Pick(Panneau.center), Is.SameAs(modale));
        }

        [UnityTest]
        public IEnumerator Elle_a_la_hauteur_de_son_contenu_jusqu_a_55_pour_cent_de_l_ecran_puis_son_corps_defile([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            _feuille.Ouvrir(Calques);
            yield return Montrer(taille, echelle);
            yield return FinDeTransition();
            var bande = LaBande.worldBound;
            Assert.That(Panneau.height, Is.EqualTo(bande.height + _corps.layout.height + Bas).Within(Pixel));
            Assert.That((bande.y, LeDefilement.worldBound.y), Is.EqualTo((Panneau.y, bande.yMax)));

            _corps.style.height = 1000f;
            yield return MiseEnPage();
            Assert.That(Panneau.height, Is.EqualTo(0.55f * taille.y).Within(Pixel));
            LeDefilement.scrollOffset = new Vector2(0f, 9999f);
            yield return MiseEnPage();
            Assert.That(_corps.worldBound.yMax, Is.EqualTo(taille.y - Bas).Within(Pixel), "son bas s'atteint, hors des coins de l'écran");
        }

        // La densité fractionnaire arrondit les hauteurs selon leur place.
        [UnityTest]
        public IEnumerator Un_message_qui_parait_sous_une_ligne_la_fait_grandir_puis_defiler_et_s_atteint([Values(1f, DensiteFractionnaire)] float densite, [Values(100f, 340f)] float autres)
        {
            PixelsParDp = densite;
            var message = new LigneDeMessage();
            message.AmenerEnVue(message);
            _corps.Add(message);
            _corps.Insert(0, new VisualElement { style = { height = autres } });
            _feuille.Ouvrir(Calques);
            yield return Montrer(new Vector2Int(360, 800));
            yield return FinDeTransition();
            var avant = Panneau;

            message.Afficher("Écris à arpendo.game@gmail.com.", IconeDeMessage.Avertissement);
            yield return MiseEnPage();
            yield return MiseEnPage();
            if (autres == 100f)
                Assert.That(Panneau.height - avant.height, Is.EqualTo(message.layout.height + message.resolvedStyle.marginTop).Within(Pixel));
            Assert.That(Panneau.yMin, Is.GreaterThanOrEqualTo(Haut - Pixel));
            VerifierVisible(message);
            var titre = AssistiveSupport.activeHierarchy.rootNodes[0].frame;
            Assert.That(titre.y / densite, Is.EqualTo(Titre.worldBound.y).Within(Pixel), "le lecteur d'écran suit la bande qui monte");
        }

        [UnityTest]
        public IEnumerator Sa_bande_de_56_ou_62_dp_porte_le_titre_entier([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            _feuille.Ouvrir(Calques);
            yield return Montrer(taille, echelle);
            yield return FinDeTransition();
            var (bande, titre) = (LaBande.worldBound, Titre.worldBound);
            Assert.That(bande.height, Is.EqualTo(taille.x < 410 ? Bande : 62f).Within(Pixel));
            Assert.That((titre.x, Couleur(Titre)), Is.EqualTo((20f, "FDFBF6")));
            Assert.That(titre.center.y, Is.EqualTo(bande.center.y).Within(Pixel));

            Titre.text = "Un titre qui ne tient pas sur une seule ligne à cette taille de police";
            yield return MiseEnPage();
            Assert.That(LaBande.worldBound.height, Is.GreaterThanOrEqualTo(Titre.layout.height + 8f - Pixel), "la bande grandit");
            Assert.That(Titre.layout.height, Is.GreaterThan(titre.height));
        }

        // Un ContourDuCadre dessinerait ses deux coins au-dessus de la bande, hors de son propre rectangle.
        [UnityTest]
        public IEnumerator Sa_bande_va_droite_d_un_bord_a_l_autre_sans_rien_au_dessus([ValueSource(nameof(Tailles))] Vector2Int taille, [Values] bool sombre)
        {
            Reglages.ModeSombre = sombre;
            _feuille.Ouvrir(Calques);
            yield return Montrer(taille);
            yield return FinDeTransition();
            var (bande, style) = (LaBande.worldBound, LaBande.resolvedStyle);
            Assert.That(_feuille.Q<ContourDuCadre>(), Is.Null);
            Assert.That(_feuille.Q(className: "feuille__panneau").Query().ToList().Select(element => element.worldBound.yMin), Is.All.GreaterThanOrEqualTo(bande.yMin));
            Assert.That((bande.x, bande.width, style.borderTopLeftRadius, style.borderTopRightRadius), Is.EqualTo((0f, (float)taille.x, 0f, 0f)));
            Assert.That((style.borderTopWidth, style.borderRightWidth, style.borderBottomWidth, style.borderLeftWidth), Is.EqualTo((1f, 0f, 0f, 0f)));
            Assert.That((ColorUtility.ToHtmlStringRGB(style.backgroundColor), ColorUtility.ToHtmlStringRGB(style.borderTopColor)), Is.EqualTo(sombre ? ("173F21", "7FA386") : ("123D1E", "123D1E")));
        }

        // Posée sans être ouverte : la place d'où elle entre, et où elle sort.
        [UnityTest]
        public IEnumerator Fermee_elle_est_entiere_sous_le_bord_de_l_ecran([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(20f, 1000f)] float hauteur)
        {
            _corps.style.height = hauteur;
            Calques[Calque.Feuille].Add(_feuille);
            _feuille.style.display = DisplayStyle.Flex;
            yield return Montrer(taille);
            yield return FinDeTransition();
            Assert.That(Panneau.yMin, Is.EqualTo((float)taille.y).Within(Pixel));
        }

        [UnityTest]
        public IEnumerator Chaque_geste_demande_la_fermeture_sauf_non_annulable_et_elle_reste_a_sa_place([Values] Geste geste, [Values] bool annulable)
        {
            _feuille.Annulable = annulable;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var place = Panneau.y;

            yield return Faire(geste, annulable);
            Assert.That(_demandes, Is.EqualTo(annulable ? 1 : 0));

            yield return FinDeTransition();
            Assert.That(Panneau.y, Is.EqualTo(place), "qui la tient ne l'a pas fermée");
        }

        [UnityTest]
        public IEnumerator Toute_la_bande_se_saisit_et_un_appui_simple_n_y_ferme_rien([Values(0.01f, 0.1f, 0.99f)] float part)
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var (haut, prise) = (Panneau.y, new Vector2(360f * part, Panneau.y + Bande * part));
            Doigt.Toucher(Calques.panel, prise);
            Assert.That(_demandes, Is.Zero);

            Doigt.Glisser(Calques.panel, prise, prise + 20f * Vector2.up);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.EqualTo(haut + 20f));
        }

        [UnityTest]
        public IEnumerator Un_glissement_court_ou_repris_par_le_systeme_la_ramene_sans_rien_demander([Values] bool repris)
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var (haut, prise) = (Panneau.y, Prise);
            var place = prise + (repris ? 300f : 40f) * Vector2.up;
            Doigt.Poser(Calques.panel, prise);
            yield return new WaitForSecondsRealtime(0.2f);
            Doigt.Bouger(Calques.panel, place);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.EqualTo(haut + (place - prise).y), "sous le doigt");

            if (repris)
                Doigt.Reprendre(Calques.panel, place);
            else
                Doigt.Lever(Calques.panel, place);
            yield return FinDeTransition();
            Assert.That((_demandes, Panneau.y), Is.EqualTo((0, haut)));
        }

        // Le doigt reste posé : ni la feuille ni la bande n'en gardent rien.
        [UnityTest]
        public IEnumerator Un_glissement_interrompu_s_abandonne_et_la_bande_resert([Values] Interruption interruption)
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var (haut, place) = (Panneau.y, Prise + 100f * Vector2.up);
            Doigt.Glisser(Calques.panel, Prise, place);
            yield return MiseEnPage();
            Assert.That(Panneau.y, Is.EqualTo(haut + 100f), "sous le doigt");

            Interrompre(interruption);
            Doigt.Bouger(Calques.panel, place);
            yield return FinDeTransition();
            _feuille.Annulable = true;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Panneau.y, Is.EqualTo(haut), "le doigt posé ne la tient plus");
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
                case Interruption.NonAnnulable:
                    _feuille.Annulable = false;
                    break;
            }
        }

        [UnityTest]
        public IEnumerator Rouverte_elle_repart_du_haut()
        {
            _corps.style.height = 1000f;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            LeDefilement.scrollOffset = new Vector2(0f, 300f);
            yield return MiseEnPage();
            Assert.That(LeDefilement.scrollOffset.y, Is.EqualTo(300f));

            _feuille.Fermer();
            yield return FinDeTransition();
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That((LeDefilement.scrollOffset.y, _corps.worldBound.y), Is.EqualTo((0f, LeDefilement.worldBound.y)));
        }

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

        [UnityTest]
        public IEnumerator Un_doigt_deja_pose_sur_une_ligne_ne_l_appuie_plus_une_fois_la_feuille_fermee()
        {
            var appuis = 0;
            _bouton.clicked += () => appuis++;
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            var place = _bouton.worldBound.center;
            Doigt.Poser(Calques.panel, place);
            _feuille.Fermer();
            yield return null;
            Doigt.Lever(Calques.panel, _bouton.worldBound.center);
            Assert.That(appuis, Is.Zero);
            yield return FinDeTransition();

            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, place);
            Assert.That(appuis, Is.EqualTo(1), "rouverte, elle répond");
        }

        // Le panneau n'envoie le retour Android qu'à l'élément qui a le focus.
        [UnityTest]
        public IEnumerator Elle_entend_le_retour_apres_un_toucher_du_corps_un_bouton_desactive_et_une_modale_refermee()
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, _corps.Q(className: Texte.Corps).worldBound.center);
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
        public IEnumerator Ouverte_elle_est_seule_offerte_au_lecteur_d_ecran_le_titre_d_abord()
        {
            var ecran = new AccessibilityHierarchy();
            Calques.Offrir(Calque.Ecran, ecran);
            for (var ouverture = 0; ouverture < 2; ouverture++)
            {
                _feuille.Ouvrir(Calques);
                yield return FinDeTransition();
                Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Titre", "Corps", "Entrer" }));
                _feuille.Fermer();
                Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(ecran));
                yield return FinDeTransition();
            }
        }

        // Spec UX §2.3.
        [UnityTest]
        public IEnumerator Le_clavier_de_son_champ_remonte_son_contenu()
        {
            var champ = new TextField();
            _bouton.parent.Add(champ);
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            champ.Focus();
            Reglages.HauteurDuClavier = 200f;
            yield return SuiviDuClavier();
            Assert.That(champ.worldBound.yMax, Is.LessThanOrEqualTo(600f + Pixel));
        }

        // Une encoche de 40 px en haut, une barre des trois boutons de 48 px en bas ; le clavier est celui d'une boîte
        // au-dessus.
        [UnityTest]
        public IEnumerator Son_contenu_reste_au_dessus_de_la_barre_du_systeme_et_le_clavier_d_une_boite_ne_la_deplace_pas()
        {
            _feuille.Ouvrir(Calques);
            yield return FinDeTransition();
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 48f, 360f, 712f));
            Assert.That(_bouton.worldBound.yMax, Is.EqualTo(800f - 48f));
            Assert.That(LaBande.worldBound.height, Is.EqualTo(Bande), "l'encoche ne la concerne pas");

            var avant = Panneau;
            Reglages.HauteurDuClavier = 200f;
            yield return SuiviDuClavier();
            Assert.That((Panneau, _bouton.worldBound.yMax), Is.EqualTo((avant, 752f)));
        }

        Rect Panneau => _feuille.Q(className: "feuille__panneau").worldBound;

        VisualElement LaBande => _feuille.Q(className: "feuille__bande");

        Texte Titre => LaBande.Q<Texte>();

        VisualElement Voile => _feuille.Q(className: "feuille__voile");

        ScrollView LeDefilement => _feuille.Q<ScrollView>();

        // Le milieu de la bande.
        Vector2 Prise => LaBande.worldBound.center;

        IEnumerator Faire(Geste geste, bool suivie)
        {
            switch (geste)
            {
                case Geste.Voile:
                    Doigt.Toucher(Calques.panel, new Vector2(180f, Panneau.y - 1f));
                    break;
                case Geste.Retour:
                    Retour();
                    break;
                default:
                    var (haut, prise) = (Panneau.y, Prise);
                    var place = prise + (geste == Geste.GesteVif ? 40f : 150f) * Vector2.up;
                    Doigt.Poser(Calques.panel, prise);
                    if (geste == Geste.Glissement)
                        yield return new WaitForSecondsRealtime(0.5f);
                    Doigt.Bouger(Calques.panel, place);
                    yield return null;
                    Assert.That(Panneau.y, Is.EqualTo(suivie ? haut + (place - prise).y : haut));
                    Doigt.Lever(Calques.panel, place);
                    break;
            }
        }

        void Retour()
        {
            using var retour = NavigationCancelEvent.GetPooled();
            Calques.panel.visualTree.SendEvent(retour);
        }
    }
}
