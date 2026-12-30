using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// La page verte de l'attente, de la Connexion et de la mise à jour, mise en page (spec UX §2.1, §4, §11.2),
    /// aux trois tailles d'écran du projet.
    /// </summary>
    public class EcransDeMarqueTests : TestsDeRendu
    {
        // Mesures arrondies au pixel de chaque côté.
        const float Pixel = 1f;

        static readonly Vector2Int[] Tailles = { new Vector2Int(360, 800), new Vector2Int(411, 914), new Vector2Int(461, 1024) };

        // Un état de plus est une ligne.
        static readonly Dictionary<string, Func<EcranDeMarque>> Etats = new Dictionary<string, Func<EcranDeMarque>>
        {
            ["attente"] = () => new EcranDAttente(Textes.Fr),
            ["échec"] = () => Attente(echec: true),
            ["prêt"] = () => Connexion(),
            ["en cours"] = () => Connexion(enCours: true),
            ["hors ligne"] = () => Connexion(horsLigne: true),
            ["message"] = () => Connexion(message: Textes.Fr["connexionEchec"]),
            ["mise à jour"] = () => new EcranDeMiseAJour(Textes.Fr),
        };

        [UnityTest]
        public IEnumerator Le_signe_est_a_sa_place_dans_l_ecran_et_le_relief_dans_le_meme_carre([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            // Des barres du système n'y changent rien : les repères sont ceux de l'écran.
            yield return Montrer(Connexion(), taille, zoneSure: new Rect(0f, 48f, taille.x, taille.y - 96f));
            var signe = Calques.Q<Signe>().worldBound;
            var cote = Mathf.Min(0.52f * taille.x, 0.25f * taille.y);
            Assert.That(signe.width, Is.EqualTo(cote).Within(Pixel));
            // Le centre de l'hexagone dans le carré de signe-arpendo.svg.
            Assert.That(signe.x + 29.7f / 62f * cote, Is.EqualTo(0.58f * taille.x).Within(Pixel));
            Assert.That(signe.y + 28.7f / 62f * cote, Is.EqualTo(0.31f * taille.y).Within(Pixel));
            Assert.That(Calques.Query<Forme>().ToList().Select(forme => forme.worldBound), Is.EqualTo(new[] { signe, signe }));
        }

        [UnityTest]
        public IEnumerator Le_relief_le_signe_le_nom_et_l_action_ne_bougent_dans_aucun_etat_a_aucune_echelle_de_police([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(Etats["prêt"](), taille);
            var (marque, action) = (Marque(), Action().y);
            foreach (var echelle in new[] { 1f, 2f })
                foreach (var etat in Etats)
                {
                    yield return Montrer(etat.Value(), taille, echelle);
                    Assert.That(Marque(), Is.EqualTo(marque), $"{etat.Key}, {echelle}");
                    // À 200 %, le corps de la mise à jour pousse l'action, qui défile avec lui.
                    if (Action().height > 0f && !(echelle == 2f && etat.Key == "mise à jour"))
                        Assert.That(Action().y, Is.EqualTo(action), $"l'action, {etat.Key}, {echelle}");
                }
        }

        [UnityTest]
        public IEnumerator Le_nom_occupe_la_largeur_et_ce_qui_suit_descend_jusqu_a_30_dp_du_bord([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(Connexion(), taille);
            var nom = Calques.Q<Logotype>();
            // Du trait du A à celui du o : la ligne compte en plus leurs blancs, 4,6 % du corps, et un interlettrage de 2 %.
            var ligne = nom.MeasureTextSize(nom.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            Assert.That(ligne - 0.066f * nom.resolvedStyle.fontSize, Is.EqualTo(taille.x - 40f).Within(Pixel));
            Assert.That(nom.worldBound.x, Is.EqualTo(20f).Within(Pixel));

            var accroche = Texte("prends du terrain").worldBound;
            Assert.That((accroche.x, accroche.y - nom.worldBound.yMax), Is.EqualTo((20f, 8f)));
            var phrase = Texte(Textes.Fr["connexionAcceptation"]).worldBound;
            Assert.That((phrase.x, phrase.y - Action().yMax), Is.EqualTo((20f, 8f)));
            var liens = Liens().Select(lien => lien.worldBound).ToArray();
            Assert.That(liens.Select(lien => (lien.y - phrase.yMax, lien.height, taille.y - lien.yMax)), Is.All.EqualTo((0f, 48f, 30f)));
            Assert.That((liens[0].x, liens[1].x - liens[0].xMax), Is.EqualTo((20f, 24f)));

            yield return Montrer(Etats["mise à jour"](), taille);
            var (titre, corps) = (Texte(Textes.Fr["miseAJourTitre"]).worldBound, Texte(Textes.Fr["miseAJourCorps"]).worldBound);
            Assert.That((titre.y, corps.y, Action().y - corps.yMax), Is.EqualTo((accroche.y, titre.yMax, 16f)));
        }

        // Une barre du système plus haute, ou des coins plus ronds, montent le nom et ce qui le suit : rien d'utile
        // sous l'arc (spec UX §2.3).
        [UnityTest]
        public IEnumerator La_marge_du_bas_suit_la_zone_sure_et_les_coins([Values] bool barre)
        {
            var taille = Tailles[0];
            Reglages.RayonDesCoins = 80f;
            yield return Montrer(Connexion(), taille, zoneSure: barre ? new Rect(0f, 60f, 360f, 740f) : (Rect?)null);
            Assert.That(taille.y - Liens()[0].worldBound.yMax, Is.EqualTo(barre ? 60f : ZoneSure.MargeHorsDesCoins(16f, 80f)).Within(Pixel));
            Assert.That(Texte("prends du terrain").worldBound.y - Calques.Q<Logotype>().worldBound.yMax, Is.EqualTo(8f).Within(Pixel));
        }

        [UnityTest]
        public IEnumerator Le_contenu_defile_seulement_quand_il_depasse_et_l_action_s_atteint_toujours(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 1.6f, 2f)] float echelle)
        {
            foreach (var etat in Etats)
            {
                yield return Montrer(etat.Value(), taille, echelle);
                var defilement = Calques.Q<ScrollView>();
                var fenetre = defilement.contentViewport.worldBound;
                var affiches = Calques.Query<TextElement>().Where(texte => texte.worldBound.height > 0f && defilement.contentContainer.Contains(texte)).ToList()
                    .Concat<VisualElement>(Calques.Query<Bouton>().Where(bouton => bouton.worldBound.height > 0f).ToList()).ToArray();
                var depasse = affiches.Any(element => element.worldBound.yMax > fenetre.yMax + Pixel / 2f);
                Assert.That(defilement.verticalScroller.highValue > Pixel / 2f, Is.EqualTo(depasse), $"{etat.Key}, {echelle}");
                if (echelle == 1f)
                    Assert.That(depasse, Is.False, etat.Key);
                if (echelle == 2f && etat.Key == "mise à jour")
                    Assert.That(depasse, Is.True, "le corps de la mise à jour dépasse à 200 %");

                foreach (var bouton in Calques.Query<Bouton>().Where(bouton => bouton.worldBound.height > 0f).ToList())
                {
                    defilement.ScrollTo(bouton);
                    yield return MiseEnPage();
                    Assert.That((bouton.worldBound.yMin >= fenetre.yMin - Pixel, bouton.worldBound.yMax <= fenetre.yMax + Pixel), Is.EqualTo((true, true)), $"{etat.Key}, {bouton.Libelle}");
                }
            }
        }

        // Le glyphe est l'avertissement des deux messages, un échec compris (spec UX §1.5, §4).
        [UnityTest]
        public IEnumerator Un_message_prend_la_place_de_l_accroche_avec_son_glyphe([Values] bool sombre)
        {
            var attente = Attente(echec: false);
            yield return Montrer(attente, Tailles[0], sombre: sombre);
            var accroche = Texte("prends du terrain");
            var place = accroche.worldBound.y;
            Assert.That(Glyphe().worldBound.height, Is.Zero);

            attente.AfficherLEchec(true);
            yield return MiseEnPage();
            var message = Texte("Le serveur ne répond pas.");
            Assert.That((accroche.worldBound.height, message.worldBound.y), Is.EqualTo((0f, place)));
            Assert.That((Glyphe().text, Couleur(Glyphe()), Couleur(message)), Is.EqualTo((Icone.Avertissement, "F5C77E", sombre ? "EDEAE0" : "FDFBF6")));
            Assert.That(Glyphe().worldBound.center.y, Is.EqualTo(message.worldBound.center.y).Within(Pixel), "une seule ligne");

            attente.AfficherLEchec(false);
            yield return MiseEnPage();
            Assert.That((accroche.worldBound.y, message.worldBound.height), Is.EqualTo((place, 0f)));
        }

        // À 200 %, l'action touchée est plus bas que le message qu'elle amène.
        [UnityTest]
        public IEnumerator Un_message_se_lit_meme_si_le_joueur_a_defile()
        {
            var connexion = Connexion();
            yield return Montrer(connexion, Tailles[0], 2f);
            var defilement = Calques.Q<ScrollView>();
            defilement.scrollOffset = new Vector2(0f, defilement.verticalScroller.highValue);
            yield return MiseEnPage();
            Assert.That(defilement.scrollOffset.y, Is.GreaterThan(0f));

            connexion.Afficher(enCours: true);
            yield return MiseEnPage();
            Assert.That(defilement.scrollOffset.y, Is.GreaterThan(0f), "l'indicateur reste sous les yeux");
            connexion.Afficher(message: "message");
            yield return MiseEnPage();
            Assert.That(defilement.scrollOffset.y, Is.Zero);
        }

        // La même page verte, bord à bord, sous les barres du système (spec UX §2.3).
        [UnityTest]
        public IEnumerator Le_fond_est_vert_bord_a_bord_et_les_textes_en_on_frame([Values] bool sombre)
        {
            foreach (var etat in Etats)
            {
                yield return Montrer(etat.Value(), Tailles[0], sombre: sombre, zoneSure: new Rect(0f, 48f, 360f, 700f));
                var page = Calques.Q<EcranDeMarque>();
                Assert.That((page.worldBound, ColorUtility.ToHtmlStringRGB(page.resolvedStyle.backgroundColor)), Is.EqualTo((new Rect(0f, 0f, 360f, 800f), sombre ? "0E2B17" : "123D1E")));
                var textes = page.Query<Label>().Where(texte => texte.worldBound.height > 0f && !(texte is Icone) && texte.GetFirstAncestorOfType<Bouton>()?.ClassListContains("bouton--lien") != false).ToList();
                Assert.That(textes.Select(Couleur), Is.Not.Empty.And.All.EqualTo(sombre ? "EDEAE0" : "FDFBF6"), etat.Key);
            }
        }

        [UnityTest]
        public IEnumerator Reessayer_se_demande_et_l_ecran_attend_qu_on_lui_dise()
        {
            var demandes = 0;
            var attente = Attente(echec: true);
            attente.ReessayerDemande += () => demandes++;
            yield return Montrer(attente, Tailles[0]);
            attente.Q<Bouton>().Appuyer();
            Assert.That(demandes, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_ne_lit_que_ce_que_l_attente_affiche()
        {
            var hierarchie = new AccessibilityHierarchy();
            var attente = Attente(echec: false);
            attente.AjouterA(hierarchie);
            yield return Montrer(attente, Tailles[0]);
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain" }));

            attente.AfficherLEchec(true);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "Le serveur ne répond pas.", "Réessayer" }));

            Calques[Calque.Ecran].style.display = DisplayStyle.None;
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.Empty, "un calque masqué ne se lit plus");

            Calques[Calque.Ecran].style.display = DisplayStyle.Flex;
            yield return MiseEnPage();
            attente.RemoveFromHierarchy();
            attente.AfficherLEchec(false);
            Calques[Calque.Ecran].Add(attente);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain" }), "reposé, l'écran ne garde rien de l'échec");
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_la_mise_a_jour_de_haut_en_bas()
        {
            var hierarchie = new AccessibilityHierarchy();
            var miseAJour = new EcranDeMiseAJour(Textes.Fr);
            miseAJour.AjouterA(hierarchie);
            yield return Montrer(miseAJour, Tailles[0]);
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", Textes.Fr["miseAJourTitre"], Textes.Fr["miseAJourCorps"], "Mettre à jour" }));
        }

        // Si rien ne s'est ouvert, l'écran n'en sait rien : le second appui rouvre la fiche.
        [UnityTest]
        public IEnumerator La_mise_a_jour_ouvre_la_fiche_du_magasin_autant_de_fois_qu_on_la_touche()
        {
            var ouvertes = new List<string>();
            yield return Montrer(new EcranDeMiseAJour(Textes.Fr, ouvertes.Add), Tailles[0]);
            Calques.Q<Bouton>().Appuyer();
            Calques.Q<Bouton>().Appuyer();
            Assert.That(ouvertes, Is.EqualTo(Enumerable.Repeat("https://play.google.com/store/apps/details?id=" + Application.identifier, 2)));
        }

        static EcranDAttente Attente(bool echec)
        {
            var attente = new EcranDAttente(Textes.Fr);
            attente.AfficherLEchec(echec);
            return attente;
        }

        static EcranDeConnexion Connexion(bool enCours = false, bool horsLigne = false, string message = null)
        {
            var connexion = new EcranDeConnexion(Textes.Fr, "", "");
            connexion.Afficher(enCours, horsLigne, message);
            return connexion;
        }

        IEnumerator Montrer(EcranDeMarque ecran, Vector2Int taille, float echelle = 1f, bool sombre = false, Rect? zoneSure = null)
        {
            Calques[Calque.Ecran].Clear();
            Calques[Calque.Ecran].Add(ecran);
            Redimensionner(taille);
            yield return Regler(systeme =>
                (systeme.EchelleDePolice, systeme.ModeSombre, systeme.ZoneSure) = (echelle, sombre, zoneSure ?? systeme.ZoneSure));
        }

        (Rect Ombre, Rect Lumiere, Rect Signe, Rect Nom) Marque() =>
            (Calques.Q(className: "ecran-de-marque__ombre").worldBound, Calques.Q(className: "ecran-de-marque__lumiere").worldBound,
                Calques.Q<Signe>().worldBound, Calques.Q<Logotype>().worldBound);

        Rect Action() => Calques.Q<Bouton>().worldBound;

        Bouton[] Liens() => Calques.Query<Bouton>(className: "bouton--lien").ToList().ToArray();

        Icone Glyphe() => Calques.Q<Icone>(className: "ecran-de-marque__glyphe");

        // Hors de la réserve, invisible.
        Texte Texte(string contenu) => Calques.Query<Texte>().Where(texte => texte.text == contenu && texte.resolvedStyle.visibility == Visibility.Visible).First();

        static string Couleur(Label texte) => ColorUtility.ToHtmlStringRGB(texte.resolvedStyle.color);
    }
}
