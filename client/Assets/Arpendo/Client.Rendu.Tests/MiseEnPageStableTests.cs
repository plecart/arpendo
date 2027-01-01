using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Une page qui pose une taille ou une place d'après une géométrie mesurée se fixe en une image, à une densité où un
    /// dp n'est pas un nombre entier de pixels. UI Toolkit y arrondit la hauteur d'un élément selon sa place : une mesure
    /// qui dépend de ce qu'elle a fait bouger peut ne jamais se fixer. Unity écrit alors une erreur à chaque image, et une
    /// erreur que le test n'attend pas le fait rougir.
    /// </summary>
    public class MiseEnPageStableTests : TestsDeRendu
    {
        // Les pixels dont descend la page : l'arrondi dépend de la place.
        const int Places = 16;

        static readonly Dictionary<string, Func<VisualElement>> Etats = new Dictionary<string, Func<VisualElement>>
        {
            ["attente"] = () => new EcranDAttente(Textes.Fr),
            ["attente, échec"] = () => Regle(new EcranDAttente(Textes.Fr), page => page.AfficherLEchec(true)),
            ["connexion"] = () => new EcranDeConnexion(Textes.Fr, "", ""),
            ["connexion, message"] = () => Regle(new EcranDeConnexion(Textes.Fr, "", ""), page => page.Afficher(message: Textes.Fr["attenteServeurInjoignable"])),
            ["mise à jour"] = () => new EcranDeMiseAJour(Textes.Fr),
            ["pseudo"] = () => new EcranDuPseudo(Textes.Fr),
            ["pseudo, message"] = () => Regle(new EcranDuPseudo(Textes.Fr), page =>
            {
                page.Champ.Valeur = "Marcheuse";
                page.Afficher(Textes.Fr["attenteServeurInjoignable"], IconeDeMessage.Avertissement, peutReessayer: true);
            }),
            ["accueil"] = () => Accueil(),
            ["accueil, messages"] = () => Accueil(Textes.Fr["codePartieComplete"], Textes.Fr["creerHorsLigne"]),
            ["couleurs"] = () => Couleurs(),
            ["couleurs, message"] = () => Couleurs(message: Textes.Fr["couleurVientDEtrePrise"]),
            ["couleurs, message de jouer"] = () => Couleurs(messageDeJouer: Textes.Fr["attenteServeurInjoignable"]),
            ["couleurs, échec"] = () => Couleurs(EtatDeLaGrille.Erreur, Textes.Fr["couleursErreur"]),
            ["lève la tête"] = () => new EcranLeveLaTete(Textes.Fr, ""),
            ["lève la tête, message"] = () => Regle(new EcranLeveLaTete(Textes.Fr, ""), page => page.Afficher(message: Textes.Fr["attenteServeurInjoignable"])),
        };

        // L'écran Jeu n'est pas une page : il se pose dans plusieurs calques (HabillageDeLaCarte).
        static readonly Dictionary<string, Action<HabillageDeLaCarte>> EtatsDuJeu = new Dictionary<string, Action<HabillageDeLaCarte>>
        {
            ["sans carte"] = jeu => jeu.Signaler(ConditionDuBandeau.ServeurInjoignable),
            ["carte ouverte"] = OuvrirLaCarte,
            ["carte ouverte, session perdue"] = jeu =>
            {
                OuvrirLaCarte(jeu);
                jeu.SessionPerdue = "bandeauSessionRemplacee";
            },
        };

        static IEnumerable<string> NomsDesEtats => Etats.Keys;

        static IEnumerable<string> NomsDesEtatsDuJeu => EtatsDuJeu.Keys;

        [UnityTest]
        public IEnumerator La_mise_en_page_se_fixe_en_une_image([ValueSource(nameof(NomsDesEtats))] string etat, [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            (PixelsParDp, Reglages.EchelleDesAnimations) = (DensiteFractionnaire, 0f);
            Calques[Calque.Ecran].Add(Etats[etat]());
            yield return Montrer(taille, echelle);
            Assert.That(Calques.scaledPixelsPerPoint, Is.EqualTo(DensiteFractionnaire).Within(0.001f));
            for (var place = 0; place < Places; place++)
                yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 3f * place, systeme.ZoneSure.width, systeme.ZoneSure.yMax - 1f - 3f * place));

            Calques.Q<TextField>()?.Focus();
            Reglages.HauteurDuClavier = Clavier(taille) * DensiteFractionnaire;
            yield return SuiviDuClavier();
        }

        // Une place tirée d'une mesure qu'elle change ne boucle pas toujours : elle peut sauter d'un pixel à chaque relecture.
        // La barre des trois boutons, 48 dp, agrandit le cadre du bas.
        [UnityTest]
        public IEnumerator L_ecran_Jeu_se_fixe_en_une_image_et_une_relecture_n_y_deplace_rien(
            [ValueSource(nameof(NomsDesEtatsDuJeu))] string etat, [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle, [Values(0f, 48f)] float barre)
        {
            (PixelsParDp, Reglages.EchelleDesAnimations) = (DensiteFractionnaire, 0f);
            EtatsDuJeu[etat](CadreDEssai.Poser(Calques, Textes.Fr));
            yield return Montrer(taille, echelle);
            var liens = Calques.Query<Bouton>(className: "bouton--lien").ToList();
            if (liens.Count > 0)
                Assert.That(liens.Select(lien => lien.worldBound.yMin).Distinct().Count() > 1, Is.EqualTo(echelle > 1f), "la mention, sur plusieurs lignes à 200 % seulement");
            for (var place = 0; place < Places; place++)
            {
                var (bas, haut) = (barre * DensiteFractionnaire + 3f * place, BarreDEtat * DensiteFractionnaire + place);
                yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, bas, systeme.TailleDeLEcran.x, systeme.TailleDeLEcran.y - haut - bas));
                var avant = Cadres();
                yield return Regler(_ => { });
                Assert.That(Cadres(), Is.EqualTo(avant), $"{place}");
            }
        }

        // Là où les deux parties du haut du cadre tiennent côte à côte à un pixel près. Le seuil est celui de la spec UX §7.1,
        // à un pixel par dp ; cette densité, qui arrondit les largeurs autrement, le déplace de moins de trois centièmes.
        [UnityTest]
        public IEnumerator Autour_de_la_police_ou_il_s_empile_le_cadre_du_haut_choisit_sa_disposition([Values(360, 411, 461)] int largeur)
        {
            PixelsParDp = DensiteFractionnaire;
            CadreDEssai.Poser(Calques, Textes.Fr);
            var (seuil, empiles) = (largeur switch { 360 => 1.25f, 411 => 1.29f, _ => 1.59f }, new List<bool>());
            for (var pas = -40; pas <= 40; pas++)
            {
                yield return Montrer(new Vector2Int(largeur, 800), seuil + pas / 1000f);
                empiles.Add(Calques.Q<CadreDuHaut>().ClassListContains("cadre-du-haut--empile"));
            }
            Assert.That((empiles.First(), empiles.Last()), Is.EqualTo((false, true)));
        }

        // À cette largeur et cette police, le code tient à un pixel près à côté de sa flèche, qui passait sans fin dessus et
        // dessous (relevé du 31 décembre 2026 : 1 cas sur 6 762, de 320 à 480 dp, à six densités).
        [UnityTest]
        public IEnumerator Quand_le_code_tient_a_un_pixel_pres_sa_fleche_choisit_sa_place()
        {
            PixelsParDp = 2.55f;
            Calques[Calque.Ecran].Add(Accueil());
            yield return Montrer(new Vector2Int(337, 1000), 1.15f);
        }

        // Chaque élément affiché, et son cadre.
        string[] Cadres() => Calques.Query().ToList().Select(element => $"{element.GetType().Name} {string.Join(" ", element.GetClasses())} {element.worldBound:F3}").ToArray();

        // La carte est libre : « Recentrer » est là.
        static void OuvrirLaCarte(HabillageDeLaCarte jeu)
        {
            var camera = CameraDEssai.Creer();
            camera.PoserEnGlissant(0, 0, 0);
            jeu.Ouvrir(camera, Texture2D.whiteTexture);
        }

        static EcranDAccueil Accueil(string messageDeRejoindre = "", string messageDeCreer = "") => Regle(new EcranDAccueil(Textes.Fr) { Fin = "fin le 14 septembre, 18 h 42" },
            page => page.Afficher(DureeDePartie.Preselection, messageDeRejoindre, IconeDeMessage.Avertissement, messageDeCreer: messageDeCreer));

        static EcranDeLaCouleur Couleurs(EtatDeLaGrille etat = EtatDeLaGrille.Prete, string message = "", string messageDeJouer = "") =>
            Regle(new EcranDeLaCouleur(Textes.Fr), page => page.Afficher(etat, new[] { 2, 3 }, null, message, messageDeJouer: messageDeJouer));

        static TPage Regle<TPage>(TPage page, Action<TPage> regler)
        {
            regler(page);
            return page;
        }
    }
}
