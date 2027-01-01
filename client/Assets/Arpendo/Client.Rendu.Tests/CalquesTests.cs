using System;
using System.Collections;
using System.Linq;
using Arpendo.Client.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La pile de calques et la zone sûre, mises en page (spec UX §2.2, §2.3).</summary>
    public class CalquesTests : TestsDeRendu
    {
        [UnityTest]
        public IEnumerator Un_calque_couvre_l_ecran_et_celui_du_plus_haut_rang_prend_le_toucher()
        {
            yield return null;
            Assert.That(Calques.panel.Pick(Centre), Is.Null, "des calques vides laissent passer le toucher");

            foreach (var calque in new[] { Calque.Bloquant, Calque.Ecran, Calque.Modale, Calque.Bandeau })
            {
                var contenu = new VisualElement { name = calque.ToString() };
                contenu.AddToClassList("calque");
                Calques[calque].Add(contenu);
            }
            yield return null;
            Assert.That(Calques[Calque.Bloquant].worldBound, Is.EqualTo(new Rect(0f, 0f, 2f * Centre.x, 2f * Centre.y)));
            Assert.That(Touche(), Is.EqualTo(nameof(Calque.Bloquant)));

            Calques[Calque.Bloquant].style.display = DisplayStyle.None;
            yield return null;
            Assert.That(Touche(), Is.EqualTo(nameof(Calque.Modale)));
        }

        // Le contrat de la spec UX §2.2.
        [Test]
        public void Les_rangs_sont_ceux_de_la_spec()
        {
            Assert.That(Enum.GetValues(typeof(Calque)).Cast<Calque>().Select(calque => (calque.ToString(), (int)calque)), Is.EqualTo(new[]
            {
                ("Ecran", 0), ("Cadre", 50), ("Controles", 100), ("Bandeau", 200), ("Feuille", 300), ("Modale", 400), ("Attribution", 450), ("Bloquant", 500),
            }));
        }

        // Une encoche de 40 px en haut, une barre de gestes de 24 px en bas.
        [UnityTest]
        public IEnumerator La_zone_sure_ecarte_le_contenu_des_barres_du_systeme_et_les_suit()
        {
            var contenu = Remplir(new ZoneSure());
            yield return null;
            Assert.That(contenu.worldBound, Is.EqualTo(new Rect(0f, 0f, 360f, 800f)));

            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, 360f, 736f));
            Assert.That(contenu.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 736f)));
        }

        // Rien ne signale le clavier : la hauteur change sans que le système soit relu (Regler).
        [UnityTest]
        public IEnumerator Le_clavier_remonte_le_contenu_de_la_zone_dont_il_sert_le_champ_puis_le_rend([Values] bool suit)
        {
            // L'autre ne le suit pas, ou son champ n'a pas le focus.
            var (suiveur, autre) = (Remplir(new ZoneSure(suitLeClavier: true)), Remplir(new ZoneSure(suitLeClavier: suit)));
            var champ = new TextField();
            suiveur.Add(champ);
            autre.Add(new TextField());
            champ.Focus();
            yield return Regler(systeme => systeme.ZoneSure = new Rect(0f, 24f, 360f, 736f));

            Reglages.HauteurDuClavier = 300f;
            yield return SuiviDuClavier();
            Assert.That(suiveur.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 460f)));
            Assert.That(autre.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 736f)));

            champ.Blur();
            Reglages.HauteurDuClavier = 200f;
            yield return SuiviDuClavier();
            Assert.That(suiveur.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 560f)), "il se ferme, le focus déjà parti");

            Reglages.HauteurDuClavier = 0f;
            yield return SuiviDuClavier();
            Assert.That(suiveur.worldBound, Is.EqualTo(new Rect(0f, 40f, 360f, 736f)));
        }

        VisualElement Remplir(ZoneSure zone)
        {
            var contenu = new VisualElement { style = { flexGrow = 1f } };
            zone.Add(contenu);
            var plan = new VisualElement();
            plan.AddToClassList("calque");
            plan.Add(zone);
            Calques[Calque.Ecran].Add(plan);
            return contenu;
        }

        string Touche() => ((VisualElement)Calques.panel.Pick(Centre))?.name;
    }
}
