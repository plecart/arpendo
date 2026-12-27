using System;
using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Carte;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le rendu au repos après une seconde, et ce qui le réveille.</summary>
    public class RythmeDuRenduTests : TestsDeRendu
    {
        static readonly Vector2 Centre = new Vector2(PanneauDeRendu.Largeur, PanneauDeRendu.Hauteur) / 2f;

        // Chaque réveil, sur le banc où il se produit.
        static readonly Dictionary<string, Action<RythmeDuRenduTests>> Reveils = new Dictionary<string, Action<RythmeDuRenduTests>>
        {
            ["un doigt posé"] = banc => Doigt.Poser(banc.Calques.panel, Centre),
            ["la caméra"] = banc => banc._camera.PointSuivi = new PointDeCarte(48.85319, 2.36920),
            ["une transition"] = banc => banc._cible.style.opacity = 0.5f,
            ["un texte"] = banc => banc._texte.text = "autre",
            ["une relecture du système"] = banc => banc.Reglages.Appliquer(),
            ["un réveil demandé"] = _ => RythmeDuRendu.Reveiller(),
        };

        static IEnumerable<string> NomsDesReveils => Reveils.Keys;

        CameraDeCarte _camera;
        VisualElement _cible;
        Texte _texte;
        GameObject _objet;
        int _cadenceDAvant;

        [SetUp]
        public void OuvrirLaCarte()
        {
            _cadenceDAvant = Application.targetFrameRate;
            _camera = new CameraDeCarte(new PointDeCarte(48.86745, 2.36350), 16, 60, () => 0);
            _cible = new VisualElement();
            _cible.AddToClassList("calque");
            _cible.style.transitionProperty = new List<StylePropertyName> { "opacity" };
            _cible.style.transitionDuration = new List<TimeValue> { new TimeValue(100, TimeUnit.Millisecond) };
            // Un élément qui garde ses gestes pour lui.
            _cible.RegisterCallback<PointerDownEvent>(appui =>
            {
                _cible.CapturePointer(appui.pointerId);
                appui.StopPropagation();
            });
            _cible.RegisterCallback<PointerUpEvent>(levee => _cible.ReleasePointer(levee.pointerId));
            _texte = new Texte(Texte.Corps, "un");
            _cible.Add(_texte);
            Calques[Calque.Ecran].Add(_cible);
            _objet = new GameObject(nameof(RythmeDuRendu));
            _objet.AddComponent<RythmeDuRendu>().Suivre(Calques, _camera);
        }

        [TearDown]
        public void Retirer() => Object.DestroyImmediate(_objet);

        [UnityTest]
        public IEnumerator Au_repos_une_seconde_le_rendu_passe_a_une_image_par_seconde_puis_se_reveille(
            [ValueSource(nameof(NomsDesReveils))] string reveil)
        {
            yield return null;
            Assert.That(Application.targetFrameRate, Is.EqualTo(30));
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));

            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));

            Reveils[reveil](this);
            yield return MiseEnPage();
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Tant_qu_un_element_tient_un_doigt_le_rendu_ne_se_repose_pas()
        {
            yield return null;
            Doigt.Poser(Calques.panel, Centre);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));

            Doigt.Lever(Calques.panel, Centre);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));
        }

        [UnityTest]
        public IEnumerator Detruit_il_rend_les_reglages_du_moteur()
        {
            yield return new WaitForSecondsRealtime(1.3f);

            Object.DestroyImmediate(_objet);

            Assert.That((Application.targetFrameRate, OnDemandRendering.renderFrameInterval), Is.EqualTo((_cadenceDAvant, 1)));
        }
    }
}
