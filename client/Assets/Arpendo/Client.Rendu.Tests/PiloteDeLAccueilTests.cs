using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Les pages du parcours, le focus, donc le clavier et le retour Android, la barre d'état et l'heure, de
    /// l'arrivée au départ (spec UX §5 à §6).</summary>
    public class PiloteDeLAccueilTests : TestsDeRendu
    {
        // Chaque réponse attend le test, comme le réseau.
        sealed class FaussePartie : IPartieDuJoueur
        {
            /// <summary>Ce qui est parti.</summary>
            public int Appels { get; private set; }

            public TaskCompletionSource<ReponseDeMaPartie> Lecture { get; private set; }

            public TaskCompletionSource<ReponseDInvitation> Code { get; private set; }

            public TaskCompletionSource<ReponseDeParticipation> Entree { get; private set; }

            public Task<ReponseDeMaPartie> MaPartie(bool avecReprises) => Partir(Lecture = new TaskCompletionSource<ReponseDeMaPartie>());

            public Task<ReponseDInvitation> VerifierLeCode(string code) => Partir(Code = new TaskCompletionSource<ReponseDInvitation>());

            public Task<ReponseDeParticipation> Creer(DureeDePartie duree, int colorId) => throw new NotSupportedException();

            public Task<ReponseDeParticipation> Rejoindre(string code, int colorId) => Partir(Entree = new TaskCompletionSource<ReponseDeParticipation>());

            public Task<IssueAuthentifiee> DaterLAvertissement() => Task.FromResult(Succes);

            Task<T> Partir<T>(TaskCompletionSource<T> appel)
            {
                Appels++;
                return appel.Task;
            }
        }

        FaussePartie _partie;
        PiloteDeLAccueil _pilote;
        DateTimeOffset _maintenant;

        [SetUp]
        public void Arriver()
        {
            _maintenant = new DateTimeOffset(2026, 8, 13, 16, 42, 0, TimeSpan.Zero);
            _pilote = new PiloteDeLAccueil(Calques, Textes.Fr, new Configuration(), _partie = new FaussePartie(), () => _maintenant, TimeZoneInfo.Utc);
            _pilote.Arriver(avertissementLu: false, "Alex");
        }

        TextField Saisie => _pilote.Ecran.Champ.Saisie;

        VisualElement Focalise => (VisualElement)Calques.panel.focusController.focusedElement;

        [UnityTest]
        public IEnumerator L_heure_de_fin_avance_avec_celle_du_telephone()
        {
            Assert.That(_pilote.Ecran.Fin, Is.EqualTo("fin demain, 16\u00A0h\u00A042"));
            _maintenant += TimeSpan.FromMinutes(1);
            yield return Attendre(1.2f);
            Assert.That(_pilote.Ecran.Fin, Is.EqualTo("fin demain, 16\u00A0h\u00A043"));
        }

        [UnityTest]
        public IEnumerator Le_clavier_ne_s_ouvre_pas_a_l_arrivee_reste_pendant_la_verification_et_se_ferme_sur_les_couleurs()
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

            _partie.Code.SetResult(Couleurs);
            yield return null;
            Assert.That(Page, Is.InstanceOf<EcranDeLaCouleur>());
            Assert.That(Focalise, Is.SameAs(Page));
        }

        // Sans le focus, elle n'entendrait pas le retour Android. Un bouton touché le prend, puis le perd en se désactivant.
        [UnityTest]
        public IEnumerator Chaque_page_a_le_focus_et_le_retour_Android_mene_a_la_precedente_sauf_pendant_l_entree()
        {
            Aller(PageDEntree.LeveLaTete);
            yield return null;
            Assert.That(Focalise, Is.SameAs(Calques.Q<EcranLeveLaTete>()));
            Toucher("Jouer");
            yield return null;
            Assert.That(Focalise, Is.SameAs(Calques.Q<EcranLeveLaTete>()));
            Retour();
            Assert.That(Page, Is.InstanceOf<EcranLeveLaTete>(), "la partie est peut-être en train de naître");

            _partie.Entree.SetResult(new ReponseDeParticipation(Issue(new JetonIndisponible(IssueDEchange.ErreurServeur))));
            _partie.Lecture.SetResult(new ReponseDeMaPartie(Succes, null, avertissementLu: true));
            Retour();
            yield return null;
            Assert.That(Focalise, Is.SameAs(Calques.Q<EcranDeLaCouleur>()));
            Retour();
            Assert.That(Page, Is.SameAs(_pilote.Ecran));
        }

        // La page des couleurs arriverait sous la feuille (issue #191, décision 11).
        [UnityTest]
        public IEnumerator Un_doigt_pose_sur_une_fleche_ne_l_appuie_plus_une_fois_les_Parametres_ouverts()
        {
            var ouvertures = 0;
            var feuille = new FeuilleModale("Paramètres", new VisualElement(), _ => { });
            _pilote.ParametresDemandes += _ =>
            {
                ouvertures++;
                feuille.Ouvrir(Calques);
            };
            yield return Montrer(Tailles[2]);
            yield return SurditePassee();
            var fleche = _pilote.Ecran.Query<Bouton>().Where(bouton => bouton.Libelle == "Créer la partie").First().worldBound.center;
            Doigt.Poser(Calques.panel, fleche);
            Toucher("Paramètres");
            yield return null;
            Doigt.Lever(Calques.panel, fleche);
            Assert.That((ouvertures, _partie.Appels), Is.EqualTo((1, 0)));

            feuille.Fermer();
            yield return FinDeTransition();
            Doigt.Toucher(Calques.panel, fleche);
            Assert.That(_partie.Appels, Is.EqualTo(1), "elle répond ensuite");
        }

        [UnityTest]
        public IEnumerator Creer_ferme_le_clavier()
        {
            Saisie.Focus();
            Toucher("Créer la partie");
            yield return null;
            Assert.That(Focalise, Is.Not.SameAs(Saisie));
        }

        [Test]
        public void Au_depart_le_champ_a_perdu_le_focus()
        {
            var focalise = true;
            _pilote.SequenceAReprendre += () => focalise = Focalise == Saisie;
            Toucher("Créer la partie");
            Saisie.Focus();
            _partie.Lecture.SetResult(new ReponseDeMaPartie(Issue(new SessionPerdue("session_remplacee"))));
            Assert.That(focalise, Is.False);
        }

        // Chaque bouton actif qui en remplace un autre à la même place : l'écran d'avant, le geste qui les échange, et le
        // nouveau, où tomberait le second appui d'un double appui parti sur l'ancien.
        static readonly Dictionary<string, (Action<PiloteDeLAccueilTests> Avant, Action<PiloteDeLAccueilTests> Remplacer, Func<PiloteDeLAccueilTests, VisualElement> Bouton)> Remplacements =
            new Dictionary<string, (Action<PiloteDeLAccueilTests>, Action<PiloteDeLAccueilTests>, Func<PiloteDeLAccueilTests, VisualElement>)>
            {
                ["« Suivant », puis « Jouer »"] = (test => test.Aller(PageDEntree.Couleur), test => test.Toucher("Suivant"), test => test.Le("Jouer")),
                ["une flèche de l'Accueil, puis une couleur"] = (test => { }, test => test.Aller(PageDEntree.Couleur), test => test.Pastille(5)),
                ["« Jouer », puis une couleur : la mienne est prise"] = (test => test.Aller(PageDEntree.LeveLaTete), test =>
                {
                    test.EntrerSurLeveLaTete(Refus("couleur_prise"));
                    test._partie.Code.SetResult(Couleurs);
                }, test => test.Pastille(5)),
                ["« Jouer », puis « Créer la partie » : la partie est complète"] =
                    (test => test.Aller(PageDEntree.LeveLaTete), test => test.EntrerSurLeveLaTete(Refus("partie_complete")), test => test.Le("Créer la partie")),
                ["« Jouer », le retour, puis « Jouer » des couleurs"] = (test => test.Aller(PageDEntree.LeveLaTete), test =>
                {
                    test.EntrerSurLeveLaTete(Issue(new JetonIndisponible(IssueDEchange.ErreurServeur)));
                    test._partie.Lecture.SetResult(new ReponseDeMaPartie(Succes, null, avertissementLu: true));
                    test.Retour();
                    test._partie.Code.SetResult(Couleurs);
                }, test => test.Le("Jouer")),
                ["une couleur, puis « Réessayer »"] = (test => test.Aller(PageDEntree.Couleur), test => test.EchouerLaLecture(), test => test.Le("Réessayer")),
                ["« Réessayer », puis une couleur"] = (test =>
                {
                    test.Aller(PageDEntree.Couleur);
                    test.EchouerLaLecture();
                }, test =>
                {
                    test.Toucher("Réessayer");
                    test._partie.Code.SetResult(Couleurs);
                }, test => test.Pastille(5)),
            };

        static IEnumerable<string> NomsDesRemplacements => Remplacements.Keys;

        [UnityTest]
        public IEnumerator Le_second_appui_d_un_double_appui_ne_prend_pas_le_bouton_qui_vient_de_paraitre([ValueSource(nameof(NomsDesRemplacements))] string remplacement)
        {
            var (avant, remplacer, bouton) = Remplacements[remplacement];
            avant(this);
            yield return SurditePassee();
            remplacer(this);
            yield return null;
            var place = bouton(this).worldBound.center;
            Assert.That(Calques.panel.Pick(place), Is.SameAs(bouton(this)));
            Assert.That(bouton(this).enabledSelf, Is.True, "il n'a pas l'air éteint");
            (int, int?) Etat() => (_partie.Appels, Calques.Q<MorceauDeCarte>()?.ColorId);
            var etat = Etat();
            Doigt.Toucher(Calques.panel, place);
            yield return new WaitForSecondsRealtime(0.3f);
            Doigt.Toucher(Calques.panel, place);
            Assert.That(Etat(), Is.EqualTo(etat));

            yield return new WaitForSecondsRealtime(0.3f);
            Doigt.Toucher(Calques.panel, place);
            Assert.That(Etat(), Is.Not.EqualTo(etat), "500 ms plus tard, il répond");
        }

        [UnityTest]
        public IEnumerator Un_doigt_pose_avant_Leve_la_tete_n_y_joue_pas_et_le_lecteur_d_ecran_n_attend_pas()
        {
            Aller(PageDEntree.LeveLaTete);
            yield return null;
            var place = Le("Jouer").worldBound.center;
            Retour();
            _partie.Code.SetResult(Couleurs);
            yield return null;
            var appels = _partie.Appels;
            Doigt.Poser(Calques.panel, place);
            Toucher("Suivant");
            yield return SurditePassee();
            Doigt.Lever(Calques.panel, place);
            Assert.That((Page is EcranLeveLaTete, _partie.Appels), Is.EqualTo((true, appels)));

            Retour();
            _partie.Code.SetResult(Couleurs);
            Toucher("Suivant");
            Toucher("Jouer");
            Assert.That(_partie.Appels, Is.EqualTo(appels + 2), "la relecture, puis l'entrée");
        }

        // Sur les pages du parcours, le geste réel ; page par page, BarresDuSystemeTests.
        [Test]
        public void Chaque_barre_reprend_la_teinte_de_la_page_qui_suit_leve_la_tete([Values("retour", "entrée", "couleur prise", "refus")] string sortie, [Values] bool sombre)
        {
            Reglages.ModeSombre = sombre;
            Aller(PageDEntree.LeveLaTete);
            if (sortie == "retour")
                Retour();
            else
                Toucher("Jouer");
            if (sortie == "entrée")
                _partie.Entree.SetResult(new ReponseDeParticipation(Succes, new PartieActive("partie-1", "K7MP2Q", _maintenant, 300, 4, "plein")));
            else if (sortie != "retour")
                _partie.Entree.SetResult(new ReponseDeParticipation(Refus(sortie == "refus" ? "partie_complete" : "couleur_prise")));
            Assert.That((Page is EcranLeveLaTete, Reglages.Barres.Last()), Is.EqualTo((false, (true, false, !sombre))), "une page sur le signe : le haut vert, le bas pâle de jour");
        }

        // Le clavier qui se ferme rend le focus à l'application : ce n'est pas un retour au premier plan.
        [Test]
        public void Le_retour_au_premier_plan_relit_les_couleurs_tant_que_l_ecran_est_affiche()
        {
            Saisie.value = "K7MP2Q";
            Toucher("Rejoindre");
            var ouverture = _partie.Code;
            ouverture.SetResult(Couleurs);
            RendreLeFocusALApplication();
            Assert.That(_partie.Code, Is.SameAs(ouverture));
            _pilote.RevenirAuPremierPlan();
            var relecture = _partie.Code;
            Assert.That(relecture, Is.Not.SameAs(ouverture));

            relecture.SetResult(Couleurs);
            Calques[Calque.Ecran].Clear();
            _pilote.RevenirAuPremierPlan();
            Assert.That(_partie.Code, Is.SameAs(relecture));
        }

        static IssueAuthentifiee Succes => Issue(new Jeton("jeton", 1));

        static ReponseDInvitation Couleurs => new ReponseDInvitation(Succes, new[] { 3 });

        VisualElement Page => Calques[Calque.Ecran].Children().Single();

        // De l'Accueil à cette page, d'une partie à rejoindre, la couleur 4 choisie.
        void Aller(PageDEntree page)
        {
            if (page == PageDEntree.Accueil)
                return;
            Saisie.value = "K7MP2Q";
            Toucher("Rejoindre");
            _partie.Code.SetResult(Couleurs);
            Envoyer(NavigationSubmitEvent.GetPooled(), Pastille(4));
            if (page == PageDEntree.LeveLaTete)
                Toucher("Suivant");
        }

        void EntrerSurLeveLaTete(IssueAuthentifiee issue)
        {
            Toucher("Jouer");
            _partie.Entree.SetResult(new ReponseDeParticipation(issue));
        }

        // Au retour au premier plan, sur la page des couleurs.
        void EchouerLaLecture()
        {
            _pilote.RevenirAuPremierPlan();
            _partie.Code.SetResult(new ReponseDInvitation(Issue(new JetonIndisponible(IssueDEchange.ErreurServeur))));
        }

        void Retour() => Envoyer(NavigationCancelEvent.GetPooled(), Focalise ?? Calques);

        static void Envoyer(EventBase evenement, VisualElement cible)
        {
            using (evenement)
            {
                evenement.target = cible;
                cible.SendEvent(evenement);
            }
        }

        // Celle d'un succès, si le relais rend un jeton.
        static IssueAuthentifiee Issue(ReponseDuRelais relais, int statut = 200, string corps = "{}") => EchangeAuthentifie.Echanger(new FauxRelais { Reponse = relais },
            _ => Task.FromResult(ClassificationDesEchanges.ClasserLaReponse(statut, null, Encoding.UTF8.GetBytes(corps)))).Result;

        static IssueAuthentifiee Refus(string code) => Issue(new Jeton("jeton", 1), 409, @"{""detail"":{""code"":""" + code + @"""}}");

        Bouton Le(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).Last();

        VisualElement Pastille(int colorId) => Calques.Query(className: "pastille").AtIndex(colorId - 1);

        // Comme le lecteur d'écran : sans doigt.
        void Toucher(string libelle) => Le(libelle).Appuyer();
    }
}
