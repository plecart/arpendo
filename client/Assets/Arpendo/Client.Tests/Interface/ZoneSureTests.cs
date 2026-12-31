using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;

namespace Arpendo.Client.Tests.Interface
{
    /// <summary>Les marges de la zone sûre (spec UX §2.3).</summary>
    public class ZoneSureTests
    {
        // Un écran de 1080 × 2400 px à 3 px par unité : 120 px d'encoche en haut, 60 px de gestes en bas.
        [Test]
        public void Les_marges_sont_en_unites_du_panneau_et_l_origine_du_systeme_en_bas()
        {
            Assert.That(ZoneSure.Marges(new Rect(30f, 60f, 1035f, 2220f), new Vector2(1080f, 2400f), clavier: 0f, pixelsParUnite: 3f),
                Is.EqualTo((40f, 5f, 20f, 10f)));
        }

        // Le même écran. Une encoche plus basse que la barre d'état est dedans ; plus haute, elle en dépasse.
        [TestCase(0f, 120f, 60f, TestName = "Sans_encoche_les_barres_seules")]
        [TestCase(90f, 120f, 60f, TestName = "Encoche_dans_la_barre_d_etat")]
        [TestCase(150f, 150f, 60f, TestName = "Encoche_plus_haute_que_la_barre_d_etat")]
        public void La_zone_sure_ecarte_les_encoches_et_les_barres_du_systeme(float encoche, float haut, float bas)
        {
            var ecran = new Vector2(1080f, 2400f);
            Assert.That(ZoneSure.HorsDesBarres(new Rect(0f, 0f, 1080f, 2400f - encoche), ecran, (0, 120, 0, 60)), Is.EqualTo(new Rect(0f, bas, 1080f, 2400f - haut - bas)));
            Assert.That(ZoneSure.HorsDesBarres(new Rect(30f, 0f, 1035f, 2400f), ecran, (40, 0, 10, 0)), Is.EqualTo(new Rect(40f, 0f, 1025f, 2400f)));
        }

        // Le clavier couvre la barre de gestes : sa hauteur la comprend, et remplace sa marge.
        [TestCase(0f, 20f, TestName = "Clavier_ferme_la_marge_basse_est_celle_de_la_zone_sure")]
        [TestCase(788f, 197f, TestName = "Clavier_ouvert_la_marge_basse_est_sa_hauteur")]
        [TestCase(40f, 20f, TestName = "Clavier_plus_bas_que_la_zone_sure_la_marge_basse_ne_descend_pas")]
        public void La_marge_basse_est_la_plus_haute_des_deux(float clavier, float bas)
        {
            Assert.That(ZoneSure.Marges(new Rect(0f, 80f, 1080f, 2320f), new Vector2(1080f, 2400f), clavier, pixelsParUnite: 4f).Bas, Is.EqualTo(bas));
        }

        // À 8 dp du côté, seul le haut du coin est à 8 dp de l'arc : la marge est le rayon.
        [TestCase(16f, 0f, 30f, TestName = "Coins_droits_30_dp_du_bord")]
        [TestCase(16f, 48f, 30f, TestName = "Coins_de_48_dp_l_arc_en_demande_24_le_bord_30")]
        [TestCase(16f, 80f, 47.02f, TestName = "Coins_de_80_dp_l_arc_l_emporte")]
        [TestCase(8f, 48f, 48f, TestName = "A_8_dp_du_cote_la_marge_est_le_rayon")]
        [TestCase(8f, null, 48f, TestName = "Rayon_inconnu_compte_48_dp")]
        public void La_marge_hors_des_coins_garde_8_dp_a_l_arc_et_30_au_bord(float retrait, float? rayon, float marge)
        {
            Assert.That(ZoneSure.MargeHorsDesCoins(retrait, rayon), Is.EqualTo(marge).Within(0.01f));
        }

        // Pas encore mis en page, le panneau n'a pas d'échelle : aucune marge ne se calcule sur elle.
        [Test]
        public void Avant_la_mise_en_page_aucune_marge_n_est_posee()
        {
            var zone = new ZoneSure();
            using var panneau = new PanneauDeTest(zone);
            Assert.That(zone.style.paddingTop.keyword, Is.EqualTo(UnityEngine.UIElements.StyleKeyword.Null));
        }
    }
}
