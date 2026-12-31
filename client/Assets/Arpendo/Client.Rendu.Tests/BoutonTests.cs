using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Les boutons, mis en page au thème du jeu (spec UX §1.3 à §1.6, §1.9).</summary>
    public class BoutonTests : TestsDeRendu
    {
        const string Fond = "--pointe-fond", Contour = "--pointe-contour";

        [UnityTest]
        public IEnumerator Le_bouton_d_action_a_la_hauteur_de_son_palier_et_la_couleur_d_accent([Values(360, 461)] int largeur)
        {
            var bouton = Poser(Bouton.DAction("Réessayer"));
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(_ => { });
            Assert.That(bouton.layout.height, Is.EqualTo(largeur == 360 ? 58f : 64f));
            Assert.That((Couleur(Surface(bouton), Fond), Couleur(Libelle(bouton))), Is.EqualTo(("123D1E", "FDFBF6")));
        }

        // Le jour, l'accent est le fond de la page (spec UX §1.9).
        [UnityTest]
        public IEnumerator Sur_une_page_verte_le_bouton_d_action_s_inverse_le_jour([Values] bool sombre)
        {
            var page = new VisualElement();
            page.AddToClassList("page-verte");
            Calques[Calque.Ecran].Add(page);
            var bouton = Bouton.DAction("Réessayer");
            page.Add(bouton);
            yield return Regler(systeme => (systeme.ModeSombre, systeme.EchelleDesAnimations) = (sombre, 0f));
            Assert.That((Couleur(Surface(bouton), Fond), Couleur(Libelle(bouton))), Is.EqualTo(sombre ? ("C9F7BE", "101310") : ("FDFBF6", "123D1E")));

            bouton.Appuyer();
            yield return MiseEnPage();
            Assert.That((Couche(bouton).resolvedStyle.opacity, Couleur(Couche(bouton), Fond)), Is.EqualTo(sombre ? (1f, "D2F8C8") : (0.1f, "123D1E")));
        }

        // Son nom ne se lit qu'au lecteur d'écran (spec UX §1.8, §1.9).
        [UnityTest]
        public IEnumerator Le_bouton_fleche_a_la_taille_de_son_palier_a_toute_echelle_et_son_icone_seule([Values(360, 461)] int largeur, [Values(1f, 2f)] float echelle)
        {
            var bouton = Poser(Bouton.Fleche("Rejoindre"));
            var hierarchie = new AccessibilityHierarchy();
            bouton.AjouterA(hierarchie);
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            Assert.That(bouton.layout.size, Is.EqualTo(largeur == 360 ? new Vector2(84f, 60f) : new Vector2(90f, 66f)));
            var icone = bouton.Q<Icone>();
            Assert.That((icone.text, Couleur(icone), Couleur(Surface(bouton), Fond)), Is.EqualTo((Icone.Fleche, "FDFBF6", "123D1E")));
            Assert.That((icone.worldBound.center, icone.layout.size), Is.EqualTo((bouton.worldBound.center, new Vector2(24f, 24f))));
            Assert.That((bouton.Q<Texte>().worldBound.height, Lus(hierarchie).Single()), Is.EqualTo((0f, "Rejoindre")));
        }

        [UnityTest]
        public IEnumerator Eteinte_la_fleche_se_lit_en_retrait_et_en_cours_son_indicateur_la_remplace()
        {
            var bouton = Poser(Bouton.Fleche("Rejoindre"));
            var icone = bouton.Q<Icone>();
            bouton.Actif = false;
            yield return MiseEnPage();
            Assert.That((Couleur(Surface(bouton), Fond), Couleur(icone)), Is.EqualTo(("E3E8DD", "5C6157")));

            bouton.EnCours = true;
            yield return MiseEnPage();
            Assert.That((Couleur(Surface(bouton), Fond), Couleur(bouton.Q<Indicateur>())), Is.EqualTo(("123D1E", "FDFBF6")));
            Assert.That((icone.resolvedStyle.visibility, bouton.layout.size), Is.EqualTo((Visibility.Hidden, new Vector2(84f, 60f))));
        }

        [UnityTest]
        public IEnumerator Un_bouton_a_icone_seule_garde_une_cible_de_48_dp_et_sa_couleur([Values] bool sombre)
        {
            var bouton = Poser(Bouton.AIcone(Icone.Coller, "Coller"));
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ModeSombre) = (2f, sombre));
            Assert.That((bouton.layout.size, Couleur(bouton.Q<Icone>()), bouton.Q<Icone>().worldBound.center), Is.EqualTo((new Vector2(48f, 48f), sombre ? "A9AEA3" : "5C6157", bouton.worldBound.center)));
        }

        [UnityTest]
        public IEnumerator Le_bouton_flottant_est_un_hexagone_de_54_par_62_dp_a_icone_seule_a_toute_echelle([Values(1f, 2f)] float echelle, [Values] bool sombre)
        {
            var bouton = Poser(Bouton.Flottant(Icone.Recentrer, "Recentrer"));
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ModeSombre) = (echelle, sombre));

            Assert.That((bouton.layout.size, Surface(bouton).worldBound), Is.EqualTo((new Vector2(54f, 62f), bouton.worldBound)));
            Assert.That((Couleur(Surface(bouton), "--hexagone-fond"), Couleur(Surface(bouton), "--hexagone-contour")), Is.EqualTo(sombre ? ("C9F7BE", "173F21") : ("FDFBF6", "123D1E")));
            var icone = bouton.Q<Icone>();
            Assert.That((icone.text, Couleur(icone)), Is.EqualTo((Icone.Recentrer, sombre ? "101310" : "123D1E")));
            Assert.That((icone.worldBound.center, icone.layout.size), Is.EqualTo((bouton.worldBound.center, new Vector2(24f, 24f))));
            Assert.That(bouton.Q<Texte>().worldBound.height, Is.Zero, "le libellé ne s'affiche pas");
        }

        // Animations coupées, pour lire l'état pressé sans attendre sa transition (spec UX §1.5, §1.6).
        [UnityTest]
        public IEnumerator Presse_il_retrecit_a_0_98_et_prend_son_etat_presse()
        {
            var action = Poser(Bouton.DAction("Action"));
            var sansAccent = new[]
            {
                Poser(Bouton.Secondaire("Secondaire")), Poser(Bouton.Texte("Texte")), Poser(Bouton.Google("Google")), Poser(Bouton.Flottant(Icone.Recentrer, "Flottant")),
                Poser(Bouton.AIcone(Icone.Coller, "Coller")),
            };
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            foreach (var bouton in sansAccent.Append(action))
                bouton.Appuyer();
            yield return MiseEnPage();
            Assert.That(action.resolvedStyle.scale.value.x, Is.EqualTo(0.98f));
            Assert.That((Couche(action).resolvedStyle.opacity, Couleur(Couche(action), Fond)), Is.EqualTo((1f, "052D11")));
            Assert.That(sansAccent.Select(bouton => Couche(bouton).resolvedStyle.opacity), Is.All.EqualTo(0.1f));
        }

        [UnityTest]
        public IEnumerator L_appui_passe_en_fondu_sans_rien_redessiner()
        {
            var bouton = Poser(Bouton.DAction("Action"));
            yield return MiseEnPage();
            var (couche, dessins) = (Couche(bouton), 0);
            foreach (var pointe in bouton.Query<Pointe>().ToList())
                pointe.generateVisualContent += _ => dessins++;

            Doigt.Poser(Calques.panel, bouton.worldBound.center);
            var opacites = new List<float>();
            for (var fin = Time.realtimeSinceStartup + 0.3f; Time.realtimeSinceStartup < fin;)
            {
                yield return null;
                opacites.Add(couche.resolvedStyle.opacity);
            }
            Doigt.Lever(Calques.panel, bouton.worldBound.center);
            Assert.That((opacites.Any(opacite => opacite > 0f && opacite < 1f), opacites.Last(), dessins), Is.EqualTo((true, 1f, 0)));
        }

        // Le thème d'Unity estompe tout élément désactivé : le libellé n'y serait plus lisible.
        [UnityTest]
        public IEnumerator Desactive_il_change_de_couleurs_et_ne_s_estompe_pas()
        {
            var (action, secondaire, texte) = (Poser(Bouton.DAction("Action")), Poser(Bouton.Secondaire("Secondaire")), Poser(Bouton.Texte("Texte")));
            var boutons = new[] { action, secondaire, texte };
            foreach (var bouton in boutons)
                bouton.Actif = false;
            yield return MiseEnPage();
            Assert.That(boutons.Select(bouton => (bouton.resolvedStyle.opacity, Couleur(Libelle(bouton)))), Is.All.EqualTo((1f, "5C6157")));
            Assert.That((Couleur(Surface(action), Fond), Couleur(Surface(secondaire), Contour)), Is.EqualTo(("E3E8DD", "C7C3B5")));

            action.EnCours = true;
            yield return MiseEnPage();
            Assert.That(Couleur(Surface(action), Fond), Is.EqualTo("123D1E"), "l'action lancée garde son accent");
        }

        [UnityTest]
        public IEnumerator Le_bouton_secondaire_a_48_dp_de_haut_et_son_contour_en_accent()
        {
            var bouton = Poser(Bouton.Secondaire("Réessayer"));
            yield return MiseEnPage();
            Assert.That((bouton.layout.height, Couleur(Surface(bouton), Contour), Couleur(Libelle(bouton))), Is.EqualTo((48f, "123D1E", "123D1E")));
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
        public IEnumerator Un_libelle_trop_long_se_replie_et_le_bouton_grandit_sans_toucher_la_pointe([Values(360, 461)] int largeur)
        {
            var boutons = new[] { Poser(Bouton.DAction("Se connecter avec un compte Google")), Poser(Bouton.Secondaire("Se connecter avec un compte Google")) };
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(systeme => systeme.EchelleDePolice = 2f);
            foreach (var bouton in boutons)
            {
                // Deux lignes de type-body à 200 %, et space-2 de part et d'autre.
                Assert.That(bouton.layout.height, Is.EqualTo(2f * (largeur == 360 ? 48f : 54f) + 16f).Within(1f));
                Assert.That(Surface(bouton).worldBound, Is.EqualTo(bouton.worldBound));
                Assert.That(Libelle(bouton).worldBound.xMin - bouton.worldBound.xMin, Is.GreaterThanOrEqualTo(largeur == 360 ? 16f : 18f), "l'avancée");
            }
        }

        // La cible est le rectangle : ses coins, hors de la surface, répondent aussi (spec UX §1.4).
        [UnityTest]
        public IEnumerator Un_bouton_en_pointe_se_touche_dans_tout_son_rectangle()
        {
            var bouton = Poser(Bouton.DAction("Action"));
            yield return MiseEnPage();
            Assert.That(Calques.panel.Pick(bouton.worldBound.min + Vector2.one), Is.SameAs(bouton));
        }

        Bouton Poser(Bouton bouton)
        {
            Calques[Calque.Ecran].Add(bouton);
            return bouton;
        }

        static VisualElement Surface(Bouton bouton) => bouton.Q(className: "bouton__fond");

        static VisualElement Couche(Bouton bouton) => bouton.Q(className: "bouton__couche");

        static Texte Libelle(Bouton bouton) => bouton.Q<Texte>();

        static string Couleur(VisualElement element, string variable) =>
            element.customStyle.TryGetValue(new CustomStyleProperty<Color>(variable), out var couleur) ? ColorUtility.ToHtmlStringRGB(couleur) : null;
    }
}
