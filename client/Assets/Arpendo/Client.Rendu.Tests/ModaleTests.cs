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
    /// <summary>La boîte modale, mise en page (spec UX §2.6).</summary>
    public class ModaleTests : TestsDeRendu
    {
        // Les couleurs du mode clair (spec UX §1.5).
        const string Accent = "123D1E", Contour = "C7C3B5", Trait = "5C6157";

        // L'action d'une boîte à mot, la même dans les deux modes (spec UX §2.6).
        const string Rouge = "B3261E", SurLeRouge = "FDFBF6";

        const string Fond = "--pointe-fond";

        Bouton _action;
        Bouton _annulation;

        // NUnit garde une instance par classe de tests : un bouton laissé « en cours » serait sourd au suivant.
        [SetUp]
        public void Fabriquer() => (_action, _annulation) = (Bouton.DAction("Action"), Bouton.Texte("Annuler"));

        static VisualElement Boite(Modale modale) => modale.Q(className: "modale__boite");

        static ScrollView Defilement(Modale modale) => modale.Q<ScrollView>();

        static TextField Saisie(Modale modale) => modale.Q<TextField>();

        string FondDeLAction => Couleur(_action.Q(className: "bouton__fond"), Fond);

        [UnityTest]
        public IEnumerator Elle_s_ouvre_centree_a_320_dp_et_bloque_l_ecran_dessous()
        {
            var dessous = Bouton.DAction("Dessous");
            Calques[Calque.Ecran].Add(dessous);
            var modale = new Modale(null, "Ce compte ne peut plus accéder au jeu.", _action);
            modale.Ouvrir(Calques);
            yield return MiseEnPage();
            Assert.That(modale.resolvedStyle.opacity, Is.LessThan(1f), "le voile entre en fondu");
            yield return FinDeTransition();

            var boite = Boite(modale);
            Assert.That((boite.worldBound.width, boite.worldBound.center), Is.EqualTo((320f, new Vector2(180f, 400f))));
            Assert.That((boite.resolvedStyle.borderTopWidth, ColorUtility.ToHtmlStringRGB(boite.resolvedStyle.borderTopColor)), Is.EqualTo((1f, Contour)));
            Assert.That(modale.resolvedStyle.opacity, Is.EqualTo(1f));
            Assert.That(Calques.panel.Pick(dessous.worldBound.center), Is.SameAs(modale));
            Assert.That(_action.worldBound.y - modale.Q<Texte>().worldBound.yMax, Is.EqualTo(24f));
        }

        [UnityTest]
        public IEnumerator Fermee_elle_quitte_son_calque_et_ne_repond_plus_des_l_appel()
        {
            var appuis = 0;
            _action.clicked += () => appuis++;
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            Saisie(modale).value = "supprimer";
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, _action.worldBound.center);
            Assert.That(appuis, Is.EqualTo(1));

            modale.Fermer();
            yield return null;
            Doigt.Toucher(Calques.panel, _action.worldBound.center);
            Doigt.Toucher(Calques.panel, Saisie(modale).worldBound.center);
            Assert.That(appuis, Is.EqualTo(1));
            Assert.That(Calques.panel.focusController.focusedElement, Is.Not.SameAs(Saisie(modale)), "le clavier se rouvrirait");
            yield return FinDeTransition();
            Assert.That(Calques[Calque.Modale].childCount, Is.Zero);
        }

        // L'action est sans retour : le doigt qui se lève pendant la sortie ne l'appuie pas.
        [UnityTest]
        public IEnumerator Un_doigt_deja_pose_sur_un_bouton_ne_l_appuie_plus_une_fois_la_boite_fermee([Values] bool surLAction)
        {
            var appuis = 0;
            var bouton = surLAction ? _action : _annulation;
            bouton.clicked += () => appuis++;
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            Saisie(modale).value = "supprimer";
            yield return FinDeTransition();
            Doigt.Poser(Calques.panel, bouton.worldBound.center);
            modale.Fermer();
            yield return null;
            Doigt.Lever(Calques.panel, bouton.worldBound.center);
            Assert.That(appuis, Is.Zero);
            yield return FinDeTransition();

            modale.Ouvrir(Calques);
            Saisie(modale).value = "supprimer";
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, bouton.worldBound.center);
            Assert.That(appuis, Is.EqualTo(1), "rouverte, elle répond");
        }

        // Un second doigt ouvre la boîte : levé, le premier appuierait encore ce qu'elle couvre.
        [UnityTest]
        public IEnumerator Un_doigt_deja_pose_dessous_n_appuie_plus_une_fois_la_boite_ouverte()
        {
            var appuis = 0;
            var dessous = Bouton.DAction("Dessous");
            dessous.clicked += () => appuis++;
            Calques[Calque.Feuille].Add(dessous);
            yield return MiseEnPage();
            var place = dessous.worldBound.center;
            Doigt.Poser(Calques.panel, place);
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return null;
            Doigt.Lever(Calques.panel, place);
            Assert.That(appuis, Is.Zero);

            modale.Fermer();
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, place);
            Assert.That(appuis, Is.EqualTo(1), "elle répond ensuite");
        }

        // Sans le focus, la vue dessous n'entendrait plus le retour Android.
        [UnityTest]
        public IEnumerator Touchee_pendant_sa_sortie_elle_laisse_le_focus_a_la_vue_dessous()
        {
            var dessous = new VisualElement { focusable = true };
            Calques[Calque.Feuille].Add(dessous);
            Calques.Offrir(Calque.Feuille, new AccessibilityHierarchy(), dessous);
            var modale = new Modale("Titre", "Corps", _action, _annulation);
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            modale.Fermer();
            yield return null;
            Doigt.Toucher(Calques.panel, new Vector2(8f, 8f));
            yield return FinDeTransition();
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(dessous));
        }

        [UnityTest]
        public IEnumerator L_annulation_est_a_32_dp_sous_l_action_de_sa_largeur_et_la_boite_garde_le_focus()
        {
            var modale = new Modale("Titre", "Corps", _action, _annulation);
            modale.Ouvrir(Calques);
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(modale));
            yield return FinDeTransition();
            Assert.That(_annulation.worldBound.yMin - _action.worldBound.yMax, Is.EqualTo(32f));
            Assert.That((_annulation.worldBound.x, _annulation.worldBound.width), Is.EqualTo((_action.worldBound.x, _action.worldBound.width)));

            _action.Focus();
            modale.EnCours = true;
            yield return MiseEnPage();
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(modale), "l'action appuyée le perd, désactivée");
        }

        [UnityTest]
        public IEnumerator L_echec_s_ecrit_entre_les_deux_boutons_sans_rien_deplacer_et_l_ecart_grandit_a_200([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Montrer(taille, echelle);
            yield return FinDeTransition();
            Defilement(modale).ScrollTo(_annulation);
            yield return MiseEnPage();
            var (action, ecart) = (_action.worldBound, _annulation.worldBound.yMin - _action.worldBound.yMax);
            Assert.That(ecart, Is.EqualTo(32f).Within(Pixel));

            modale.Echec = Textes.Fr["attenteServeurInjoignable"];
            yield return MiseEnPage();
            yield return MiseEnPage();
            var echec = modale.Q(className: "modale__ecart").Q<LigneDeMessage>();
            var message = echec.Q<Texte>().worldBound;
            Assert.That(echec.Q<Icone>().text, Is.EqualTo(Icone.Avertissement));
            Assert.That(message.yMin - _action.worldBound.yMax, Is.EqualTo(8f).Within(Pixel));
            Assert.That(message.yMax, Is.LessThanOrEqualTo(_annulation.worldBound.yMin + Pixel));
            if (echelle == 1f)
                Assert.That((_action.worldBound, _annulation.worldBound.yMin - _action.worldBound.yMax), Is.EqualTo((action, ecart)));
            else
                Assert.That(_annulation.worldBound.yMin - _action.worldBound.yMax, Is.GreaterThan(ecart));
            VerifierVisible(echec.Q<Texte>());
        }

        // Ceux du dessin validé (documents/audit-visuel/directions/g/etats/, commun.css et feuilles.css) ; sans corps, la
        // consigne prend sa place.
        [UnityTest]
        public IEnumerator Ses_textes_ont_les_ecarts_du_dessin([Values] bool avecCorps)
        {
            var modale = avecCorps ? new Modale("Titre", "Corps", _action, _annulation, saisieRequise: ("Écris {0}", "oui")) : AvecMot();
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            var textes = modale.Query<Texte>().ToList();
            var (titre, consigne, boite) = (textes[0].worldBound, modale.Q(className: "modale__consigne").worldBound, Boite(modale).worldBound);
            Assert.That((titre.x - boite.x, titre.y - boite.y), Is.EqualTo((24f, 24f)));
            if (avecCorps)
                Assert.That((textes[1].worldBound.y - titre.yMax, consigne.y - textes[1].worldBound.yMax), Is.EqualTo((12f, 24f)));
            else
                Assert.That(consigne.y - titre.yMax, Is.EqualTo(12f));
            Assert.That((Saisie(modale).worldBound.y - consigne.yMax, _action.worldBound.y - Saisie(modale).worldBound.yMax), Is.EqualTo((8f, 24f)));
        }

        [UnityTest]
        public IEnumerator Le_champ_est_un_rectangle_de_60_dp_au_trait_de_2_en_accent_au_focus([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Montrer(taille);
            yield return FinDeTransition();
            var trait = modale.Q(className: "champ__contour");
            (float, float, string) Dessin() => (trait.worldBound.height, trait.resolvedStyle.borderLeftWidth, ColorUtility.ToHtmlStringRGB(trait.resolvedStyle.borderLeftColor));
            Assert.That(Dessin(), Is.EqualTo((60f, 2f, Trait)));
            Saisie(modale).Focus();
            yield return MiseEnPage();
            Assert.That(Dessin(), Is.EqualTo((60f, 2f, Accent)));
        }

        // Éteinte, puis prête, pressée et en cours (spec UX §2.6).
        [UnityTest]
        public IEnumerator Avec_un_mot_a_ecrire_l_action_est_rouge_une_fois_le_mot_ecrit([Values] bool sombre)
        {
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Regler(systeme => (systeme.ModeSombre, systeme.EchelleDesAnimations) = (sombre, 0f));
            Assert.That((FondDeLAction, Couleur(_action.Q<Texte>())), Is.EqualTo(sombre ? ("2A3329", "A9AEA3") : ("E3E8DD", "5C6157")), "sans le mot");

            Saisie(modale).value = "supprimer";
            yield return MiseEnPage();
            Assert.That((FondDeLAction, Couleur(_action.Q<Texte>())), Is.EqualTo((Rouge, SurLeRouge)));
            _action.Appuyer();
            yield return MiseEnPage();
            var couche = _action.Q(className: "bouton__couche");
            Assert.That((couche.resolvedStyle.opacity, Couleur(couche, Fond)), Is.EqualTo((0.1f, SurLeRouge)), "pressée");

            modale.EnCours = true;
            yield return MiseEnPage();
            Assert.That((FondDeLAction, Couleur(_action.Q<Indicateur>())), Is.EqualTo((Rouge, SurLeRouge)), "en cours");
        }

        [UnityTest]
        public IEnumerator Sans_mot_a_ecrire_l_action_garde_l_accent([Values] bool sombre)
        {
            new Modale("Titre", "Corps", _action, _annulation).Ouvrir(Calques);
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            Assert.That((FondDeLAction, Couleur(_action.Q<Texte>())), Is.EqualTo(sombre ? ("C9F7BE", "101310") : (Accent, "FDFBF6")));
        }

        // Demandé par le mainteneur le 1er janvier 2027 (PR #293) ; aux grandes polices, elle défile.
        [UnityTest]
        public IEnumerator Au_clavier_toute_la_boite_se_voit_sans_defiler([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Montrer(taille);
            yield return FinDeTransition();
            Saisie(modale).Focus();
            Saisie(modale).value = "supprimer";
            Reglages.HauteurDuClavier = Clavier(taille);
            yield return SuiviDuClavier();
            yield return MiseEnPage();

            var (boite, defilement) = (Boite(modale).worldBound, Defilement(modale));
            Assert.That((boite.yMin >= BarreDEtat, boite.yMax <= taille.y - Clavier(taille)), Is.EqualTo((true, true)), $"{boite}");
            Assert.That(defilement.contentContainer.layout.height, Is.LessThanOrEqualTo(defilement.contentViewport.layout.height + Pixel), "elle défile");
            foreach (var element in new VisualElement[] { modale.Q<Texte>(), modale.Q(className: "modale__consigne"), Saisie(modale), _action, _annulation })
                VerifierVisible(element);
        }

        // Un appui garde le clavier : en se fermant, il ôterait le bouton de sous le doigt.
        [UnityTest]
        public IEnumerator Au_clavier_elle_se_centre_au_dessus_de_lui_et_le_champ_et_les_deux_actions_s_atteignent(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            var (actions, annulations) = (0, 0);
            _action.clicked += () => actions++;
            _annulation.clicked += () => annulations++;
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Montrer(taille, echelle);
            yield return FinDeTransition();
            Saisie(modale).Focus();
            Saisie(modale).value = "supprimer";
            Reglages.HauteurDuClavier = Clavier(taille);
            yield return SuiviDuClavier();
            yield return MiseEnPage();

            var boite = Boite(modale).worldBound;
            Assert.That(boite.center.y, Is.EqualTo((BarreDEtat + taille.y - Clavier(taille)) / 2f).Within(Pixel));
            Assert.That(boite.yMax, Is.LessThan(taille.y - Clavier(taille)));
            VerifierVisible(Saisie(modale));
            VerifierVisible(_action);
            foreach (var bouton in new[] { _action, _annulation })
            {
                Defilement(modale).ScrollTo(bouton);
                yield return MiseEnPage();
                VerifierVisible(bouton);
                Doigt.Toucher(Calques.panel, bouton.worldBound.center);
            }
            Assert.That((actions, annulations), Is.EqualTo((1, 1)));
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(Saisie(modale)));
        }

        // Dans l'autre ordre, Unity laisserait le clavier ouvert.
        [UnityTest]
        public IEnumerator L_envoi_ote_le_focus_au_champ_avant_de_le_desactiver()
        {
            var modale = AvecMot();
            _action.clicked += () => modale.EnCours = true;
            modale.Ouvrir(Calques);
            Saisie(modale).value = "supprimer";
            yield return FinDeTransition();
            Saisie(modale).Focus();
            var activeAuDepart = new List<bool>();
            Saisie(modale).RegisterCallback<FocusOutEvent>(_ => activeAuDepart.Add(Saisie(modale).enabledInHierarchy));
            Doigt.Toucher(Calques.panel, _action.worldBound.center);
            Assert.That(activeAuDepart, Is.EqualTo(new[] { true }));
            yield return MiseEnPage();
            Assert.That(Saisie(modale).enabledInHierarchy, Is.False);

            modale.EnCours = false;
            yield return MiseEnPage();
            Assert.That(Saisie(modale).enabledInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator Sans_champ_elle_ne_suit_pas_le_clavier()
        {
            var modale = new Modale("Titre", "Corps", _action);
            modale.Ouvrir(Calques);
            Reglages.HauteurDuClavier = PanneauDeRendu.Clavier;
            yield return SuiviDuClavier();
            yield return FinDeTransition();
            Assert.That(Boite(modale).worldBound.center.y, Is.EqualTo(400f).Within(Pixel));
        }

        [UnityTest]
        public IEnumerator Rouverte_elle_repart_du_haut()
        {
            var modale = AvecMot();
            modale.Ouvrir(Calques);
            yield return Montrer(new Vector2Int(360, 500), 2f);
            yield return FinDeTransition();
            Defilement(modale).ScrollTo(_annulation);
            Assert.That(Defilement(modale).scrollOffset.y, Is.GreaterThan(0f));

            modale.Fermer();
            yield return FinDeTransition();
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(Defilement(modale).scrollOffset.y, Is.Zero);
        }

        // Simulée depuis Lato-Regular, la graisse élargirait le mot : 85 dp au lieu de 77 (mesuré le 1er janvier 2027,
        // 6000.3.30f1).
        [UnityTest]
        public IEnumerator Le_mot_de_la_consigne_est_en_Lato_gras()
        {
            var modale = AvecMot();
            var (gras, mot) = (new Texte(Texte.CorpsGras), Textes.Fr["supprimerMot"]);
            Calques[Calque.Ecran].Add(gras);
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            var consigne = modale.Q<Texte>(className: "modale__consigne");
            Assert.That(consigne.LargeurDe($"<b>{mot}</b>"), Is.EqualTo(gras.LargeurDe(mot)).Within(Pixel));
        }

        [UnityTest]
        public IEnumerator Ouverte_elle_est_seule_offerte_au_lecteur_d_ecran()
        {
            var ecran = new AccessibilityHierarchy();
            Calques.Offrir(Calque.Ecran, ecran);
            var modale = new Modale("Titre", "Corps", _action);
            modale.Ouvrir(Calques);
            yield return FinDeTransition();
            Assert.That(AssistiveSupport.activeHierarchy, Is.Not.SameAs(ecran));
            Assert.That(AssistiveSupport.activeHierarchy.rootNodes.Select(noeud => (noeud.label, noeud.frame.height > 0f)),
                Is.EqualTo(new[] { ("Titre", true), ("Corps", true), ("Action", true) }));

            modale.Fermer();
            Assert.That(AssistiveSupport.activeHierarchy, Is.SameAs(ecran));
        }

        Modale AvecMot() => Suppression(Textes.Fr, _action, _annulation);

        /// <summary>La confirmation de la suppression du compte : un titre et un mot à écrire, sans corps.</summary>
        internal static Modale Suppression(IReadOnlyDictionary<string, string> textes, Bouton action, Bouton annulation) =>
            new Modale(textes["supprimerTitre"], null, action, annulation, saisieRequise: (textes["supprimerConsigne"], textes["supprimerMot"]));
    }
}
