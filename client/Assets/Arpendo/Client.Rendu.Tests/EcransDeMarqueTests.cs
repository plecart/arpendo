using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>L'attente du démarrage et la mise à jour, mises en page (spec UX §2.1, §4, §11.2).</summary>
    public class EcransDeMarqueTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Le_bloc_de_marque_a_ses_ecarts_et_se_centre_dans_la_zone_utile()
        {
            var attente = new EcranDAttente(Textes.Fr);
            Calques[Calque.Ecran].Add(attente);
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, 360f, 736f));

            var (signe, logotype, accroche) = (Cadre(attente, "signe"), Cadre(attente, "logotype"), Cadre(attente, "accroche"));
            Assert.That((signe.size, signe.center.x), Is.EqualTo((new Vector2(96f, 96f), 180f)));
            Assert.That((logotype.yMin - signe.yMax, accroche.yMin - logotype.yMax), Is.EqualTo((12f, 8f)));
            // De l'encoche (40) au haut de la bande basse (56 + 16) au-dessus de la barre de gestes (24).
            Assert.That((signe.yMin + accroche.yMax) / 2f, Is.EqualTo((40f + 800f - 24f - 72f) / 2f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator Le_bloc_ne_bouge_pas_de_l_attente_a_l_echec_ni_a_la_mise_a_jour([Values(1f, 2f)] float echelle)
        {
            var attente = new EcranDAttente(Textes.Fr);
            var miseAJour = new EcranDeMiseAJour(Textes.Fr);
            Calques[Calque.Ecran].Add(attente);
            Calques[Calque.Bloquant].Add(miseAJour);
            yield return Regler(systeme => systeme.EchelleDePolice = echelle);
            var place = attente.Q<BlocDeMarque>().worldBound;
            Assert.That(attente.Q<Bouton>().worldBound.size, Is.EqualTo(Vector2.zero), "l'attente n'a que le bloc");
            Assert.That(miseAJour.Q<BlocDeMarque>().worldBound, Is.EqualTo(place));

            attente.AfficherLEchec(true);
            yield return MiseEnPage();
            Assert.That(attente.Q<BlocDeMarque>().worldBound, Is.EqualTo(place));
            Assert.That(attente.Q<Bouton>().worldBound, Is.EqualTo(new Rect(16f, 728f, 328f, 56f)));
        }

        [UnityTest]
        public IEnumerator Reessayer_se_demande_et_l_ecran_attend_qu_on_lui_dise()
        {
            var demandes = 0;
            var attente = new EcranDAttente(Textes.Fr);
            attente.ReessayerDemande += () => demandes++;
            Calques[Calque.Ecran].Add(attente);
            attente.AfficherLEchec(true);
            yield return MiseEnPage();
            attente.Q<Bouton>().Appuyer();
            Assert.That(demandes, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Le_lecteur_d_ecran_ne_lit_que_ce_que_l_attente_affiche()
        {
            var hierarchie = new AccessibilityHierarchy();
            var attente = new EcranDAttente(Textes.Fr);
            attente.AjouterA(hierarchie);
            Calques[Calque.Ecran].Add(attente);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain" }));

            attente.AfficherLEchec(true);
            yield return MiseEnPage();
            Assert.That(Lus(hierarchie), Is.EqualTo(new[] { "Arpendo", "prends du terrain", "Le serveur ne répond pas.", "Réessayer" }));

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

        // Si rien ne s'est ouvert, l'écran n'en sait rien : le second appui rouvre la fiche.
        [UnityTest]
        public IEnumerator La_mise_a_jour_ouvre_la_fiche_du_magasin_autant_de_fois_qu_on_la_touche()
        {
            var ouvertes = new List<string>();
            var miseAJour = new EcranDeMiseAJour(Textes.Fr, ouvertes.Add);
            Calques[Calque.Bloquant].Add(miseAJour);
            yield return MiseEnPage();
            miseAJour.Q<Bouton>().Appuyer();
            miseAJour.Q<Bouton>().Appuyer();
            Assert.That(ouvertes, Is.EqualTo(Enumerable.Repeat("https://play.google.com/store/apps/details?id=" + Application.identifier, 2)));
        }

        // La spec UX §1.2 : +0,02 em, qu'USS écrit 2px, un centième de cadratin l'unité.
        [UnityTest]
        public IEnumerator L_interlettrage_du_logotype_est_de_deux_centiemes_de_cadratin()
        {
            var bloc = new BlocDeMarque(Textes.Fr);
            Calques[Calque.Ecran].Add(bloc);
            yield return MiseEnPage();
            var logotype = bloc.Q<Label>(className: "bloc-de-marque__logotype");
            var avec = Largeur(logotype);
            logotype.style.letterSpacing = 0f;
            yield return MiseEnPage();
            Assert.That(avec - Largeur(logotype), Is.EqualTo("Arpendo".Length * 0.02f * 34f).Within(1f));
        }

        static IEnumerable<string> Lus(AccessibilityHierarchy hierarchie) =>
            hierarchie.rootNodes.Where(noeud => noeud.isActive).Select(noeud => noeud.label);

        static float Largeur(Label texte) => texte.MeasureTextSize(texte.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;

        static Rect Cadre(VisualElement ecran, string partie) => ecran.Q(className: "bloc-de-marque__" + partie).worldBound;
    }
}
