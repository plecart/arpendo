using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Chaque écran en <c>fr-XA</c>, la police du système à 200 %, dans les deux modes et aux deux paliers de
    /// largeur : tout texte est entier, et rien ne se recouvre (spec UX §0, §1.2 ; ADR client-07,
    /// « <c>fr-XA</c> »).
    /// </summary>
    public class LocaleAllongeeTests : TestsDeRendu
    {
        // Un écran de plus est une ligne : son nom, et ce qui le pose dans les calques avec sa table.
        static readonly Dictionary<string, Action<Calques, IReadOnlyDictionary<string, string>>> Ecrans =
            new Dictionary<string, Action<Calques, IReadOnlyDictionary<string, string>>>
            {
                ["attente"] = (calques, textes) => calques[Calque.Ecran].Add(new EcranDAttente(textes)),
                ["attente, échec"] = (calques, textes) => calques[Calque.Ecran].Add(EnEchec(new EcranDAttente(textes))),
                ["mise à jour"] = (calques, textes) => calques[Calque.Bloquant].Add(new EcranDeMiseAJour(textes)),
                ["connexion"] = (calques, textes) => Connexion(calques, textes),
                ["connexion, message"] = (calques, textes) => Connexion(calques, textes).Afficher(message: textes["connexionEchec"]),
                ["connexion, compte supprimé"] = (calques, textes) => Connexion(calques, textes).Afficher(annonce: textes["compteSupprime"]),
                ["connexion, session perdue"] = (calques, textes) =>
                {
                    Connexion(calques, textes);
                    Bandeau(calques, ConditionDuBandeau.SessionPerdueAuDemarrage, textes["bandeauSessionRemplacee"]);
                },
                ["connexion, hors ligne"] = (calques, textes) =>
                {
                    Connexion(calques, textes).Afficher(horsLigne: true);
                    Bandeau(calques, ConditionDuBandeau.PasDeReseau, textes["bandeauPasDeReseau"]);
                },
                ["pseudo"] = (calques, textes) => Pseudo(calques, textes),
                ["pseudo, vérification"] = (calques, textes) => Pseudo(calques, textes).Afficher(textes["pseudoVerification"], enCours: true),
                ["pseudo, disponible"] = (calques, textes) =>
                    Pseudo(calques, textes).Afficher(string.Format(textes["pseudoDisponible"], "Alex"), IconeDeMessage.Valide, peutContinuer: true),
                ["pseudo, disponible, clavier ouvert"] = (calques, textes) =>
                    AuClavier(Pseudo(calques, textes), string.Format(textes["pseudoDisponible"], "Alex"), IconeDeMessage.Valide),
                ["pseudo, hors du jeu"] = (calques, textes) => Pseudo(calques, textes).Afficher(string.Format(textes["pseudoHorsDuJeu"], "é"), IconeDeMessage.Erreur),
                ["pseudo, serveur injoignable"] = (calques, textes) =>
                    Pseudo(calques, textes).Afficher(textes["attenteServeurInjoignable"], IconeDeMessage.Avertissement, peutReessayer: true),
                ["pseudo, hors ligne"] = (calques, textes) =>
                {
                    Pseudo(calques, textes).Afficher(textes["pseudoHorsLigne"], IconeDeMessage.Avertissement);
                    Bandeau(calques, ConditionDuBandeau.PasDeReseau, textes["bandeauPasDeReseau"], ligneAuDessus: calques.Q<EcranDuPseudo>().Titre);
                },
                ["bandeau, pas de réseau"] = (calques, textes) => Bandeau(calques, ConditionDuBandeau.PasDeReseau, textes["bandeauPasDeReseau"]),
                ["bandeau, session remplacée"] = (calques, textes) => Bandeau(calques, ConditionDuBandeau.SessionPerdueAuDemarrage, textes["bandeauSessionRemplacee"]),
                ["bandeau, une action"] = (calques, textes) => Bandeau(calques, ConditionDuBandeau.CoupureDeCinqMinutesOuPlus, textes["bandeauPasDeReseau"], textes["attenteActionReessayer"]),
                ["bandeau, serveur injoignable"] = (calques, textes) => Bandeau(calques, ConditionDuBandeau.ServeurInjoignable, textes["bandeauServeurInjoignable"]),
                ["carte, « Recentrer »"] = (calques, textes) =>
                {
                    var camera = CameraDEssai.Creer();
                    camera.PoserEnGlissant(0, 0, 0);
                    CadreDEssai.Poser(calques, textes).Ouvrir(camera, Texture2D.whiteTexture);
                },
                ["jeu, le plus large des scores, sans carte"] = (calques, textes) =>
                {
                    CadreDEssai.Poser(calques, textes).Signaler(ConditionDuBandeau.ServeurInjoignable);
                    calques.Q<CadreDuHaut>().Score = Score.LePlusLarge;
                },
                ["jeu, session perdue"] = (calques, textes) => CadreDEssai.Poser(calques, textes).SessionPerdue = "bandeauSessionRemplacee",
                ["jeu, partie terminée"] = (calques, textes) =>
                {
                    CadreDEssai.Poser(calques, textes);
                    calques.Q<CadreDuHaut>().Afficher(CadreDEssai.Partie(DateTimeOffset.UnixEpoch));
                },
                ["modale, compte banni"] = (calques, textes) => new Modale(null, textes["compteBanniMessage"], Bouton.DAction(textes["compteBanniActionFermer"])).Ouvrir(calques),
                ["modale, suppression"] = (calques, textes) => Suppression(calques, textes),
                ["modale, suppression, échec"] = (calques, textes) => Suppression(calques, textes).Echec = textes["attenteServeurInjoignable"],
                ["modale, suppression, clavier ouvert"] = (calques, textes) =>
                {
                    ((FauxSysteme)Systeme.Courant).HauteurDuClavier = PanneauDeRendu.Clavier;
                    Suppression(calques, textes).Q<TextField>().Focus();
                },
                ["paramètres, au Menu"] = (calques, textes) => Parametres(calques, textes).Afficher(string.Format(textes["parametresSansEmail"], textes["contactAdresse"]), echecDeDeconnexion: textes["parametresDeconnexionEchec"]),
                ["paramètres, déconnexion"] = (calques, textes) => Parametres(calques, textes).Afficher(deconnexionEnCours: true),
                ["paramètres, en partie"] = (calques, textes) => Parametres(calques, textes, enPartie: true),
                ["feuille, tient"] = (calques, textes) => Feuille(calques, textes, lignes: 1),
                ["feuille, défile"] = (calques, textes) => Feuille(calques, textes, lignes: 6),
                ["curseur de durée"] = (calques, textes) => calques[Calque.Ecran].Add(new CurseurDeDuree(textes) { style = { marginLeft = 16f, marginRight = 16f } }),
                ["accueil"] = (calques, textes) => Accueil(calques, textes),
                ["accueil, clavier ouvert"] = (calques, textes) => AuClavier(Accueil(calques, textes)),
                ["accueil, code refusé"] = (calques, textes) => Accueil(calques, textes, textes["codePartieComplete"], IconeDeMessage.Erreur),
                ["accueil, code refusé, clavier ouvert"] = (calques, textes) => AuClavier(Accueil(calques, textes, textes["codePartieComplete"], IconeDeMessage.Erreur)),
                ["accueil, code non vérifié"] = (calques, textes) => Accueil(calques, textes, textes["codeHorsLigne"], IconeDeMessage.Avertissement),
                ["accueil, rejoindre injoignable"] = (calques, textes) => Accueil(calques, textes, textes["attenteServeurInjoignable"], IconeDeMessage.Avertissement),
                ["accueil, créer injoignable"] = (calques, textes) => Accueil(calques, textes, messageDeCreer: textes["attenteServeurInjoignable"]),
                ["accueil, créer hors ligne"] = (calques, textes) => Accueil(calques, textes, messageDeCreer: textes["creerHorsLigne"]),
                ["couleur"] = (calques, textes) => Couleur(calques, textes).Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, actif: true),
                ["couleur, prise entre-temps"] = (calques, textes) => Couleur(calques, textes).Afficher(EtatDeLaGrille.Prete, new[] { 3 }, null, textes["couleurVientDEtrePrise"]),
                ["couleur, lecture en échec"] = (calques, textes) => Couleur(calques, textes).Afficher(EtatDeLaGrille.Erreur, new int[0], null, textes["couleursErreur"]),
                ["couleur, entrée injoignable"] = (calques, textes) =>
                    Couleur(calques, textes).Afficher(EtatDeLaGrille.Prete, new[] { 3 }, 7, jouer: true, actif: true, messageDeJouer: textes["attenteServeurInjoignable"]),
                ["Lève la tête"] = (calques, textes) => LeveLaTete(calques, textes),
                ["Lève la tête, entrée injoignable"] = (calques, textes) => LeveLaTete(calques, textes).Afficher(message: textes["attenteServeurInjoignable"]),
            };

        // Mesures en unités entières après arrondi au pixel : un demi-pixel n'est pas un débordement.
        const float Tolerance = 0.5f;

        static IEnumerable<string> Noms => Ecrans.Keys;

        // Le mode ne change que des couleurs : l'écran large n'en passe qu'un.
        static readonly (bool Sombre, Vector2Int Taille)[] Formats =
        {
            (false, new Vector2Int(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur)),
            (true, new Vector2Int(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur)),
            (false, new Vector2Int(461, 1024)),
        };

        // Vide, la table ne donnerait aucun cas à vérifier, et rien ne rougirait.
        [Test]
        public void La_table_a_des_ecrans() => Assert.That(Ecrans, Is.Not.Empty);

        [UnityTest]
        public IEnumerator Tout_texte_est_entier_et_rien_ne_se_recouvre([ValueSource(nameof(Noms))] string ecran, [ValueSource(nameof(Formats))] (bool Sombre, Vector2Int Taille) format)
        {
            Redimensionner(format.Taille);
            Ecrans[ecran](Calques, LocaleAllongee.Deriver(Textes.Fr));
            yield return Regler(systeme => (systeme.ModeSombre, systeme.EchelleDePolice) = (format.Sombre, 2f));
            yield return FinDeTransition();

            // Un texte invisible ne tient qu'une place : la réserve de la page verte (EcranDeMarque).
            var textes = Calques.Query<Label>().Where(texte => texte.worldBound.height > 0f && texte.text.Length > 0 && !(texte is Icone) && texte.resolvedStyle.visibility == Visibility.Visible).ToList();
            var boutons = Calques.Query<Bouton>().Where(bouton => bouton.worldBound.height > 0f).ToList();
            Assert.That(textes, Is.Not.Empty);
            foreach (var texte in textes)
            {
                if (!EstUnNombre(texte.text))
                    Assert.That(texte.text, Does.StartWith("⟦").And.EndsWith("⟧"), "un texte vient entier de la table");
                VerifierEntier(texte);
            }
            Assert.That(Calques.Query<ScrollView>().ToList().Select(defilement => defilement.horizontalScroller.resolvedStyle.display), Is.All.EqualTo(DisplayStyle.None), "rien ne défile en largeur");
            foreach (var element in textes.Concat<VisualElement>(boutons))
                VerifierContenu(element);

            var blocs = textes.Where(texte => texte.GetFirstAncestorOfType<Button>() == null).Concat<VisualElement>(boutons).ToArray();
            foreach (var (un, autre) in blocs.SelectMany((un, rang) => blocs.Skip(rang + 1).Select(autre => (un, autre))))
                Assert.That(Visible(un).Overlaps(Visible(autre)), Is.False, $"{Decrire(un)} et {Decrire(autre)} se recouvrent");
            foreach (var bouton in boutons)
            {
                bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
                yield return MiseEnPage();
                VerifierAtteignable(bouton);
            }
        }

        // Le nombre de tuiles, ses milliers séparés d'une insécable.
        static bool EstUnNombre(string texte) => texte.All(lettre => char.IsDigit(lettre) || lettre == '\u00A0');

        // Du bord haut au bord bas, le toucher arrive au bouton : aucun calque ne le couvre.
        void VerifierAtteignable(Bouton bouton)
        {
            var cadre = bouton.worldBound;
            foreach (var hauteur in new[] { cadre.yMin + 1f, cadre.center.y, cadre.yMax - 1f })
                Assert.That(Calques.panel.Pick(new Vector2(cadre.center.x, hauteur)), Is.SameAs(bouton), $"{Decrire(bouton)} ne se touche pas");
        }

        static void VerifierEntier(Label texte)
        {
            var place = texte.contentRect.size;
            var lignes = texte.MeasureTextSize(texte.text, place.x, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
            Assert.That(texte.isElided, Is.False, $"{Decrire(texte)} est tronqué");
            // Le nom en grand se règle sur son trait, sans les blancs de sa ligne (EcransDeMarqueTests).
            if (texte is Logotype)
                return;
            Assert.That(lignes.x, Is.LessThanOrEqualTo(place.x + Tolerance), $"{Decrire(texte)} déborde en largeur");
            Assert.That(lignes.y, Is.LessThanOrEqualTo(place.y + Tolerance), $"{Decrire(texte)} déborde en hauteur");
        }

        // Dans chacun de ses parents, jusqu'à l'écran. Ce qui défile sort de sa fenêtre par le bas, à une
        // condition : qu'il reste de quoi le lire et le faire défiler, une cible tactile.
        static void VerifierContenu(VisualElement element)
        {
            var cadre = element.worldBound;
            for (var parent = element.hierarchy.parent; parent != null; parent = parent.hierarchy.parent)
            {
                if (parent.ClassListContains(ScrollView.viewportUssClassName))
                {
                    cadre = new Rect(cadre.x, parent.worldBound.y, cadre.width, parent.worldBound.height);
                    Assert.That(cadre.height, Is.GreaterThanOrEqualTo(48f), $"{Decrire(element)} n'a pas la place de défiler");
                }
                var bords = parent.worldBound;
                Assert.That(cadre.xMin >= bords.xMin - Tolerance && cadre.xMax <= bords.xMax + Tolerance && cadre.yMin >= bords.yMin - Tolerance && cadre.yMax <= bords.yMax + Tolerance,
                    Is.True, $"{Decrire(element)}, {cadre}, sort de {Decrire(parent)}, {bords}");
            }
        }

        // La part d'un élément que sa fenêtre de défilement laisse voir.
        static Rect Visible(VisualElement element)
        {
            var cadre = element.worldBound;
            var fenetre = element.GetFirstAncestorOfType<ScrollView>()?.contentViewport.worldBound ?? cadre;
            return Rect.MinMaxRect(Mathf.Max(cadre.xMin, fenetre.xMin), Mathf.Max(cadre.yMin, fenetre.yMin), Mathf.Min(cadre.xMax, fenetre.xMax), Mathf.Min(cadre.yMax, fenetre.yMax));
        }

        static string Decrire(VisualElement element) => element is Label texte ? $"« {texte.text} »" : $"{element.GetType().Name} {string.Join(".", element.GetClasses())}";

        static EcranDeConnexion Connexion(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var ecran = new EcranDeConnexion(textes, "", "");
            calques[Calque.Ecran].Add(ecran);
            return ecran;
        }

        static EcranDuPseudo Pseudo(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var ecran = new EcranDuPseudo(textes);
            calques[Calque.Ecran].Add(ecran);
            return ecran;
        }

        // La ligne de fin la plus longue : le premier du mois, au plus long de ses noms.
        static EcranDAccueil Accueil(Calques calques, IReadOnlyDictionary<string, string> textes, string messageDeRejoindre = "", IconeDeMessage icone = IconeDeMessage.Aucune,
            string messageDeCreer = "")
        {
            var ecran = new EcranDAccueil(textes) { Fin = string.Format(textes["finLe"], 18, "42", "1er", "septembre") };
            ecran.Afficher(DureeDePartie.Preselection, messageDeRejoindre, icone, messageDeCreer: messageDeCreer);
            calques[Calque.Ecran].Add(ecran);
            return ecran;
        }

        static void AuClavier(EcranDAccueil ecran)
        {
            ((FauxSysteme)Systeme.Courant).HauteurDuClavier = PanneauDeRendu.Clavier;
            ecran.Champ.Saisie.Focus();
        }

        static void AuClavier(EcranDuPseudo ecran, string message, IconeDeMessage icone)
        {
            ((FauxSysteme)Systeme.Courant).HauteurDuClavier = PanneauDeRendu.Clavier;
            ecran.Afficher(message, icone, peutContinuer: true);
        }

        static Modale Suppression(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var modale = new Modale(textes["supprimerTitre"], textes["supprimerCorps"], Bouton.DAction(textes["supprimerAction"]), Bouton.Texte(textes["annuler"]),
                new[] { textes["supprimerPseudo"], textes["supprimerCouleur"], textes["supprimerHexagones"], textes["supprimerReattribution"] },
                (textes["supprimerConsigne"], textes["supprimerMot"]));
            modale.Ouvrir(calques);
            return modale;
        }

        // Un pseudo de 16 lettres, les plus larges, et une longue adresse : ils se replient sans aucun espace.
        static VueDesParametres Parametres(Calques calques, IReadOnlyDictionary<string, string> textes, bool enPartie = false)
        {
            var vue = new VueDesParametres(textes, enPartie, "1.0");
            vue.Identifier("⟦" + new string('W', 16) + "⟧", "⟦une.adresse.bien.longue.de.joueur@exemple.example⟧");
            new FeuilleModale(textes["parametresTitre"], vue, vue.AjouterA).Ouvrir(calques);
            return vue;
        }

        static void Feuille(Calques calques, IReadOnlyDictionary<string, string> textes, int lignes)
        {
            var corps = new VisualElement { style = { flexShrink = 0f, marginLeft = 20f, marginRight = 20f } };
            for (var ligne = 0; ligne < lignes; ligne++)
                corps.Add(Bouton.Texte(textes["parametresDeconnexion"]));
            new FeuilleModale(textes["parametresTitre"], corps, _ => { }).Ouvrir(calques);
        }

        static EcranDeLaCouleur Couleur(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var ecran = new EcranDeLaCouleur(textes);
            calques[Calque.Ecran].Add(ecran);
            return ecran;
        }

        static EcranLeveLaTete LeveLaTete(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var ecran = new EcranLeveLaTete(textes, "");
            calques[Calque.Ecran].Add(ecran);
            return ecran;
        }

        static EcranDAttente EnEchec(EcranDAttente attente)
        {
            attente.AfficherLEchec(true);
            return attente;
        }

        static void Bandeau(Calques calques, ConditionDuBandeau condition, string message, string reessayer = null, VisualElement ligneAuDessus = null)
        {
            var vue = new VueDuBandeau(new Dictionary<ActionDuBandeau, string> { [ActionDuBandeau.Reessayer] = reessayer }) { LigneAuDessus = ligneAuDessus };
            calques[Calque.Bandeau].Add(vue);
            vue.Afficher(new Dictionary<ConditionDuBandeau, string> { [condition] = message });
        }
    }
}
