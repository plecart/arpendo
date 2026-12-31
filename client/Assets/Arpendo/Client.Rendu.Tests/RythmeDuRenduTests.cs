using System;
using System.Collections;
using System.Collections.Generic;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Interface;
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
        // Chaque réveil, sur le banc où il se produit.
        static readonly Dictionary<string, Action<RythmeDuRenduTests>> Reveils = new Dictionary<string, Action<RythmeDuRenduTests>>
        {
            ["un doigt posé"] = banc => Doigt.Poser(banc.Calques.panel, Centre),
            ["la caméra"] = banc => banc._camera.PointSuivi = CameraDEssai.Bastille,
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
            _camera = CameraDEssai.Creer();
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

            // La cible de 30, que l'éditeur supporte, figeait le téléphone d'un rendu à l'autre (RythmeDuRendu).
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That((OnDemandRendering.renderFrameInterval, Application.targetFrameRate), Is.EqualTo((30, 1000)));

            Reveils[reveil](this);
            yield return MiseEnPage();
            Assert.That((OnDemandRendering.renderFrameInterval, Application.targetFrameRate), Is.EqualTo((1, 30)));
        }

        // Animations coupées, il s'en va sans transition, et sans changer de texte.
        [UnityTest]
        public IEnumerator Le_bandeau_de_la_carte_qui_s_en_va_reveille_le_rendu()
        {
            yield return Regler(systeme => systeme.EchelleDesAnimations = 0f);
            var habillage = CadreDEssai.Poser(Calques, Textes.Fr);
            habillage.Signaler(ConditionDuBandeau.ServeurInjoignable);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30));

            habillage.Signaler(null);
            yield return MiseEnPage();

            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(1));
        }

        // Sous dix minutes, le chiffre change chaque seconde, et le rendu continu est admis (issue #214, décision 18).
        [UnityTest]
        public IEnumerator Le_temps_restant_ne_garde_le_rendu_eveille_que_sous_dix_minutes([Values(52 * 60, 9)] int minutes)
        {
            var cadre = new CadreDuHaut(Textes.Fr);
            cadre.Afficher(CadreDEssai.Partie(DateTimeOffset.UtcNow.AddMinutes(minutes).AddSeconds(30)));
            Calques[Calque.Cadre].Add(cadre);
            yield return new WaitForSecondsRealtime(2.5f);

            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(minutes == 9 ? 1 : 30));
        }

        [UnityTest]
        public IEnumerator Au_repos_l_application_tourne_encore_a_30_pour_un_rendu_par_seconde()
        {
            yield return new WaitForSecondsRealtime(1.3f);

            var (tours, rendus) = (0, 0);
            var fin = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < fin)
            {
                yield return null;
                tours++;
                if (OnDemandRendering.willCurrentFrameRender)
                    rendus++;
            }

            Assert.That(tours, Is.InRange(15, 40), "tours en une seconde");
            Assert.That(rendus, Is.LessThanOrEqualTo(2), "rendus en une seconde");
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
