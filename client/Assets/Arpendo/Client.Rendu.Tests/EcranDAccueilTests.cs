using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'Accueil, mis en page aux trois tailles d'écran du projet, au repos et clavier ouvert (spec UX §5).</summary>
    public class EcranDAccueilTests : TestsDeRendu
    {
        EcranDAccueil _ecran;

        [SetUp]
        public void Poser()
        {
            _ecran = new EcranDAccueil(Textes.Fr) { Fin = "fin le 14 septembre, 18 h 42" };
            Afficher();
            Calques[Calque.Ecran].Add(_ecran);
        }

        TextField Saisie => _ecran.Champ.Saisie;

        Bouton Coller => _ecran.Q<Bouton>(className: "champ__coller");

        Bouton Rejoindre => _ecran.Champ.Fleche;

        Bouton Creer => _ecran.Q(className: "accueil__ligne").Q<Bouton>();

        ScrollView Defilement => _ecran.Q<ScrollView>();

        Rect Fenetre => Defilement.contentViewport.worldBound;

        Rect Signe => _ecran.Q(className: "signe-de-pres__carre").worldBound;

        Texte[] Tete => _ecran.Query(className: "tete--marque").Last().Query<Texte>().ToList().ToArray();

        // Les écarts sont ceux de §1.1 ; la marge du bas, celle du dessin validé.
        [UnityTest]
        public IEnumerator Au_repos_les_deux_blocs_sont_colles_en_bas_rejoindre_au_dessus([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille);
            var fleche = taille.x == 360 ? new Vector2(84f, 60f) : new Vector2(90f, 66f);
            Assert.That(Defilement.verticalScroller.highValue, Is.LessThanOrEqualTo(Pixel), "tout tient");
            Assert.That((Rejoindre.layout.size, Creer.layout.size), Is.EqualTo((fleche, fleche)));
            Assert.That(taille.y - Creer.worldBound.yMax, Is.EqualTo(Mathf.Max(34f, 0.05f * taille.y)).Within(Pixel));
            Assert.That((Rejoindre.worldBound.xMax, Creer.worldBound.xMax, Saisie.worldBound.x), Is.EqualTo((taille.x - 20f, taille.x - 20f, 20f)));

            var (titres, curseur, fin) = (_ecran.Query<Texte>(className: "type-headline").ToList(), _ecran.Q(className: "curseur__ligne").worldBound, _ecran.Q(className: "accueil__fin").worldBound);
            Assert.That(titres.Select(titre => titre.text), Is.EqualTo(new[] { "Rejoindre une partie", "Créer ta partie" }));
            Assert.That(Saisie.worldBound.y - titres[0].worldBound.yMax, Is.EqualTo(12f).Within(Pixel));
            Assert.That(_ecran.Q(className: "curseur__entete").worldBound.y - Saisie.worldBound.yMax, Is.EqualTo(24f).Within(Pixel));
            Assert.That(Creer.worldBound.y - curseur.yMax, Is.EqualTo(8f).Within(Pixel));
            Assert.That(Creer.worldBound.x - fin.xMax, Is.EqualTo(16f).Within(Pixel));
            // La spec arrondit au centième de la hauteur.
            Assert.That(titres[0].worldBound.y, Is.GreaterThan(0.59f * taille.y), "sous l'œuf du signe");
        }

        // Le nom à l'écart de l'icône Paramètres à venir, 48 dp en haut à droite (décision 10 de #251).
        [UnityTest]
        public IEnumerator Le_nom_et_l_accroche_laissent_la_place_des_parametres([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            Assert.That(Tete.Select(texte => texte.text), Is.EqualTo(new[] { "Arpendo", "prends du terrain" }));
            Assert.That(Tete[0].worldBound.min, Is.EqualTo(new Vector2(20f, BarreDEtat + 8f)));
            Assert.That(Tete.Select(texte => texte.worldBound.xMax), Is.All.LessThanOrEqualTo(taille.x - 20f - 48f));
        }

        // D'une page à l'autre, le signe ne bouge pas (spec UX §4) ; ni avec un message, ni avec le clavier (§5).
        [UnityTest]
        public IEnumerator Le_signe_est_a_la_place_de_celui_du_pseudo_et_n_en_bouge_pas([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            Calques[Calque.Ecran].Add(new EcranDuPseudo(Textes.Fr));
            yield return Montrer(taille, echelle);
            var (signe, tete) = (Signe, Tete.Select(texte => texte.worldBound).ToArray());
            Assert.That(Calques.Query(className: "signe-de-pres__carre").Last().worldBound, Is.EqualTo(signe));
            Calques.Q<EcranDuPseudo>().RemoveFromHierarchy();

            Afficher(Textes.Fr["codeHorsLigne"], IconeDeMessage.Avertissement);
            foreach (var clavier in new[] { false, true })
            {
                yield return Montrer(taille, echelle, clavier);
                Assert.That(Signe, Is.EqualTo(signe));
                Assert.That(Tete.Select(texte => texte.worldBound), Is.EqualTo(tete));
            }
        }

        [UnityTest]
        public IEnumerator Un_message_se_pose_sous_son_bloc_et_fait_monter_ce_qui_est_au_dessus([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille);
            var (saisie, creer) = (Saisie.worldBound.y, Creer.worldBound.y);
            var ligne = 8f + (taille.x == 360 ? 18f : 20f);

            Afficher("Refus", IconeDeMessage.Erreur);
            yield return MiseEnPage();
            var message = Message(0).worldBound;
            Assert.That((message.y - Saisie.worldBound.yMax, message.x), Is.EqualTo((8f, 20f)));
            Assert.That((saisie - Saisie.worldBound.y, Creer.worldBound.y), Is.EqualTo((ligne, creer)));

            Afficher(messageDeCreer: "Panne");
            yield return MiseEnPage();
            Assert.That((Message(1).worldBound.y - Creer.worldBound.yMax, Message(1).worldBound.x), Is.EqualTo((8f, 20f)));
            Assert.That((creer - Creer.worldBound.y, saisie - Saisie.worldBound.y), Is.EqualTo((ligne, ligne)));
            Assert.That(Message(1).Q<Icone>().text, Is.EqualTo(Icone.Avertissement));
        }

        // Le champ, sa flèche et « Coller » : 48 dp au moins, à 8 dp l'une de l'autre, jamais sous l'arc d'un coin (spec UX §1.4, §2.3).
        [UnityTest]
        public IEnumerator Chaque_cible_fait_48_dp_et_aucune_n_est_a_moins_de_8_dp([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.5f, 2f)] float echelle)
        {
            yield return Montrer(taille, echelle);
            var cibles = new VisualElement[] { Saisie, Coller, Rejoindre, _ecran.Q(className: "curseur__ligne"), Creer }.Select(element => element.worldBound).ToArray();
            Assert.That(cibles.Select(cible => Mathf.Min(cible.width, cible.height)), Is.All.GreaterThanOrEqualTo(48f));
            for (var rang = 1; rang < cibles.Length; rang++)
                foreach (var autre in cibles.Take(rang).Where(cible => cible != cibles[0] || rang != 1))
                    Assert.That(Mathf.Max(cibles[rang].x - autre.xMax, cibles[rang].y - autre.yMax), Is.GreaterThanOrEqualTo(8f - 0.01f), $"{autre} et {cibles[rang]}");
            Assert.That(Saisie.worldBound.Contains(Coller.worldBound.min), Is.True, "« Coller » est dans le champ");
        }

        // Le bloc « Rejoindre » monte au-dessus du clavier, « Créer » reste dessous, dans le défilement (spec UX §5).
        [UnityTest]
        public IEnumerator Clavier_ouvert_le_champ_et_sa_fleche_se_voient_ensemble_au_dessus_de_lui([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.5f, 2f)] float echelle, [Values] bool message)
        {
            if (message)
                Afficher(Textes.Fr["codePartieComplete"], IconeDeMessage.Erreur);
            yield return Montrer(taille, echelle, clavier: true);
            Assert.That(Fenetre.yMax, Is.EqualTo(taille.y - Clavier(taille)).Within(Pixel));
            VerifierVisible(Saisie);
            VerifierVisible(Rejoindre);
            Assert.That(Creer.worldBound.yMin, Is.GreaterThan(Fenetre.yMax));
            if (echelle == 1f)
            {
                var bas = message ? Message(0).worldBound.yMax : Saisie.worldBound.yMax;
                Assert.That(Fenetre.yMax - bas, Is.EqualTo(24f).Within(Pixel), "à space-6 du clavier");
                VerifierVisible(_ecran.Q<Texte>(className: "type-headline"));
            }
        }

        [UnityTest]
        public IEnumerator Clavier_ouvert_creer_garde_sa_place_dans_la_colonne_et_le_joueur_y_defile_sans_etre_ramene()
        {
            yield return Montrer(Tailles[0]);
            var ecart = Creer.worldBound.y - Rejoindre.worldBound.y;
            yield return Montrer(Tailles[0], clavier: true);
            Assert.That(Creer.worldBound.y - Rejoindre.worldBound.y, Is.EqualTo(ecart).Within(Pixel));

            var depart = _ecran.Q<Texte>(className: "type-headline").worldBound.center;
            Doigt.Glisser(Calques.panel, depart, depart + 30f * Vector2.down, depart + 200f * Vector2.down);
            yield return null;
            Doigt.Lever(Calques.panel, depart + 200f * Vector2.down);
            yield return FinDeTransition();
            Assert.That(AuChamp, Is.True, "le clavier reste ouvert");
            VerifierVisible(Creer);
        }

        // Le bloc du champ monte sans changer de taille : la vue reste où le joueur l'a menée, ou suit un échec plus bas.
        [UnityTest]
        public IEnumerator Clavier_ouvert_ce_qui_grandit_dans_creer_ne_ramene_pas_la_vue_au_champ(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 1.5f, 2f)] float echelle, [Values("durée", "fin", "échec")] string change, [Values(1f, DensiteFractionnaire)] float densite)
        {
            PixelsParDp = densite;
            yield return Montrer(taille, echelle, clavier: true);
            Defilement.ScrollTo(_ecran.Q(className: "curseur__ligne"));
            yield return MiseEnPage();
            var vue = Defilement.scrollOffset.y;
            if (change == "fin")
                _ecran.Fin = "fin le mercredi 14 septembre à 18 h 42, heure de Paris";
            else
                Afficher(messageDeCreer: change == "échec" ? Textes.Fr["creerHorsLigne"] : "", duree: change == "durée" ? 604800 : null);
            yield return MiseEnPage();
            yield return MiseEnPage();
            Assert.That(AuChamp, Is.True, "le clavier reste ouvert");
            Assert.That(Defilement.scrollOffset.y, Is.GreaterThanOrEqualTo(vue - Pixel));
        }

        // La première lettre efface l'échec de « Créer » : la colonne, collée en bas, redescend sous le clavier.
        [UnityTest]
        public IEnumerator Clavier_ouvert_un_echec_qui_s_efface_laisse_le_champ_et_sa_fleche_en_vue(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.3f, 1.5f, 2f)] float echelle, [Values(1f, DensiteFractionnaire)] float densite)
        {
            PixelsParDp = densite;
            Afficher(messageDeCreer: Textes.Fr["creerHorsLigne"]);
            yield return Montrer(taille, echelle, clavier: true);
            Afficher();
            yield return MiseEnPage();
            yield return MiseEnPage();
            Assert.That(AuChamp, Is.True, "le clavier reste ouvert");
            VerifierVisible(Saisie);
            VerifierVisible(Rejoindre);
        }

        // Le focus perdu fermerait le clavier, et le bouton descendrait de sous le doigt.
        [UnityTest]
        public IEnumerator Toucher_une_action_garde_le_focus_ou_il_est_et_l_appui([Values] bool clavier)
        {
            var appuis = new List<string>();
            _ecran.Champ.CollerDemande += () => appuis.Add("coller");
            _ecran.RejoindreDemande += () => appuis.Add("rejoindre");
            _ecran.CreerDemande += () => appuis.Add("creer");
            Afficher(peutRejoindre: true);
            yield return Montrer(Tailles[0], clavier: clavier);
            foreach (var bouton in new[] { Coller, Rejoindre, Creer })
            {
                Defilement.ScrollTo(bouton);
                yield return MiseEnPage();
                Doigt.Poser(Calques.panel, bouton.worldBound.center);
                Assert.That(AuChamp, Is.EqualTo(clavier));
                Doigt.Lever(Calques.panel, bouton.worldBound.center);
            }
            Assert.That(appuis, Is.EqualTo(new[] { "coller", "rejoindre", "creer" }));
        }

        // Le clavier pousse les blocs, puis les laisse revenir : jamais un recul, jamais un saut.
        [UnityTest]
        public IEnumerator Le_clavier_qui_s_ouvre_ou_se_ferme_deplace_les_blocs_sans_saut()
        {
            yield return Montrer(Tailles[0]);
            var repos = Rejoindre.worldBound;
            Saisie.Focus();
            var places = new List<float>();
            yield return Suivre(PanneauDeRendu.Clavier, places);
            var ouvert = Rejoindre.worldBound.y;
            Assert.That(repos.y - ouvert, Is.GreaterThan(60f));
            Assert.That(places, Is.Ordered.Descending);
            Assert.That(places.Count(place => place > ouvert + 1f && place < repos.y - 1f), Is.GreaterThan(2), "des places entre les deux");

            Saisie.Blur();
            places.Clear();
            yield return Suivre(0f, places);
            Assert.That(Rejoindre.worldBound, Is.EqualTo(repos));
            Assert.That(places, Is.Ordered);
            Assert.That(places.Count(place => place > ouvert + 1f && place < repos.y - 1f), Is.GreaterThan(1), "des places entre les deux");
        }

        // Le défilement ne suit que la saisie : un clavier d'ailleurs, ou une mise en page au repos, n'y touche pas.
        [UnityTest]
        public IEnumerator Sans_le_focus_a_la_saisie_rien_ne_defile()
        {
            Reglages.HauteurDuClavier = PanneauDeRendu.Clavier;
            yield return SuiviDuClavier();
            yield return FinDeTransition();
            Assert.That(Defilement.scrollOffset.y, Is.Zero);
        }

        // À 200 %, tout défile sous le signe descendu (spec UX §4).
        [UnityTest]
        public IEnumerator A_200_pour_cent_la_colonne_part_du_haut_et_chaque_fleche_s_atteint([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille, 2f);
            Assert.That(Fenetre.y, Is.EqualTo(0.34f * taille.y + Signe.y - Interface.Signe.Carre(new Vector2(0.42f * taille.x, -0.12f * taille.y), 62f * 0.022f * taille.y).y).Within(Pixel));
            Assert.That(_ecran.Q<Texte>(className: "type-headline").worldBound.y, Is.GreaterThanOrEqualTo(Fenetre.y - Pixel));
            foreach (var bouton in new[] { Rejoindre, Creer })
            {
                Defilement.ScrollTo(bouton);
                yield return MiseEnPage();
                VerifierVisible(bouton);
            }
        }

        [UnityTest]
        public IEnumerator Un_echec_de_creer_vient_en_vue()
        {
            yield return Montrer(Tailles[0], 2f);
            Afficher(messageDeCreer: Textes.Fr["creerHorsLigne"]);
            yield return MiseEnPage();
            yield return MiseEnPage();
            VerifierVisible(Message(1));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_l_ecran_de_haut_en_bas()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            Afficher(messageDeCreer: "Échec");
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[]
            {
                "Arpendo", "prends du terrain", "Paramètres",
                "Rejoindre une partie", "Rejoindre une partie", "Coller", "Rejoindre",
                "Créer ta partie", "Durée de la partie", _ecran.Fin, "Créer la partie", "Échec",
            }), "ni les traits, ni les icônes, ni la durée affichée, que le curseur dit en toutes lettres");

            // Vide, le champ n'affiche rien : son indication le dit (décision 8 de #251). Son message se lit dès qu'il paraît.
            Assert.That(hierarchie.rootNodes.Single(noeud => noeud.role == AccessibilityRole.TextField).hint, Is.EqualTo("Saisis le code à 6 caractères."));
            Afficher("Refus", IconeDeMessage.Erreur);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Does.Contain("Refus"));
        }

        bool AuChamp => Calques.panel.focusController.focusedElement == Saisie;

        LigneDeMessage Message(int bloc) => _ecran.Query<LigneDeMessage>().AtIndex(bloc);

        void Afficher(string messageDeRejoindre = "", IconeDeMessage icone = IconeDeMessage.Aucune, bool peutRejoindre = false, string messageDeCreer = "", int? duree = null) =>
            _ecran.Afficher(DureeDePartie.Toutes.SingleOrDefault(une => une.Secondes == duree) ?? DureeDePartie.Preselection, messageDeRejoindre, icone, peutRejoindre, messageDeCreer: messageDeCreer);

        // Clavier ouvert, le champ a le focus.
        protected override IEnumerator Montrer(Vector2Int taille, float echelle = 1f, bool clavier = false)
        {
            yield return base.Montrer(taille, echelle, clavier);
            if (clavier)
                Saisie.Focus();
            yield return FinDeTransition();
            yield return MiseEnPage();
        }

        // La place de la flèche, image par image, pendant que le clavier va à sa hauteur.
        IEnumerator Suivre(float clavier, List<float> places)
        {
            Reglages.HauteurDuClavier = clavier;
            for (var fin = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < fin;)
            {
                yield return null;
                places.Add(Rejoindre.worldBound.y);
            }
        }
    }
}
