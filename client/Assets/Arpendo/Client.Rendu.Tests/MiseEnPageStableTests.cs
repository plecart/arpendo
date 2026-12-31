using System;
using System.Collections;
using System.Collections.Generic;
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

        static IEnumerable<string> NomsDesEtats => Etats.Keys;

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

        // À cette largeur et cette police, le code tient à un pixel près à côté de sa flèche, qui passait sans fin dessus et
        // dessous (relevé du 31 décembre 2026 : 1 cas sur 6 762, de 320 à 480 dp, à six densités).
        [UnityTest]
        public IEnumerator Quand_le_code_tient_a_un_pixel_pres_sa_fleche_choisit_sa_place()
        {
            PixelsParDp = 2.55f;
            Calques[Calque.Ecran].Add(Accueil());
            yield return Montrer(new Vector2Int(337, 1000), 1.15f);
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
