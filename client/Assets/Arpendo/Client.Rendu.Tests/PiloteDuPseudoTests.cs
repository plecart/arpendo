using System.Collections;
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
    /// <summary>Le focus du champ du pseudo, donc le clavier, de l'arrivée au départ (spec UX §4.1).</summary>
    public class PiloteDuPseudoTests : TestsDeRendu
    {
        // Tout pseudo est disponible ; le compte lu et l'envoi attendent le test, comme le réseau : leur
        // réponse n'arrive jamais pendant l'appui qui les demande.
        sealed class FauxCompte : ICompteDuJoueur
        {
            public TaskCompletionSource<ReponseDuCompte> Lecture { get; } = new TaskCompletionSource<ReponseDuCompte>();

            public TaskCompletionSource<IssueAuthentifiee> Envoi { get; } = new TaskCompletionSource<IssueAuthentifiee>();

            public Task<ReponseDuCompte> MonCompte() => Lecture.Task;

            public Task<ReponseDeDisponibilite> Disponibilite(string pseudo) => Task.FromResult(new ReponseDeDisponibilite(null, disponible: true));

            public Task<IssueAuthentifiee> ChoisirLePseudo(string pseudo) => Envoi.Task;
        }

        FauxCompte _compte;
        PiloteDuPseudo _pilote;

        [SetUp]
        public void Arriver()
        {
            _pilote = new PiloteDuPseudo(Calques, Textes.Fr, _compte = new FauxCompte(), () => true);
            _pilote.SequenceAReprendre += _pilote.Ecran.RemoveFromHierarchy;
            Calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver();
        }

        TextField Saisie => _pilote.Ecran.Champ.Saisie;

        VisualElement Focalise => (VisualElement)Calques.panel.focusController.focusedElement;

        [UnityTest]
        public IEnumerator Le_champ_a_le_focus_a_l_arrivee_et_le_reprend_apres_modifier_curseur_en_fin()
        {
            Assert.That(Focalise, Is.SameAs(Saisie));

            yield return Confirmer();
            Assert.That(Focalise, Is.InstanceOf<Modale>());
            Toucher("Modifier");
            yield return FinDeTransition();
            Assert.That((Focalise, Saisie.cursorIndex, Saisie.selectIndex), Is.EqualTo(((VisualElement)Saisie, 4, 4)));
        }

        [UnityTest]
        public IEnumerator Un_echec_rend_le_focus_au_champ_et_la_fin_le_lui_retire()
        {
            yield return Confirmer();
            Toucher("Garder ce pseudo");
            Assert.That(Calques.Q<Modale>().EnCours, Is.True);
            _compte.Envoi.SetException(new System.InvalidOperationException());
            LogAssert.Expect(LogType.Error, "choix du pseudo : InvalidOperationException");
            yield return FinDeTransition();
            Assert.That(Focalise, Is.SameAs(Saisie), "un envoi en échec rend la main au champ");

            // Le compte relu a son pseudo : la séquence reprend, et le champ, focalisé, doit apprendre qu'il
            // perd le focus pour que son clavier se ferme.
            var focusPerdus = 0;
            Saisie.RegisterCallback<FocusOutEvent>(_ => focusPerdus++);
            Toucher("Réessayer");
            _compte.Lecture.SetResult(new ReponseDuCompte(null, "compte-1", "Alex"));
            yield return FinDeTransition();
            Assert.That((_pilote.Ecran.panel, focusPerdus), Is.EqualTo(((IPanel)null, 1)));

            Calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver();
            Assert.That((Focalise, Saisie.value), Is.EqualTo(((VisualElement)Saisie, "")));
        }

        // Le planificateur rend le verdict 400 ms après la frappe.
        IEnumerator Confirmer()
        {
            Saisie.value = "Alex";
            yield return new WaitForSecondsRealtime(0.6f);
            Toucher("Continuer");
        }

        void Toucher(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).Last().Appuyer();
    }
}
