using System;
using System.Collections;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le focus du champ du code, donc le clavier, la feuille et l'heure, de l'arrivée au départ (spec UX
    /// §5 à §6).</summary>
    public class PiloteDeLAccueilTests : TestsDeRendu
    {
        // Chaque réponse attend le test, comme le réseau.
        sealed class FaussePartie : IPartieDuJoueur
        {
            public TaskCompletionSource<ReponseDeMaPartie> Lecture { get; } = new TaskCompletionSource<ReponseDeMaPartie>();

            public TaskCompletionSource<ReponseDInvitation> Code { get; private set; }

            public Task<ReponseDeMaPartie> MaPartie(bool avecReprises) => Lecture.Task;

            public Task<ReponseDInvitation> VerifierLeCode(string code) => (Code = new TaskCompletionSource<ReponseDInvitation>()).Task;

            public Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId) => throw new NotSupportedException();

            public Task<ReponseDeParticipation> Rejoindre(string code, int colorId) => throw new NotSupportedException();

            public Task<IssueAuthentifiee> DaterLAvertissement() => throw new NotSupportedException();
        }

        FaussePartie _partie;
        PiloteDeLAccueil _pilote;
        DateTimeOffset _maintenant;

        [SetUp]
        public void Arriver()
        {
            _maintenant = new DateTimeOffset(2026, 8, 13, 16, 42, 0, TimeSpan.Zero);
            _pilote = new PiloteDeLAccueil(Calques, Textes.Fr, new Configuration(), _partie = new FaussePartie(), () => _maintenant, TimeZoneInfo.Utc);
            Calques[Calque.Ecran].Add(_pilote.Ecran);
            _pilote.Arriver(avertissementLu: true);
        }

        TextField Saisie => _pilote.Ecran.Champ.Saisie;

        VisualElement Focalise => (VisualElement)Calques.panel.focusController.focusedElement;

        [UnityTest]
        public IEnumerator L_heure_de_fin_avance_avec_celle_du_telephone()
        {
            Assert.That(_pilote.Ecran.Fin, Is.EqualTo("fin demain, 16\u00A0h\u00A042"));
            _maintenant += TimeSpan.FromMinutes(1);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(_pilote.Ecran.Fin, Is.EqualTo("fin demain, 16\u00A0h\u00A043"));
        }

        [UnityTest]
        public IEnumerator Le_clavier_ne_s_ouvre_pas_a_l_arrivee_reste_pendant_la_verification_et_se_ferme_sous_la_feuille()
        {
            Assert.That(Focalise, Is.Not.SameAs(Saisie));
            Saisie.Focus();
            Saisie.value = "K7MP2Q";
            Toucher("Rejoindre");
            yield return null;
            Assert.That(Focalise, Is.SameAs(Saisie));

            // Une frappe pendant la vérification est ignorée.
            Saisie.value = "K7MP2";
            Assert.That((Saisie.value, _pilote.Ecran.Champ.Message), Is.EqualTo(("K7MP2Q", "")));

            _partie.Code.SetResult(new ReponseDInvitation(Issue(new Jeton("jeton", 1)), new[] { 3 }));
            yield return FinDeTransition();
            Assert.That(Focalise, Is.Not.SameAs(Saisie));
            Assert.That(Calques.Q<FeuilleModale>().Contains(Focalise), Is.True, "la feuille entend le retour Android");
        }

        [UnityTest]
        public IEnumerator Creer_ferme_le_clavier()
        {
            Saisie.Focus();
            Toucher("Créer une partie");
            yield return null;
            Assert.That(Focalise, Is.Not.SameAs(Saisie));
        }

        // La feuille ne finit pas de sortir par-dessus l'écran suivant.
        [UnityTest]
        public IEnumerator Au_depart_la_feuille_n_est_plus_la_et_le_champ_a_perdu_le_focus([Values] bool feuille)
        {
            var (feuilles, focalise) = (-1, true);
            _pilote.SequenceAReprendre += () => (feuilles, focalise) = (Calques[Calque.Feuille].childCount, Focalise == Saisie);
            if (feuille)
            {
                Saisie.value = "K7MP2Q";
                Toucher("Rejoindre");
                _partie.Code.SetResult(new ReponseDInvitation(Issue(new Jeton("jeton", 1)), new[] { 3 }));
                yield return FinDeTransition();
                _pilote.RevenirAuPremierPlan();
                _partie.Code.SetResult(new ReponseDInvitation(PerteDeSession));
            }
            else
            {
                Toucher("Créer une partie");
                Saisie.Focus();
                _partie.Lecture.SetResult(new ReponseDeMaPartie(PerteDeSession));
            }
            Assert.That((feuilles, focalise), Is.EqualTo((0, false)));
        }

        // Le clavier qui se ferme rend le focus à l'application : ce n'est pas un retour au premier plan.
        [Test]
        public void Le_retour_au_premier_plan_relit_les_couleurs_tant_que_l_ecran_est_affiche()
        {
            Saisie.value = "K7MP2Q";
            Toucher("Rejoindre");
            var ouverture = _partie.Code;
            ouverture.SetResult(new ReponseDInvitation(Issue(new Jeton("jeton", 1)), new[] { 3 }));
            RendreLeFocusALApplication();
            Assert.That(_partie.Code, Is.SameAs(ouverture));
            _pilote.RevenirAuPremierPlan();
            var relecture = _partie.Code;
            Assert.That(relecture, Is.Not.SameAs(ouverture));

            relecture.SetResult(new ReponseDInvitation(Issue(new Jeton("jeton", 1)), new[] { 3 }));
            Calques[Calque.Ecran].Clear();
            _pilote.RevenirAuPremierPlan();
            Assert.That(_partie.Code, Is.SameAs(relecture));
        }

        // Seul le moteur lève l'événement ; ici, sa réflexion.
        static void RendreLeFocusALApplication() =>
            ((Action<bool>)typeof(Application).GetField(nameof(Application.focusChanged), BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))?.Invoke(true);

        static IssueAuthentifiee PerteDeSession => Issue(new SessionPerdue("session_remplacee"));

        // Celle d'un succès, si le relais rend un jeton.
        static IssueAuthentifiee Issue(ReponseDuRelais relais) => EchangeAuthentifie.Echanger(new FauxRelais { Reponse = relais },
            _ => Task.FromResult(ClassificationDesEchanges.ClasserLaReponse(200, null, Encoding.UTF8.GetBytes("{}")))).Result;

        void Toucher(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).Last().Appuyer();
    }
}
