using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le haut du cadre de l'écran Jeu (spec UX §7.1) : sa place, ses valeurs, et son repli.</summary>
    public class CadreDuHautTests : TestsDeRendu
    {
        static readonly DateTimeOffset Maintenant = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

        DateTimeOffset _maintenant;
        CadreDuHaut _cadre;

        [SetUp]
        public void Poser()
        {
            _maintenant = Maintenant;
            _cadre = new CadreDuHaut(Textes.Fr, () => _maintenant);
            _cadre.Afficher(CadreDEssai.Partie(Maintenant.AddHours(52)));
            Calques[Calque.Cadre].Add(_cadre);
        }

        // Dans l'ordre : le nombre de tuiles, les points, le temps restant.
        List<Texte> Contenus => _cadre.Query<Texte>().ToList();

        Texte Tuiles => Contenus[0];

        Texte Temps => Contenus[2];

        string[] Valeurs => Contenus.Select(texte => texte.text.Replace('\u00A0', ' ')).ToArray();

        VisualElement DuScore => _cadre.Q(className: "cadre__partie--score");

        VisualElement DuTemps => _cadre.Q(className: "cadre__partie--temps");

        bool Empile => DuTemps.worldBound.yMin >= DuScore.worldBound.yMax;

        // ─── La place ───

        [UnityTest]
        public IEnumerator Il_a_sa_hauteur_de_part_et_d_autre_de_410_dp_et_descend_sous_une_encoche([Values(360, 409, 410, 461)] int largeur, [Values(0f, 24f, 40f)] float encoche)
        {
            Redimensionner(new Vector2Int(largeur, 800));
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 0f, largeur, 800f - encoche));

            var (ligne, parties) = (Mathf.Max(28f, encoche), largeur < 410 ? 48f : 58f);
            Assert.That(_cadre.worldBound, Is.EqualTo(new Rect(0f, 0f, largeur, ligne + parties)));
            Assert.That((DuScore.worldBound.xMin, DuTemps.worldBound.xMax), Is.EqualTo((0f, (float)largeur)));
            foreach (var partie in new[] { DuScore, DuTemps })
                Assert.That((partie.worldBound.yMin, partie.worldBound.yMax), Is.EqualTo((ligne, ligne + parties)));
        }

        // La règle des coins arrondis (spec UX §2.3), d'un rayon inconnu : 48 dp.
        [UnityTest]
        public IEnumerator Rien_d_utile_n_est_sous_l_arc_des_coins([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            Redimensionner(taille);
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 0f, taille.x, taille.y - BarreDEtat));

            foreach (var contenu in Contenus.Append<VisualElement>(_cadre.Q<SurfaceHexagonale>()).Concat(_cadre.Query<Icone>().ToList()).Select(element => element.worldBound))
            {
                var versLeCoin = new Vector2(Mathf.Max(48f - contenu.xMin, contenu.xMax - (taille.x - 48f)), 48f - contenu.yMin);
                Assert.That(48f - Vector2.Max(versLeCoin, Vector2.zero).magnitude, Is.GreaterThanOrEqualTo(8f), $"{contenu}");
            }
        }

        [UnityTest]
        public IEnumerator Un_glissement_qui_commence_dessus_deplace_la_carte()
        {
            var camera = CameraDEssai.Creer();
            Calques[Calque.Ecran].Add(new SurfaceDeLaCarte(camera));
            yield return MiseEnPage();

            foreach (var depart in new[] { Tuiles.worldBound.center, Temps.worldBound.center, new Vector2(180f, 10f) })
                Assert.That(Calques.panel.Pick(depart), Is.InstanceOf<SurfaceDeLaCarte>(), $"{depart}");
            Doigt.Glisser(Calques.panel, Tuiles.worldBound.center, Tuiles.worldBound.center + new Vector2(0f, 30f));

            Assert.That(camera.Etat, Is.EqualTo(EtatDeCamera.Libre));
        }

        // ─── Le score et la couleur ───

        [UnityTest]
        public IEnumerator Le_score_pas_encore_recu_est_un_tiret_puis_ses_valeurs_se_lisent_en_toutes_lettres()
        {
            var hierarchie = new AccessibilityHierarchy();
            _cadre.AjouterA(hierarchie);
            yield return MiseEnPage();
            Assert.That(Valeurs, Is.EqualTo(new[] { "—", "— pts", "2 j 04 h" }));
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Score pas encore reçu", "Temps restant : 2 jours et 4 heures" }));

            _cadre.Score = new Score(124, 12400);
            yield return MiseEnPage();
            Assert.That(Valeurs, Is.EqualTo(new[] { "124", "12 400 pts", "2 j 04 h" }));
            Assert.That(Lus(hierarchie).First().Replace('\u00A0', ' '), Is.EqualTo("124 hexagones, 12 400 points"));
        }

        // Un color_id que la palette n'a pas se dessine en outline, comme une tuile (spec UX §3.3).
        [Test]
        public void L_hexagone_est_a_la_couleur_du_joueur_ou_a_celle_de_sa_feuille([Values(1, 10, 0, 11)] int colorId)
        {
            _cadre.Afficher(CadreDEssai.Partie(Maintenant.AddHours(52), colorId));

            var fond = _cadre.Q<SurfaceHexagonale>().Fond;
            Assert.That(fond.HasValue ? "#" + ColorUtility.ToHtmlStringRGB(fond.Value) : null, Is.EqualTo(PaletteDesJoueurs.Contient(colorId) ? PaletteDesJoueurs.Hexadecimale(colorId) : null));
        }

        // ─── Le temps ───

        // À l'heure du poste : c'est l'instant du changement qui est sous test.
        [UnityTest]
        public IEnumerator Le_temps_change_a_l_instant_dit_et_prend_sa_couleur_sous_dix_minutes([Values] bool sombre)
        {
            yield return Regler(systeme => systeme.ModeSombre = sombre);
            Calques[Calque.Cadre].Clear();
            Calques[Calque.Cadre].Add(_cadre = new CadreDuHaut(Textes.Fr));
            _cadre.Afficher(CadreDEssai.Partie(DateTimeOffset.UtcNow.AddMinutes(10).AddSeconds(0.5)));
            yield return MiseEnPage();
            Assert.That((Valeurs[2], Couleur(Temps)), Is.EqualTo(("10 min", sombre ? "EDEAE0" : "FDFBF6")));

            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That((Valeurs[2], Couleur(Temps)), Is.EqualTo(("09:59", "F5C77E")));

            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Valeurs[2], Is.EqualTo("09:58"));
        }

        // Au retour au premier plan, le système est relu. « 47 min » et « 46 min » ont la même largeur : aucune mise en page
        // ne dirait le changement au lecteur d'écran.
        [UnityTest]
        public IEnumerator Au_retour_au_premier_plan_le_temps_est_a_l_heure_et_sa_lecture_aussi()
        {
            var hierarchie = new AccessibilityHierarchy();
            _cadre.AjouterA(hierarchie);
            _cadre.Afficher(CadreDEssai.Partie(Maintenant.AddMinutes(47)));
            yield return MiseEnPage();
            Assert.That(Valeurs[2], Is.EqualTo("47 min"));

            _maintenant = Maintenant.AddMinutes(1);
            Reglages.Appliquer();
            Assert.That(Valeurs[2], Is.EqualTo("46 min"));
            Assert.That(Lus(hierarchie).Last(), Is.EqualTo("Temps restant : 46 minutes"));

            _maintenant = Maintenant.AddDays(1);
            yield return Regler(_ => { });
            Assert.That((Valeurs[2], Couleur(Temps)), Is.EqualTo(("Terminée", "FDFBF6")));
        }

        // ─── Le repli ───

        static readonly (int Largeur, int Centiemes)[] Seuils = { (360, 125), (411, 129), (461, 159) };

        // La plus petite taille de police, au centième, où les deux parties s'empilent : ce que donnent les métriques de Lato
        // (spec UX §7.1). Une police ou un écart qui change la déplace, et la spec avec elle.
        [UnityTest]
        public IEnumerator L_empilement_commence_a_la_taille_de_police_mesuree([ValueSource(nameof(Seuils))] (int Largeur, int Centiemes) seuil)
        {
            Redimensionner(new Vector2Int(seuil.Largeur, 800));
            var (cote, empile) = (100, 200);
            while (empile - cote > 1)
            {
                var milieu = (cote + empile) / 2;
                yield return Regler(systeme => systeme.EchelleDePolice = milieu / 100f);
                (cote, empile) = Empile ? (cote, milieu) : (milieu, empile);
            }

            Assert.That(empile, Is.EqualTo(seuil.Centiemes));
        }

        // De part et d'autre du seuil : ce sont les valeurs les plus larges qui décident, jamais celle du moment.
        [UnityTest]
        public IEnumerator Un_score_qui_grandit_et_un_temps_qui_raccourcit_ne_changent_pas_la_disposition(
            [ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 1.15f, 1.3f, 1.5f, 2f)] float police)
        {
            Redimensionner(taille);
            yield return Regler(systeme => systeme.EchelleDePolice = police);
            var empile = Empile;

            foreach (var (score, minutes) in new[] { (new Score(9, 900), 60), (new Score(1000, 100000), 60 * 24 * 7), (Score.LePlusLarge, 60 * 24 * 7), (Score.LePlusLarge, -1) })
            {
                _cadre.Score = score;
                _cadre.Afficher(CadreDEssai.Partie(Maintenant.AddMinutes(minutes)));
                yield return MiseEnPage();
                Assert.That(Empile, Is.EqualTo(empile), string.Join(", ", Valeurs));
                Assert.That(empile || DuTemps.worldBound.xMin - DuScore.worldBound.xMax >= 24f, Is.True, "24 dp de carte entre elles");
            }
        }

        [UnityTest]
        public IEnumerator Une_valeur_plus_large_que_prevu_compte_a_son_tour()
        {
            yield return MiseEnPage();
            Assert.That(Empile, Is.False);

            _cadre.Score = new Score(1234567890, 123456789000);
            yield return MiseEnPage();

            Assert.That(Empile, Is.True);
        }

        [UnityTest]
        public IEnumerator Empile_le_temps_est_sous_le_score_au_meme_bord_et_rien_ne_retrecit([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            Redimensionner(taille);
            _cadre.Score = Score.LePlusLarge;
            yield return MiseEnPage();
            var avant = Contenus.Select(texte => texte.resolvedStyle.fontSize).ToArray();

            yield return Regler(systeme => systeme.EchelleDePolice = 2f);

            Assert.That(Empile, Is.True);
            Assert.That(Contenus.Select(texte => texte.resolvedStyle.fontSize), Is.EqualTo(avant.Select(corps => corps * 2f)));
            Assert.That(DuTemps.worldBound.xMin, Is.EqualTo(DuScore.worldBound.xMin));
            Assert.That(_cadre.worldBound.yMax, Is.GreaterThanOrEqualTo(DuTemps.worldBound.yMax));
            Assert.That(Tuiles.worldBound.yMin, Is.EqualTo(28f), "le nombre de tuiles en première ligne");
            Assert.That(_cadre.Q<SurfaceHexagonale>().worldBound.center.y, Is.EqualTo(Tuiles.worldBound.center.y).Within(Pixel), "l'hexagone en face de lui");
        }
    }
}
