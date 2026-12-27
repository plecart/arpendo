using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Le curseur de durée, dans un écran qui défile (spec UX §5.1).</summary>
    public class CurseurDeDureeTests : TestsDeRendu
    {
        readonly List<int> _choisies = new List<int>();
        CurseurDeDuree _curseur;
        ScrollView _defilement;

        [SetUp]
        public void Poser()
        {
            _choisies.Clear();
            _curseur = new CurseurDeDuree(Textes.Fr) { style = { marginTop = 300f, marginLeft = 16f, marginRight = 16f, marginBottom = 1000f } };
            _curseur.DureeChoisie += duree =>
            {
                _curseur.Duree = duree;
                _choisies.Add(DureeDePartie.Toutes.ToList().IndexOf(duree));
            };
            _defilement = new ScrollView();
            _defilement.AddToClassList("calque");
            _defilement.Add(_curseur);
            Calques[Calque.Ecran].Add(_defilement);
        }

        [UnityTest]
        public IEnumerator Un_appui_saute_au_cran_le_plus_proche_et_la_poignee_y_est_toujours_pendant_le_geste()
        {
            yield return MiseEnPage();
            var crans = _curseur.Query(className: "curseur__cran").ToList().Select(cran => cran.worldBound.center).ToArray();
            Assert.That((crans.Length, Ligne.worldBound.height, Poignee.layout.size), Is.EqualTo((8, 48f, new Vector2(22f, 22f))));
            Assert.That(Poignee.worldBound.center, Is.EqualTo(crans[4]), "24 h au départ");

            // Au bord haut de la ligne, plus près du troisième que du deuxième.
            Doigt.Poser(Calques.panel, new Vector2(crans[2].x - 20f, Ligne.worldBound.yMin + 1f));
            for (var pas = 1; pas <= 10; pas++)
            {
                yield return null;
                Assert.That(crans.Any(cran => Vector2.Distance(cran, Poignee.worldBound.center) < 0.5f), Is.True, "entre deux crans");
                Doigt.Bouger(Calques.panel, new Vector2(crans[2].x + pas * 9f, crans[2].y));
            }
            Doigt.Lever(Calques.panel, new Vector2(crans[2].x + 90f, crans[2].y));
            Doigt.Bouger(Calques.panel, crans[7]);
            Assert.That(_choisies, Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That(_curseur.Q<Label>(className: "curseur__valeur").text, Is.EqualTo("24 h"));
        }

        [UnityTest]
        public IEnumerator Le_defilement_de_l_ecran_ne_lui_vole_pas_le_geste()
        {
            yield return MiseEnPage();
            var (debut, fin) = (Ligne.worldBound.center, new Vector2(340f, 200f));
            Doigt.Glisser(Calques.panel, debut, debut + new Vector2(10f, -60f), fin);
            Doigt.Lever(Calques.panel, fin);
            yield return MiseEnPage();
            Assert.That((_choisies.Last(), _defilement.scrollOffset), Is.EqualTo((7, Vector2.zero)));

            // Témoin : à côté du curseur, le même geste fait défiler l'écran.
            debut = _curseur.worldBound.center + 200f * Vector2.up;
            Doigt.Glisser(Calques.panel, debut, debut + new Vector2(10f, -60f), debut + new Vector2(10f, -100f));
            Assert.That(_defilement.scrollOffset.y, Is.GreaterThan(0f));
        }

        // Le panneau enverrait la flèche à un voisin, ici un bouton.
        [UnityTest]
        public IEnumerator Les_fleches_avancent_d_un_cran_sans_deplacer_le_focus_et_s_arretent_aux_extremites()
        {
            Calques[Calque.Ecran].Add(Bouton.DAction("Voisin"));
            yield return MiseEnPage();
            Ligne.Focus();
            foreach (var fleche in Enumerable.Repeat(NavigationMoveEvent.Direction.Right, 5).Append(NavigationMoveEvent.Direction.Left))
            {
                using var evenement = NavigationMoveEvent.GetPooled(fleche);
                Calques.panel.visualTree.SendEvent(evenement);
            }
            Assert.That(_choisies, Is.EqualTo(new[] { 5, 6, 7, 6 }));
            Assert.That(Calques.panel.focusController.focusedElement, Is.SameAs(Ligne));
        }

        VisualElement Ligne => _curseur.Q(className: "curseur__ligne");

        VisualElement Poignee => _curseur.Q(className: "curseur__poignee");
    }
}
