using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// L'écran Jeu, de l'entrée en partie à la session perdue, puis à son retour : la séquence de démarrage, les clients et
    /// leurs pilotes sont les vrais, composés comme par <see cref="Amorce"/>, sur un faux relais, une fausse tentative HTTP et
    /// une fausse carte.
    /// </summary>
    public class EcranJeuTests : TestsDeRendu
    {
        const string LireLaPartie = "GET /v1/partie", LireLeCompte = "GET /v1/compte", LireLeJeton = "GET /v1/map-token";
        const string Reconnecte = "Capture interrompue : reconnecte-toi.", AutreTelephone = "Ton compte est connecté sur un autre téléphone.";
        const string ServeurInjoignable = "Le serveur ne répond pas. Garde l'application ouverte, la reprise est automatique.";

        static readonly string[] Mention = { "© Mapbox", "© OpenStreetMap", "Improve this map" };

        // Ce que la carte reçoit ; elle ne montre rien.
        sealed class FausseCarte : ICarte
        {
            public AccesAuxTuiles Acces { get; private set; }

            public Texture2D Logo => Texture2D.whiteTexture;

            public void Afficher(CameraDeCarte camera, AccesAuxTuiles acces, Action vibrer) => Acces = acces;

            public void RemplacerLesTuiles(int? maCouleur, IEnumerable<EtatDeTuile> ensemble)
            {
            }

            public void ChangerLesTuiles(IEnumerable<EtatDeTuile> changements)
            {
            }

            public void CapturerLaTuile(ulong tuile)
            {
            }
        }

        readonly List<FausseCarte> _cartes = new List<FausseCarte>();
        Func<ICarte> _fabriqueDAvant;
        int _cadenceDAvant;
        Camera _oeil;
        FauxRelais _relais;
        FausseTentative _serveur;
        IPartieDuJoueur _partie;
        PiloteDuDemarrage _demarrage;
        EcranJeu _ecran;

        [SetUp]
        public void Composer()
        {
            _cadenceDAvant = Application.targetFrameRate;
            _oeil = new GameObject("Caméra", typeof(Camera)) { tag = "MainCamera" }.GetComponent<Camera>();
            _fabriqueDAvant = Cartes.Fabrique;
            _cartes.Clear();
            Cartes.Enregistrer(() =>
            {
                _cartes.Add(new FausseCarte());
                return _cartes.Last();
            });
            _relais = new FauxRelais { Reponse = new Jeton("jeton", 1) };
            _serveur = new FausseTentative { Corps = @"{""id"":""compte-1"",""pseudo"":""Alex""}" };
            _serveur.Routes[LireLeJeton] = (200, $@"{{""token"":""tk.a"",""expires_at"":""{DateTimeOffset.UtcNow.AddHours(1):o}""}}");
            Participer(colorId: 7, heures: 52);

            var reprises = new Reprises(_ => new TaskCompletionSource<bool>().Task);
            var client = new ClientHttp(_serveur, reprises, 42);
            var authentifie = new ClientAuthentifie(_relais, client, "https://api.example");
            var (compte, partie) = (new ClientDuCompte(authentifie), _partie = new ClientDeLaPartie(authentifie));
            PartieActive enCours = null;
            var sequence = SequenceDeDemarrage.DuJeu(client, "https://api.example", _relais, compte, partie, reprises, trouvee => enCours = trouvee);
            _ecran = EcranJeu.Creer(Calques, Textes.Fr, CameraDEssai.Creer(), () => { });
            _ecran.Relier(authentifie, partie, reprises);
            _demarrage = new PiloteDuDemarrage(Calques, Textes.Fr, sequence, reprises, client,
                new PiloteDeConnexion(Calques, Textes.Fr, new Configuration(), _relais, () => true), new PiloteDuPseudo(Textes.Fr, compte),
                new PiloteDeLAccueil(Calques, Textes.Fr, new Configuration(), partie));
            _demarrage.Termine += () => _ecran.Entrer(enCours);
            _ecran.SequenceAReprendre += _demarrage.Derouler;
        }

        [TearDown]
        public void Ranger()
        {
            Cartes.Enregistrer(_fabriqueDAvant);
            Object.DestroyImmediate(_ecran.gameObject);
            foreach (var personnage in Personnages)
                Object.DestroyImmediate(personnage.gameObject);
            Object.DestroyImmediate(_oeil.gameObject);
        }

        // ─── La perte ───

        [UnityTest]
        public IEnumerator Au_retour_au_premier_plan_une_session_perdue_met_le_bandeau_de_sa_cause_sur_l_ecran_qui_reste(
            [Values("session_remplacee", "session_expiree")] string raison)
        {
            yield return EntrerEnPartie();
            var avant = Lus(AssistiveSupport.activeHierarchy).ToArray();
            Assert.That(avant, Is.SupersetOf(Mention).And.Contains("Score pas encore reçu"));

            Perdre(raison);
            _ecran.RevenirAuPremierPlan();
            yield return FinDeTransition();

            Assert.That(LeBandeau(), Is.EqualTo(raison == "session_remplacee" ? AutreTelephone : Reconnecte));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EquivalentTo(avant.Concat(new[] { LeBandeau(), "Se connecter" })));
            Assert.That((Calques.panel.Pick(Centre) is SurfaceDeLaCarte, _oeil.cullingMask), Is.EqualTo((true, -1)), "la carte reste");
        }

        // Le jeton de carte et la carte restent, et aucune demande de plus ne part : elle n'aurait pas de jeton d'accès.
        [UnityTest]
        public IEnumerator Au_renouvellement_du_jeton_de_carte_la_session_perdue_se_dit_aussi()
        {
            yield return EntrerEnPartie();
            Perdre("session_expiree");

            _ecran.GetComponent<PiloteDuJetonDeCarte>().Tic(DateTimeOffset.UtcNow.AddMinutes(57));
            yield return FinDeTransition();

            Assert.That(LeBandeau(), Is.EqualTo(Reconnecte));
            Assert.That(_ecran.GetComponent<PiloteDuJetonDeCarte>().isActiveAndEnabled, Is.False);
            Assert.That(_cartes.Single().Acces.Jeton, Is.EqualTo("tk.a"));
        }

        // La perte peut venir du relais, ou du serveur seul, dont le relais ne sait encore rien.
        [UnityTest]
        public IEnumerator Un_compte_banni_mene_a_sa_modale_sans_bandeau_ni_geste([Values] bool parLeRelais)
        {
            yield return EntrerEnPartie();
            if (parLeRelais)
                Perdre("compte_banni");
            else
                _serveur.Routes[LireLaPartie] = _serveur.Routes[LireLeCompte] = (403, @"{""detail"":{""code"":""compte_banni""}}");

            _ecran.RevenirAuPremierPlan();
            yield return MiseEnPage();

            VerifierLeRetrait<EcranDeConnexion>();
            Assert.That((LeBandeau(), Calques[Calque.Modale].childCount), Is.EqualTo(((string)null, 1)));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EqualTo(new[] { "Ce compte ne peut plus accéder au jeu.", "Fermer" }));
        }

        [UnityTest]
        public IEnumerator La_session_perdue_l_emporte_sur_le_refus_de_Mapbox_qui_revient_apres_elle()
        {
            yield return EntrerEnPartie();
            _cartes.Single().Acces.Partir().Finir(429);
            yield return FinDeTransition();
            Assert.That(LeBandeau(), Is.EqualTo(ServeurInjoignable));

            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            Assert.That(LeBandeau(), Is.EqualTo(Reconnecte));

            yield return SeReconnecter();
            Assert.That(LeBandeau(), Is.EqualTo(ServeurInjoignable));
        }

        // ─── « Se connecter », et le retour ───

        [UnityTest]
        public IEnumerator Se_connecter_ne_laisse_rien_de_l_ecran_Jeu_et_mene_a_Connexion()
        {
            yield return EntrerEnPartie();
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(OnDemandRendering.renderFrameInterval, Is.EqualTo(30), "le rendu se repose, carte ouverte");
            Perdre("session_remplacee");
            _ecran.RevenirAuPremierPlan();

            Toucher("Se connecter");
            yield return FinDeTransition();

            VerifierLeRetrait<EcranDeConnexion>();
            Assert.That(LeBandeau(), Is.EqualTo(AutreTelephone));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.EquivalentTo(new[]
            {
                AutreTelephone, "Arpendo", "prends du terrain", "Se connecter avec Google",
                "En te connectant, tu acceptes les conditions d'utilisation.", "Confidentialité", "CGU",
            }));
            // Un rendu au repos figerait l'indicateur d'attente et la saisie.
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That((OnDemandRendering.renderFrameInterval, Application.targetFrameRate), Is.EqualTo((1, _cadenceDAvant)));
        }

        [UnityTest]
        public IEnumerator Deux_allers_retours_gardent_une_seule_carte_et_un_seul_jeton_et_relisent_la_partie()
        {
            yield return EntrerEnPartie();
            var avant = Lus(AssistiveSupport.activeHierarchy).Where(lu => !lu.StartsWith("Temps")).ToArray();
            var calques = Poses();

            foreach (var (colorId, heures, temps) in new[] { (3, 30, "30\u00A0h"), (10, 5, "5\u00A0h") })
            {
                Perdre("session_expiree");
                _ecran.RevenirAuPremierPlan();
                Participer(colorId, heures);
                yield return SeReconnecter();

                Assert.That(Calques.Query<Texte>().ToList().Select(texte => texte.text), Does.Contain(temps));
                Assert.That("#" + ColorUtility.ToHtmlStringRGB(Calques.Q<SurfaceHexagonale>(className: "cadre__hexagone").Fond.Value), Is.EqualTo(PaletteDesJoueurs.Hexadecimales[colorId - 1]));
                var teinte = new MaterialPropertyBlock();
                Personnages.Single().GetComponent<Renderer>().GetPropertyBlock(teinte);
                Assert.That(teinte.GetInteger("_Joueur"), Is.EqualTo(colorId));

                Assert.That(Poses(), Is.EqualTo(calques));
                Assert.That(LeBandeau(), Is.Null);
                Assert.That(Lus(AssistiveSupport.activeHierarchy).Where(lu => !lu.StartsWith("Temps")), Is.EqualTo(avant));
                Assert.That((Calques.panel.Pick(Centre) is SurfaceDeLaCarte, _oeil.cullingMask), Is.EqualTo((true, -1)));
            }

            Assert.That((_cartes.Count, DemandesDeJeton, _ecran.GetComponents<RythmeDuRendu>().Length, _ecran.GetComponents<PiloteDuJetonDeCarte>().Length),
                Is.EqualTo((1, 1, 1, 1)));
            Assert.That(_ecran.GetComponent<RythmeDuRendu>().isActiveAndEnabled, Is.True);
        }

        // Seule une page les montre (Calques) : une vue de l'écran Jeu qui en hériterait les y laisserait.
        [UnityTest]
        public IEnumerator Les_barres_du_systeme_masquees_en_partie_reviennent_avec_Connexion_et_repartent_au_retour()
        {
            yield return EntrerEnPartie();
            Assert.That(Reglages.Barres.Last().Visibles, Is.False, "en partie");

            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            Assert.That(Reglages.Barres.Last().Visibles, Is.False, "sous le bandeau de la perte");
            Toucher("Se connecter");
            Assert.That(Reglages.Barres.Last().Visibles, Is.True, "sur Connexion");

            Connecter();
            yield return MiseEnPage();
            Assert.That(Reglages.Barres.Last().Visibles, Is.False, "de retour en partie");
        }

        // Sa fermeture, commencée au départ, ne reprend pas au retour.
        [UnityTest]
        public IEnumerator Le_bandeau_de_la_session_perdue_ne_se_revoit_pas_au_retour()
        {
            yield return EntrerEnPartie();
            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            yield return FinDeTransition();

            Toucher("Se connecter");
            Connecter();

            Assert.That(LeBandeau(), Is.Null);
            yield return null;
            Assert.That(LeBandeau(), Is.Null);
        }

        [UnityTest]
        public IEnumerator Sans_partie_active_au_retour_l_Accueil_s_affiche_et_l_ecran_Jeu_revient_avec_la_partie_suivante()
        {
            yield return EntrerEnPartie();
            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            _serveur.Routes[LireLaPartie] = (200, @"{""partie"":null,""avertissement_lu"":true}");
            Toucher("Se connecter");
            Connecter();
            yield return MiseEnPage();
            VerifierLeRetrait<EcranDAccueil>();

            // Une partie créée ou rejointe relance la séquence.
            Participer(colorId: 2, heures: 5);
            _demarrage.Derouler();
            yield return MiseEnPage();
            Assert.That((Calques.panel.Pick(Centre) is SurfaceDeLaCarte, _cartes.Count, DemandesDeJeton), Is.EqualTo((true, 1, 1)));
        }

        // Le premier essai, manqué, faisait attendre 30 s le suivant.
        [UnityTest]
        public IEnumerator Une_perte_avant_le_premier_jeton_ouvre_la_carte_une_fois_au_retour_sans_attendre()
        {
            _demarrage.Derouler();
            Perdre("session_expiree");
            yield return FinDeTransition();
            Assert.That((LeBandeau(), _cartes.Count), Is.EqualTo((Reconnecte, 0)));

            yield return SeReconnecter();
            yield return MiseEnPage();

            Assert.That((LeBandeau(), _cartes.Count, DemandesDeJeton, Personnages.Length), Is.EqualTo(((string)null, 1, 1, 1)));
            Assert.That(Lus(AssistiveSupport.activeHierarchy), Is.SupersetOf(Mention));
        }

        [UnityTest]
        public IEnumerator Une_perte_constatee_plusieurs_fois_ne_relance_la_sequence_qu_une_fois()
        {
            yield return EntrerEnPartie();
            var deroules = Deroules;
            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            _ecran.RevenirAuPremierPlan();
            Assert.That(Deroules, Is.EqualTo(deroules), "elle attend le geste du joueur");
            var seConnecter = Le("Se connecter");

            seConnecter.Appuyer();
            seConnecter.Appuyer();
            _ecran.RevenirAuPremierPlan();
            foreach (var raison in new[] { "session_expiree", "compte_banni" })
            {
                Perdre(raison);
                _partie.MaPartie(avecReprises: false);
            }
            yield return MiseEnPage();

            Assert.That(Deroules, Is.EqualTo(deroules + 1));
            VerifierLeRetrait<EcranDeConnexion>();

            Connecter();
            yield return FinDeTransition();
            Assert.That(LeBandeau(), Is.Null, "une perte constatée hors de l'écran Jeu ne l'y attend pas");
        }

        // Partie avec le jeton d'accès de l'ancienne session, elle ne finit qu'après la reconnexion. Un premier 401 se rejoue
        // avec un jeton neuf : c'est le second qui dit la session perdue.
        [UnityTest]
        public IEnumerator Une_reponse_de_l_ancienne_session_ne_dit_rien_de_la_nouvelle([Values] bool duJetonDeCarte, [Values] bool compteBanni)
        {
            yield return EntrerEnPartie();
            var pilote = _ecran.GetComponent<PiloteDuJetonDeCarte>();
            var tardive = _serveur.EnRoute = new TaskCompletionSource<(int, string)>();
            if (duJetonDeCarte)
                pilote.Tic(DateTimeOffset.UtcNow.AddMinutes(57));
            else
                _ecran.RevenirAuPremierPlan();
            if (!compteBanni)
            {
                var premiere = tardive;
                tardive = _serveur.EnRoute = new TaskCompletionSource<(int, string)>();
                premiere.SetResult((401, "{}"));
            }
            Assert.That(_serveur.EnRoute, Is.Null, "la requête est partie");

            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            yield return SeReconnecter();
            var deroules = Deroules;
            tardive.SetResult(compteBanni ? (403, @"{""detail"":{""code"":""compte_banni""}}") : (401, @"{""detail"":{""code"":""session_remplacee""}}"));
            yield return FinDeTransition();

            Assert.That((LeBandeau(), Deroules, pilote.isActiveAndEnabled), Is.EqualTo(((string)null, deroules, true)));
        }

        // L'heure du téléphone, corrigée hors de l'application, déplace le terme de la partie, ramené à cette heure.
        [UnityTest]
        public IEnumerator Au_retour_au_premier_plan_le_terme_relu_remplace_l_ancien()
        {
            yield return EntrerEnPartie();
            Participer(colorId: 7, heures: 5);

            _ecran.RevenirAuPremierPlan();
            yield return MiseEnPage();

            Assert.That(Calques.Query<Texte>().ToList().Select(texte => texte.text), Does.Contain("5\u00A0h"));
        }

        [UnityTest]
        public IEnumerator Une_partie_relue_pour_l_ancienne_session_ne_remplace_pas_celle_de_la_nouvelle()
        {
            yield return EntrerEnPartie();
            var tardive = _serveur.EnRoute = new TaskCompletionSource<(int, string)>();
            _ecran.RevenirAuPremierPlan();
            var ancienne = _serveur.Routes[LireLaPartie];
            Perdre("session_expiree");
            _ecran.RevenirAuPremierPlan();
            Participer(colorId: 3, heures: 5);
            yield return SeReconnecter();

            tardive.SetResult(ancienne);
            yield return MiseEnPage();

            Assert.That(Calques.Query<Texte>().ToList().Select(texte => texte.text), Does.Contain("5\u00A0h"));
        }

        // ─── Le banc ───

        IEnumerator EntrerEnPartie()
        {
            _demarrage.Derouler();
            yield return MiseEnPage();
            yield return MiseEnPage();
            Assert.That(_cartes, Has.Count.EqualTo(1));
        }

        void Participer(int colorId, int heures) => _serveur.Routes[LireLaPartie] = (200,
            $@"{{""partie"":{{""id"":""partie-1"",""code"":""K7MP2Q"",""ends_at"":""{DateTimeOffset.UtcNow.AddHours(heures + 0.5):o}"",""steal_cooldown_seconds"":300,""color_id"":{colorId},""pattern_id"":""plein""}},""avertissement_lu"":true}}");

        void Perdre(string raison) => _relais.Reponse = new SessionPerdue(raison);

        IEnumerator SeReconnecter()
        {
            Toucher("Se connecter");
            yield return MiseEnPage();
            VerifierLeRetrait<EcranDeConnexion>();
            Connecter();
            yield return FinDeTransition();
        }

        void Connecter()
        {
            _relais.Reponse = new Jeton("jeton", 1);
            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            _relais.Connexion.SetResult(new SessionOuverte("jeton", 1, "compte-1", "Alex", null));
            Toucher("Se connecter avec Google");
        }

        // Rien de l'écran Jeu, ni de sa carte, sous l'écran du démarrage.
        void VerifierLeRetrait<TEcran>()
        {
            Assert.That(Calques[Calque.Ecran].Children().Single(), Is.InstanceOf<TEcran>());
            Assert.That(new[] { Calque.Cadre, Calque.Controles, Calque.Attribution }.Select(calque => Calques[calque].childCount), Is.All.Zero);
            Assert.That(Calques[Calque.Bandeau].childCount, Is.EqualTo(1), "celui du démarrage");
            Assert.That((_oeil.cullingMask, _ecran.gameObject.activeSelf), Is.EqualTo((0, false)));
        }

        string Poses() => string.Join(", ", ((Calque[])Enum.GetValues(typeof(Calque))).SelectMany(calque => Calques[calque].Children()).Select(vue => vue.GetType().Name));

        // Le texte du seul bandeau posé, ou null s'il n'est pas affiché.
        string LeBandeau() => Calques.Query(className: "bandeau").ToList().Where(bandeau => bandeau.style.display == DisplayStyle.Flex)
            .Select(bandeau => bandeau.Q<Texte>(className: "bandeau__message").text).SingleOrDefault();

        int DemandesDeJeton => _serveur.Requetes.Count(requete => requete.Url.EndsWith("/v1/map-token"));

        int Deroules => _serveur.Requetes.Count(requete => requete.Url.EndsWith("/version"));

        static Personnage[] Personnages => Object.FindObjectsByType<Personnage>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        Bouton Le(string libelle) => Calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        void Toucher(string libelle) => Le(libelle).Appuyer();
    }
}
