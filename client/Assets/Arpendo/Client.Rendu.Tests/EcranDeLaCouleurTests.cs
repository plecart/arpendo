using System;
using System.Collections;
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
    /// <summary>La page des couleurs, mise en page aux trois tailles d'écran du projet (spec UX §4, §5.3).</summary>
    public class EcranDeLaCouleurTests : TestsDeRendu
    {
        static readonly int[] Prises = { 2, 3 };

        EcranDeLaCouleur _ecran;

        [SetUp]
        public void Poser()
        {
            _ecran = new EcranDeLaCouleur(Textes.Fr);
            _ecran.Afficher(EtatDeLaGrille.Prete, Prises, 7, actif: true);
            Calques[Calque.Ecran].Add(_ecran);
        }

        Bouton Suite => _ecran.Query<Bouton>().Last();

        ScrollView Defilement => _ecran.Q<ScrollView>();

        Rect Couleurs => _ecran.Q(className: "couleurs__grille").worldBound;

        // Le bas de l'œuf est à 59 % (spec UX §4).
        [UnityTest]
        public IEnumerator Les_couleurs_sont_au_milieu_entre_l_œuf_et_le_bouton_et_rien_ne_defile([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille);
            Assert.That(Defilement.verticalScroller.highValue, Is.LessThanOrEqualTo(Pixel), "tout tient");
            var bouton = Suite.worldBound;
            Assert.That((bouton.x, bouton.xMax, bouton.height), Is.EqualTo((20f, taille.x - 20f, taille.x == 360 ? 58f : 64f)));
            Assert.That(taille.y - bouton.yMax, Is.EqualTo(Mathf.Max(34f, 0.05f * taille.y)).Within(Pixel));
            Assert.That(Couleurs.y - 0.595f * taille.y, Is.EqualTo(bouton.y - Couleurs.yMax).Within(2f * Pixel).And.GreaterThan(20f));
            Assert.That(Couleurs.center.x, Is.EqualTo(taille.x / 2f).Within(Pixel));
        }

        // D'une page à l'autre, le signe ne bouge pas (spec UX §4), et la carte le remplit, sous sa trame.
        [UnityTest]
        public IEnumerator Le_signe_est_au_pixel_celui_du_pseudo_et_de_l_Accueil_et_porte_la_carte([ValueSource(nameof(Tailles))] Vector2Int taille, [Values(1f, 2f)] float echelle)
        {
            Calques[Calque.Ecran].Add(new EcranDuPseudo(Textes.Fr));
            Calques[Calque.Ecran].Add(new EcranDAccueil(Textes.Fr));
            yield return Montrer(taille, echelle);
            var signes = Calques.Query(className: "signe-de-pres__carre").ToList();
            Assert.That((signes.Count, signes.Select(signe => signe.worldBound).Distinct().Count()), Is.EqualTo((3, 1)));
            Assert.That(signes[0].Children().Select(enfant => enfant.GetType()), Is.EqualTo(new[] { typeof(MorceauDeCarte), typeof(Forme) }));
            Assert.That(signes[0][0].worldBound, Is.EqualTo(signes[0].worldBound));
        }

        [Test]
        public void La_carte_prend_la_couleur_choisie_et_reste_libre_sans_elle()
        {
            Assert.That(_ecran.Q<MorceauDeCarte>().ColorId, Is.EqualTo(7));
            foreach (var etat in new[] { EtatDeLaGrille.Prete, EtatDeLaGrille.Lecture, EtatDeLaGrille.Erreur })
            {
                _ecran.Afficher(etat, Prises, null);
                Assert.That(_ecran.Q<MorceauDeCarte>().ColorId, Is.Null);
            }
        }

        // La place de chaque message, et rien qui bouge.
        [UnityTest]
        public IEnumerator Un_message_parait_sous_les_couleurs_ou_au_dessus_de_jouer_sans_rien_deplacer([ValueSource(nameof(Tailles))] Vector2Int taille, [Values] bool deJouer)
        {
            yield return Montrer(taille);
            var (couleurs, bouton) = (Couleurs, Suite.worldBound);
            if (deJouer)
                _ecran.Afficher(EtatDeLaGrille.Prete, Prises, 7, jouer: true, actif: true, messageDeJouer: Textes.Fr["attenteServeurInjoignable"]);
            else
                _ecran.Afficher(EtatDeLaGrille.Prete, Prises, null, Textes.Fr["couleurVientDEtrePrise"]);
            yield return MiseEnPage();
            Assert.That((Couleurs, Suite.worldBound), Is.EqualTo((couleurs, bouton)));
            var message = Message.worldBound;
            Assert.That(Message.Q<Icone>().text, Is.EqualTo(Icone.Avertissement));
            Assert.That(message.x, Is.EqualTo(20f));
            Assert.That(deJouer ? bouton.y - message.yMax : message.y - couleurs.yMax, Is.EqualTo(deJouer ? 8f : 12f).Within(Pixel));
            Assert.That(Mathf.Min(message.y - couleurs.yMax, bouton.y - message.yMax), Is.GreaterThanOrEqualTo(8f - Pixel));
        }

        // La lecture ratée se dit à la place des couleurs, une fois.
        [Test]
        public void L_echec_de_la_lecture_ne_se_dit_pas_aussi_sous_elle()
        {
            _ecran.Afficher(EtatDeLaGrille.Erreur, Prises, null, Textes.Fr["couleursErreur"]);
            Assert.That((_ecran.Message, _ecran.Q<GrilleDesCouleurs>().Q<LigneDeMessage>().Message), Is.EqualTo(("", Textes.Fr["couleursErreur"])));
        }

        // À 200 %, tout ce qui est sous le signe défile, bouton compris (spec UX §4).
        [UnityTest]
        public IEnumerator A_200_pour_cent_les_couleurs_et_le_bouton_s_atteignent_et_le_message_vient_en_vue([ValueSource(nameof(Tailles))] Vector2Int taille)
        {
            yield return Montrer(taille, 2f);
            _ecran.Afficher(EtatDeLaGrille.Prete, Prises, null, Textes.Fr["couleurVientDEtrePrise"]);
            yield return MiseEnPage();
            yield return MiseEnPage();
            VerifierVisible(Message);

            foreach (var element in new[] { _ecran.Q(className: "couleurs__grille"), Suite })
            {
                Defilement.ScrollTo(element);
                yield return MiseEnPage();
                VerifierVisible(element);
            }
            // Le contour d'une couleur choisie déborde de 9 dp au plus : le haut du défilement ne le coupe pas.
            _ecran.RevenirEnHaut();
            yield return MiseEnPage();
            Assert.That(Couleurs.y - Defilement.contentViewport.worldBound.y, Is.GreaterThanOrEqualTo(12f - Pixel));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_lit_ce_que_chaque_etat_montre()
        {
            var hierarchie = new AccessibilityHierarchy();
            _ecran.AjouterA(hierarchie);
            _ecran.Afficher(EtatDeLaGrille.Erreur, Prises, null, Textes.Fr["couleursErreur"]);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Choisis ta couleur", Textes.Fr["couleursErreur"], "Réessayer", "Suivant" }));

            _ecran.Afficher(EtatDeLaGrille.Lecture, Array.Empty<int>(), null);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Choisis ta couleur", "Suivant" }));
        }

        LigneDeMessage Message => _ecran.Q(className: "couleur__message").Q<LigneDeMessage>();

        void VerifierVisible(VisualElement element)
        {
            var (cadre, fenetre) = (element.worldBound, Defilement.contentViewport.worldBound);
            Assert.That(cadre.yMin >= fenetre.yMin - Pixel && cadre.yMax <= fenetre.yMax + Pixel, Is.True, $"{element}, {cadre}, sort de {fenetre}");
        }

        IEnumerator Montrer(Vector2Int taille, float echelle = 1f)
        {
            Redimensionner(taille);
            yield return Regler(systeme => (systeme.EchelleDePolice, systeme.ZoneSure) = (echelle, new Rect(0f, 0f, taille.x, taille.y - BarreDEtat)));
            yield return MiseEnPage();
        }
    }
}
