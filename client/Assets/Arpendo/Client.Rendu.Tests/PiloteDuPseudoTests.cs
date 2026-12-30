using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// L'envoi du pseudo, et le focus du champ, donc le clavier, de l'arrivée au départ (spec UX §4.1).
    /// </summary>
    public class PiloteDuPseudoTests : TestsDeRendu
    {
        // Tout pseudo est disponible ; le compte lu et l'envoi attendent le test, comme le réseau : leur
        // réponse n'arrive jamais pendant l'appui qui les demande.
        sealed class FauxCompte : ICompteDuJoueur
        {
            public TaskCompletionSource<ReponseDuCompte> Lecture { get; } = new TaskCompletionSource<ReponseDuCompte>();

            public TaskCompletionSource<IssueAuthentifiee> Envoi { get; } = new TaskCompletionSource<IssueAuthentifiee>();

            public int Envois { get; private set; }

            public Task<ReponseDuCompte> MonCompte() => Lecture.Task;

            public Task<ReponseDeDisponibilite> Disponibilite(string pseudo) => Task.FromResult(new ReponseDeDisponibilite(null, disponible: true));

            public Task<IssueAuthentifiee> ChoisirLePseudo(string pseudo)
            {
                Envois++;
                return Envoi.Task;
            }
        }

        FauxCompte _compte;
        PiloteDuPseudo _pilote;
        bool _reseauPresent;

        [SetUp]
        public void Arriver()
        {
            _reseauPresent = true;
            _pilote = new PiloteDuPseudo(Textes.Fr, _compte = new FauxCompte(), () => _reseauPresent);
            _pilote.SequenceAReprendre += _pilote.Ecran.RemoveFromHierarchy;
            Calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver();
        }

        TextField Saisie => _pilote.Ecran.Champ.Saisie;

        VisualElement Focalise => (VisualElement)Calques.panel.focusController.focusedElement;

        [UnityTest]
        public IEnumerator Continuer_envoie_une_fois_sous_son_indicateur_et_le_champ_garde_le_pseudo_envoye()
        {
            yield return Envoyer();
            Assert.That((Continuer.EnCours, Continuer.Actif, _compte.Envois), Is.EqualTo((true, false, 1)));

            Continuer.Appuyer();
            Saisie.value = "Alexi";
            _reseauPresent = false;
            _pilote.Tic();
            Assert.That((Saisie.value, Continuer.EnCours, _compte.Envois), Is.EqualTo(("Alex", true, 1)));
            Assert.That(_pilote.Conditions.Keys, Is.EqualTo(new[] { ConditionDuBandeau.PasDeReseau }), "le bandeau, l'envoi compris");
        }

        [UnityTest]
        public IEnumerator Un_echec_laisse_le_focus_et_le_curseur_au_champ_qui_les_a_gardes()
        {
            Assert.That(Focalise, Is.SameAs(Saisie), "à l'arrivée");
            yield return Envoyer();
            Saisie.SelectRange(2, 2);
            yield return Echouer();
            Assert.That((Focalise, Saisie.cursorIndex, Saisie.selectIndex), Is.EqualTo(((VisualElement)Saisie, 2, 2)));

            Saisie.value = "Alexi";
            Assert.That((Continuer.EnCours, Saisie.value), Is.EqualTo((false, "Alexi")), "le champ reprend la frappe");
        }

        [UnityTest]
        public IEnumerator Un_echec_rend_le_focus_au_champ_qui_l_a_perdu_et_la_fin_le_lui_retire()
        {
            yield return Envoyer();
            Saisie.Blur();
            yield return Echouer();
            Assert.That((Focalise, Saisie.cursorIndex, Saisie.selectIndex), Is.EqualTo(((VisualElement)Saisie, 4, 4)));

            // Le compte relu a son pseudo : la séquence reprend, et le champ, focalisé, doit apprendre qu'il
            // perd le focus pour que son clavier se ferme.
            var focusPerdus = 0;
            Saisie.RegisterCallback<FocusOutEvent>(_ => focusPerdus++);
            Le("Réessayer").Appuyer();
            _compte.Lecture.SetResult(new ReponseDuCompte(null, "compte-1", "Alex"));
            yield return FinDeTransition();
            Assert.That((_pilote.Ecran.panel, focusPerdus), Is.EqualTo(((IPanel)null, 1)));

            Calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver();
            Assert.That((Focalise, Saisie.value), Is.EqualTo(((VisualElement)Saisie, "")));
        }

        // Le champ prend le focus avant sa première mise en page : son curseur se dessinait à la hauteur du dernier texte
        // mesuré, jusqu'à la frappe. La page revient neuve, ou la même. Celle du SetUp a pu se dessiner avant le test.
        [UnityTest]
        public IEnumerator Le_curseur_d_un_champ_vide_a_la_hauteur_de_la_ligne_a_chaque_arrivee([Values] bool neuve)
        {
            for (var arrivee = 1; arrivee <= 3; arrivee++)
            {
                _pilote.Ecran.RemoveFromHierarchy();
                if (neuve || arrivee == 1)
                    Arriver();
                else
                {
                    Calques[Calque.Ecran].Add(_pilote.Ecran);
                    _pilote.Arriver();
                }
                var texte = Saisie.Q(className: TextField.inputUssClassName).Q<TextElement>();
                var enCache = false;
                texte.generateVisualContent += _ => enCache = DuCurseur<bool>(texte, "get_IsCachedPermanent");
                yield return FinDeTransition();
                Assert.That((Focalise, Saisie.value, texte.resolvedStyle.fontSize), Is.EqualTo(((VisualElement)Saisie, "", 0.24f * PanneauDeRendu.Largeur)), $"arrivée {arrivee}");
                Assert.That(enCache, Is.True, $"au dernier dessin, arrivée {arrivee}");
                Assert.That(DuCurseur<float>(texte, "GetCharacterHeightFromIndex", 0), Is.EqualTo(1.05f * 0.24f * PanneauDeRendu.Largeur).Within(1f), $"arrivée {arrivee}");

                Saisie.value = "Alex";
                yield return MiseEnPage();
                Saisie.value = "";
                yield return MiseEnPage();
            }
        }

        // Ce que TextElement.DrawCaret lit, et qu'Unity ne publie pas : la hauteur du curseur, qui n'est celle de ce texte
        // que s'il est en cache au moment du dessin.
        static T DuCurseur<T>(TextElement texte, string membre, params object[] arguments)
        {
            const BindingFlags Interne = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var poignee = typeof(TextElement).GetProperty("uitkTextHandle", Interne).GetValue(texte);
            return (T)poignee.GetType().GetMethod(membre, Interne).Invoke(poignee, arguments);
        }

        // Le planificateur rend le verdict 400 ms après la frappe.
        IEnumerator Envoyer()
        {
            Saisie.value = "Alex";
            yield return new WaitForSecondsRealtime(0.6f);
            Continuer.Appuyer();
        }

        IEnumerator Echouer()
        {
            LogAssert.Expect(LogType.Error, "choix du pseudo : InvalidOperationException");
            _compte.Envoi.SetException(new System.InvalidOperationException());
            yield return MiseEnPage();
        }

        Bouton Continuer => Le("Continuer");

        Bouton Le(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();
    }
}
