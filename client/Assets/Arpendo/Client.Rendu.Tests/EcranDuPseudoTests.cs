using System;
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
    /// <summary>La page du choix du pseudo, mise en page aux trois tailles d'écran du projet (spec UX §4, §4.1).</summary>
    public class EcranDuPseudoTests : TestsDeRendu
    {
        // Mesures arrondies au pixel de chaque côté.
        const float Pixel = 1f;

        // Une barre d'état ordinaire d'Android.
        const float Barre = 24f;

        static readonly Vector2Int[] Tailles = { new Vector2Int(360, 800), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

        // Un état de la spec UX §4.1 : ce que la page reçoit, puis ce qu'elle montre. Un état de plus est une ligne.
        sealed class Etat
        {
            public string Pseudo = "Theo", Donne, Message, Icone = "", Couleur = "5C6157";
            public IconeDeMessage Sorte;
            public bool EnCours, Continuer, Reessayer, Envoi;
        }

        // Les couleurs du mode clair (§1.5) : le message en on-surface-muted, sauf un refus ou un ⚠, en on-surface.
        const string Encre = "1A1D18";

        static readonly Dictionary<string, Etat> Etats = new Dictionary<string, Etat>
        {
            ["vide"] = new Etat { Pseudo = "", Donne = Textes.Fr["pseudoAide"], Message = "3 à 16 caractères, lettres, chiffres, tiret et souligné." },
            ["vérification"] = new Etat { Donne = Textes.Fr["pseudoVerification"], Message = "Vérification…", EnCours = true },
            ["invalide"] = new Etat { Pseudo = "Théo", Donne = "Pas de é dans un pseudo.", Message = "Pas de é dans un pseudo.", Sorte = IconeDeMessage.Erreur, Icone = Icone.Invalide, Couleur = Encre },
            ["pris"] = new Etat { Donne = "Theo est déjà pris.", Message = "Theo est déjà pris.", Sorte = IconeDeMessage.Erreur, Icone = Icone.Invalide, Couleur = Encre },
            ["disponible"] = new Etat { Donne = "Theo est disponible", Message = "Définitif", Sorte = IconeDeMessage.Valide, Icone = Icone.Valide, Continuer = true },
            ["envoi"] = new Etat { Donne = "Theo est disponible", Message = "Définitif", Sorte = IconeDeMessage.Valide, Icone = Icone.Valide, Envoi = true },
            ["serveur"] = new Etat
            {
                Donne = Textes.Fr["attenteServeurInjoignable"], Message = "Le serveur ne répond pas.", Sorte = IconeDeMessage.Avertissement, Icone = Icone.Avertissement, Couleur = Encre, Reessayer = true,
            },
            ["hors ligne"] = new Etat
            {
                Donne = Textes.Fr["pseudoHorsLigne"], Message = "Ton pseudo sera vérifié au retour du réseau.", Sorte = IconeDeMessage.Avertissement, Icone = Icone.Avertissement, Couleur = Encre,
            },
        };

        EcranDuPseudo _ecran;

        [SetUp]
        public void Poser() => Calques[Calque.Ecran].Add(_ecran = new EcranDuPseudo(Textes.Fr));

        TextField Saisie => _ecran.Champ.Saisie;

        TextElement Texte => Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();

        Texte Message => _ecran.Q<Texte>(className: "champ__message");

        Icone AuBout => Saisie.Q<Icone>();

        Icone Cadenas => _ecran.Q(className: "champ__pied").Q<Icone>();

        Bouton Continuer => _ecran.Q<Bouton>(className: "bouton--action");

        Bouton Reessayer => _ecran.Q<Bouton>(className: "bouton--secondaire");

        ScrollView Defilement => _ecran.Q<ScrollView>();

        Rect Fenetre => Defilement.contentViewport.worldBound;

        Rect Signe => _ecran.Q(className: "signe-de-pres__carre").worldBound;

        [UnityTest]
        public IEnumerator Chaque_etat_a_son_message_son_icone_et_ses_boutons()
        {
            foreach (var (nom, etat) in Etats)
            {
                yield return Montrer(etat, Tailles[0]);
                Assert.That((Message.text, Couleur(Message)), Is.EqualTo((etat.Message, etat.Couleur)), nom);
                Assert.That((AuBout.text, AuBout.resolvedStyle.display), Is.EqualTo((etat.Icone, etat.Icone == "" ? DisplayStyle.None : DisplayStyle.Flex)), nom);
                Assert.That(_ecran.Champ.Q<Indicateur>() != null, Is.EqualTo(etat.EnCours), nom);
                Assert.That((Continuer.Actif, Continuer.EnCours, Reessayer.worldBound.height > 0f), Is.EqualTo((etat.Continuer, etat.Envoi, etat.Reessayer)), nom);
                Assert.That(Cadenas.worldBound.height > 0f, Is.EqualTo(etat.Message == "Définitif"), nom);
            }
        }

        // Le titre et le champ aux repères de la spec, puis chaque élément sous le précédent.
        [UnityTest]
        public IEnumerator Tout_est_a_sa_place([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(Etats["serveur"], taille);
            var place = new Vector2(20f, taille.x - 40f);
            Assert.That(_ecran.Titre.worldBound.min, Is.EqualTo(new Vector2(20f, Barre + 8f)));
            Assert.That(Saisie.worldBound.y, Is.EqualTo(0.355f * taille.y).Within(Pixel));
            Assert.That(Message.worldBound.y - Saisie.worldBound.yMax, Is.EqualTo(8f));
            Assert.That((Reessayer.worldBound.y - Message.worldBound.yMax, Reessayer.worldBound.height), Is.EqualTo((12f, 48f)));
            Assert.That(new VisualElement[] { Saisie, Reessayer, Continuer }.Select(element => new Vector2(element.worldBound.x, element.worldBound.width)), Is.All.EqualTo(place));

            yield return Montrer(Etats["disponible"], taille);
            Assert.That(Message.worldBound.y - Saisie.worldBound.yMax, Is.EqualTo(8f), "« Définitif » à la même place");
            Assert.That((Cadenas.worldBound.x, Message.worldBound.x - Cadenas.worldBound.xMax), Is.EqualTo((20f, 4f)));
            Assert.That(Cadenas.worldBound.center.y, Is.EqualTo(Message.worldBound.center.y).Within(Pixel));
            Assert.That((AuBout.worldBound.size, AuBout.worldBound.xMax), Is.EqualTo((new Vector2(24f, 24f), taille.x - 20f)));
        }

        [UnityTest]
        public IEnumerator Le_signe_et_le_champ_ne_bougent_ni_d_un_etat_a_l_autre_ni_avec_le_clavier([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            yield return Montrer(Etats["vide"], taille, echelle);
            var (signe, saisie, titre) = (Signe, Saisie.worldBound, _ecran.Titre.worldBound);
            // Le champ descend avec le signe.
            var descente = signe.y - Interface.Signe.Carre(new Vector2(0.42f * taille.x, -0.12f * taille.y), 62f * 0.022f * taille.y).y;
            Assert.That(saisie.y, Is.EqualTo(0.355f * taille.y + descente).Within(Pixel));
            Assert.That(descente, echelle == 1f ? Is.EqualTo(0f).Within(Pixel) : Is.GreaterThan(30f));
            foreach (var clavier in new[] { false, true })
                foreach (var (nom, etat) in Etats)
                {
                    yield return Montrer(etat, taille, echelle, clavier);
                    Assert.That((Signe, Saisie.worldBound, _ecran.Titre.worldBound), Is.EqualTo((signe, saisie, titre)), $"{nom}, clavier {clavier}");
                }
        }

        [UnityTest]
        public IEnumerator Continuer_est_en_bas_ou_au_dessus_du_clavier([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            foreach (var (nom, etat) in Etats)
            {
                yield return Montrer(etat, taille);
                Assert.That(taille.y - Continuer.worldBound.yMax, Is.EqualTo(Mathf.Max(34f, 0.05f * taille.y)).Within(Pixel), nom);
                yield return Montrer(etat, taille, clavier: true);
                // À 360 × 800, « Réessayer » et le clavier ne laissent pas tout à fait la place des deux boutons.
                Assert.That(taille.y - Clavier(taille) - Continuer.worldBound.yMax, Is.EqualTo(taille.x == 360 && etat.Reessayer ? 3f : 12f).Within(Pixel), $"{nom}, clavier ouvert");
            }
        }

        // Rien d'utile sous l'arc des coins, ni sous une barre du système (spec UX §2.3).
        [UnityTest]
        public IEnumerator La_marge_du_bas_suit_la_zone_sure_et_les_coins([Values] bool barre)
        {
            Reglages.RayonDesCoins = 80f;
            yield return Montrer(Etats["disponible"], Tailles[0]);
            if (barre)
                yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 60f, 360f, 740f - Barre));
            Assert.That(800f - Continuer.worldBound.yMax, Is.EqualTo(barre ? 60f : Mathf.Max(40f, ZoneSure.MargeHorsDesCoins(16f, 80f))).Within(Pixel));
        }

        // Personne ne garde un pseudo sans avoir « Définitif » sous les yeux (spec UX §4.1), même en défilant.
        [UnityTest]
        public IEnumerator Definitif_se_voit_entier_des_que_continuer_se_voit([Values(1f, 1.15f, 1.3f, 1.6f, 2f)] float echelle)
        {
            yield return Montrer(Etats["disponible"], Tailles[0], echelle, clavier: true);
            foreach (var decalage in new[] { 0f, Defilement.verticalScroller.highValue / 2f, Defilement.verticalScroller.highValue })
            {
                Defilement.scrollOffset = new Vector2(0f, decalage);
                yield return MiseEnPage();
                Assert.That(Continuer.worldBound.yMin, Is.LessThan(Fenetre.yMax - 24f), "« Continuer » se voit, et se touche");
                Assert.That((Message.worldBound.yMin >= Fenetre.yMin, Message.worldBound.yMax <= Fenetre.yMax), Is.EqualTo((true, true)), $"« Définitif », défilé de {decalage}");
            }
        }

        [UnityTest]
        public IEnumerator Tout_defile_sous_le_signe_seulement_quand_il_depasse_et_chaque_bouton_s_atteint(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 1.6f, 2f)] float echelle, [Values] bool clavier)
        {
            foreach (var (nom, etat) in Etats)
            {
                yield return Montrer(etat, taille, echelle, clavier);
                var contenu = Continuer.worldBound.yMax + (clavier ? 12f : Mathf.Max(34f, 0.05f * taille.y) - 30f);
                Assert.That(Defilement.verticalScroller.highValue > Pixel, Is.EqualTo(contenu > Fenetre.yMax + Pixel), $"{nom}, {contenu} dans {Fenetre}");
                if (!clavier)
                    Assert.That(Defilement.verticalScroller.highValue, Is.LessThanOrEqualTo(Pixel), $"{nom}, clavier fermé, tout tient");
                foreach (var bouton in new[] { Reessayer, Continuer }.Where(bouton => bouton.worldBound.height > 0f))
                {
                    Defilement.ScrollTo(bouton);
                    yield return MiseEnPage();
                    Assert.That((bouton.worldBound.yMin >= Fenetre.yMin - Pixel, bouton.worldBound.yMax <= Fenetre.yMax + Pixel), Is.EqualTo((true, true)), $"{nom}, {bouton.Libelle}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Un_message_qui_change_ramene_le_champ_en_vue_et_l_envoi_ne_bouge_rien()
        {
            yield return Montrer(Etats["disponible"], Tailles[0], 2f, clavier: true);
            Defilement.scrollOffset = new Vector2(0f, Defilement.verticalScroller.highValue);
            yield return MiseEnPage();
            var defile = Defilement.scrollOffset.y;
            Assert.That(defile, Is.GreaterThan(0f));

            Afficher(Etats["envoi"]);
            yield return MiseEnPage();
            Assert.That(Defilement.scrollOffset.y, Is.EqualTo(defile), "l'indicateur reste sous le doigt");
            Afficher(Etats["pris"]);
            yield return MiseEnPage();
            Assert.That(Defilement.scrollOffset.y, Is.Zero);
        }

        // type-hero (spec UX §1.2, §4.1) : une part de la largeur de l'écran, jamais l'échelle de police, 12 dp au moins.
        [UnityTest]
        public IEnumerator Le_pseudo_est_au_plus_grand_et_rapetisse_pour_tenir_entier_sur_sa_ligne([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            yield return Montrer(Etats["disponible"], taille, echelle, clavier: true);
            var saisie = Saisie.worldBound;
            var corps = new List<float>();
            foreach (var pseudo in new[] { "Theo", "Marcheur_du_soir", "WWWWWWWWWWWWWWWW", "Theo" })
            {
                Saisie.value = "";
                Saisie.SelectRange(0, 0);
                // Tapé : le champ d'Unity défile en largeur après chaque frappe qui dépasse, et garde ce décalage.
                foreach (var lettre in pseudo)
                    Envoyer(KeyDownEvent.GetPooled(lettre, KeyCode.None, EventModifiers.None), Texte);
                yield return MiseEnPage();
                var largeur = Texte.MeasureTextSize(pseudo, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
                Assert.That((Saisie.value, Texte.worldBound.x), Is.EqualTo((pseudo, 20f)), "rien n'a défilé");
                Assert.That(20f + largeur + 1f, Is.LessThanOrEqualTo(AuBout.worldBound.x - 8f), "le curseur compris, à space-2 de l'icône");
                Assert.That(Saisie.worldBound, Is.EqualTo(saisie), "le trait garde sa place");
                corps.Add(Texte.resolvedStyle.fontSize);
            }
            Assert.That((corps[0], corps[3]), Is.EqualTo((0.24f * taille.x, 0.24f * taille.x)));
            Assert.That(corps[1], Is.LessThan(corps[0]));
            Assert.That(corps[2], Is.InRange(12f, corps[1]));
        }

        // Le focus perdu fermerait le clavier, et le bouton descendrait de sous le doigt.
        [UnityTest]
        public IEnumerator Toucher_une_action_garde_le_focus_au_champ_et_l_appui()
        {
            var appuis = 0;
            _ecran.ContinuerDemande += () => appuis++;
            _ecran.ReessayerDemande += () => appuis++;
            _ecran.Afficher("message", peutContinuer: true, peutReessayer: true);
            _ecran.Champ.PrendreLeFocus();
            yield return MiseEnPage();
            foreach (var bouton in new[] { Continuer, Reessayer })
            {
                var place = bouton.worldBound.center;
                Envoyer(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = place }));
                Assert.That(AuChamp, Is.True);
                Envoyer(PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = place }));
            }
            Assert.That(appuis, Is.EqualTo(2));

            // Ailleurs, le toucher ferme le clavier.
            Envoyer(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = new Vector2(180f, 600f) }));
            Assert.That(AuChamp, Is.False);
        }

        // Le bandeau passe par-dessus le signe, jamais sur le titre (spec UX §2.4).
        [UnityTest]
        public IEnumerator Le_bandeau_se_pose_sous_le_titre([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 2f)] float echelle)
        {
            var bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>()) { LigneAuDessus = _ecran.Titre };
            Calques[Calque.Bandeau].Add(bandeau);
            bandeau.Afficher(new Dictionary<ConditionDuBandeau, string> { [ConditionDuBandeau.PasDeReseau] = Textes.Fr["bandeauPasDeReseau"] });
            yield return Montrer(Etats["hors ligne"], taille, echelle, clavier: true);
            Assert.That(bandeau.Q(className: "bandeau").worldBound.y, Is.EqualTo(_ecran.Titre.worldBound.yMax + 16f).Within(Pixel));
            if (echelle < 2f)
                Assert.That(bandeau.Q(className: "bandeau").worldBound.yMax, Is.LessThan(Saisie.worldBound.y), "le pseudo se lit sous lui");
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_l_ecran_de_haut_en_bas_et_reessayer_seulement_affiche()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            yield return Montrer(Etats["disponible"], Tailles[0]);
            var titre = Textes.Fr["pseudoTitre"];
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { titre, titre, "Définitif", "Continuer" }), "ni la coche, ni le cadenas, ni les têtes du signe");
            Assert.That(hierarchie.rootNodes[1].value, Is.EqualTo("Theo"));

            yield return Montrer(Etats["serveur"], Tailles[0]);
            Assert.That(Lus(hierarchie).Skip(2), Is.EqualTo(new[] { "Le serveur ne répond pas.", "Réessayer", "Continuer" }));
        }

        // Un autre compte peut arriver sur l'écran : le pseudo tapé avant lui n'y est plus.
        [UnityTest]
        public IEnumerator Repose_l_ecran_fait_lire_le_champ_remis_a_vide()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            _ecran.Champ.Saisie.value = "Alex";
            yield return MiseEnPage();
            _ecran.RemoveFromHierarchy();
            yield return MiseEnPage();

            Calques[Calque.Ecran].Add(_ecran);
            _ecran.Champ.Valeur = "";
            yield return MiseEnPage();
            Assert.That(hierarchie.rootNodes[1].value, Is.Empty);
        }

        static float Clavier(Vector2Int taille) => PanneauDeRendu.Clavier / PanneauDeRendu.Hauteur * taille.y;

        bool AuChamp => Calques.panel.focusController.focusedElement == Saisie;

        void Afficher(Etat etat) => _ecran.Afficher(etat.Donne, etat.Sorte, etat.EnCours, etat.Continuer, etat.Reessayer, etat.Envoi);

        // Clavier ouvert, le champ a le focus.
        IEnumerator Montrer(Etat etat, Vector2Int taille, float echelle = 1f, bool clavier = false)
        {
            Redimensionner(taille);
            _ecran.Champ.Valeur = etat.Pseudo;
            Afficher(etat);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure, systeme.HauteurDuClavier) =
                (echelle, new Rect(0f, 0f, taille.x, taille.y - Barre), clavier ? Clavier(taille) : 0f));
            if (clavier)
                _ecran.Champ.PrendreLeFocus();
            yield return SuiviDuClavier();
        }

        void Envoyer(EventBase evenement, VisualElement cible = null)
        {
            using (evenement)
            {
                evenement.target = cible;
                (cible ?? Calques.panel.visualTree).SendEvent(evenement);
            }
        }

        static string Couleur(VisualElement element) => ColorUtility.ToHtmlStringRGB(element.resolvedStyle.color);
    }
}
