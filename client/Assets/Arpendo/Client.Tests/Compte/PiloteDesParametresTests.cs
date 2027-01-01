using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// Les Paramètres ouverts depuis le Menu (spec UX §8 et §8.3), sur un faux relais : où mène chaque ligne, la
    /// déconnexion et la suppression du compte. L'adresse vit dans les <c>PlayerPrefs</c> de l'éditeur le temps d'un test.
    /// </summary>
    public class PiloteDesParametresTests
    {
        const string Deconnexion = "Se déconnecter de Google", Suppression = "Supprimer mon compte", Signaler = "Signaler un joueur", Annuler = "Annuler";
        const string SansEmail = "Écris à arpendo.game@gmail.com.", DeconnexionEchouee = "La déconnexion a échoué. Réessaie.", Injoignable = "Le serveur ne répond pas.";

        FauxRelais _relais;
        RelaisAvecAdresse _avecAdresse;
        Calques _calques;
        PanneauDeTest _panneau;
        PiloteDesParametres _pilote;
        List<string> _sorties;
        List<string> _annonces;
        List<ArretDuDemarrage> _arrets;
        bool _avecEmail;

        [SetUp]
        public void Ouvrir()
        {
            _relais = new FauxRelais { Reponse = new SessionOuverte("jeton", 1, "compte", "Théo", "theo@gmail.com") };
            _avecAdresse = new RelaisAvecAdresse(_relais);
            Assert.That(_avecAdresse.SeConnecter().IsCompleted, Is.True);
            _calques = new Calques();
            _panneau = new PanneauDeTest(_calques);
            (_sorties, _annonces, _arrets, _avecEmail) = (new List<string>(), new List<string>(), new List<ArretDuDemarrage>(), true);
            var configuration = new Configuration { AdresseDeConfidentialite = "https://a.example/vie-privee", AdresseDesCgu = "https://a.example/cgu", AdresseDeSuppression = "https://a.example/suppression" };
            _pilote = new PiloteDesParametres(_calques, Textes.Fr, configuration, _avecAdresse, _sorties.Add, () => _sorties.Add("réglages"), (adresse, objet) =>
            {
                _sorties.Add($"{adresse}, {objet}");
                return _avecEmail;
            }, _annonces.Add);
            _pilote.SessionQuittee += _arrets.Add;
            _pilote.Ouvrir("Théo");
        }

        [TearDown]
        public void Ranger()
        {
            _panneau.Dispose();
            (_relais.Sortie, _relais.Deconnexion) = (null, new Fait());
            _avecAdresse.SeDeconnecter();
        }

        [Test]
        public void Chaque_ligne_ouvre_sa_sortie_et_la_feuille_reste()
        {
            foreach (var ligne in new[] { "Permissions", "Confidentialité", "Conditions d'utilisation", Signaler, "Supprimer mon compte depuis le web" })
                Toucher(ligne);
            Assert.That(_sorties, Is.EqualTo(new[] { "réglages", "https://a.example/vie-privee", "https://a.example/cgu", "arpendo.game@gmail.com, Signaler un joueur", "https://a.example/suppression" }));
            Assert.That((FeuilleOuverte, _annonces.Count, _arrets.Count), Is.EqualTo((true, 0, 0)));
            Assert.That(Lus(), Does.Not.Contain(SansEmail));
        }

        [Test]
        public void Sans_application_d_e_mail_l_adresse_s_affiche_jusqu_a_la_fermeture()
        {
            _avecEmail = false;
            Toucher(Signaler);
            Toucher("Permissions");
            _relais.Deconnexion = new Echec("interne");
            Toucher(Deconnexion);
            Assert.That(Messages(), Is.EqualTo(new[] { SansEmail, DeconnexionEchouee }));
            Assert.That(_annonces, Is.EqualTo(new[] { SansEmail, DeconnexionEchouee }));

            Retour();
            Assert.That(FeuilleOuverte, Is.False);
            _pilote.Ouvrir("Théo");
            Assert.That(Messages(), Is.EqualTo(new[] { "", "" }));
        }

        // La séquence de démarrage repart dessous, sur la réponse tardive d'une requête de l'Accueil.
        [Test]
        public void La_page_dessous_partie_la_feuille_et_sa_confirmation_se_ferment([Values] bool confirmation)
        {
            if (confirmation)
                Toucher(Suppression);
            _pilote.Fermer();
            Assert.That(FeuilleOuverte, Is.False);
            Assert.That(AssistiveSupport.activeHierarchy, Is.Null);
            Assert.That(_arrets, Is.Empty);
        }

        [Test]
        public void Chaque_ouverture_relit_le_pseudo_et_l_adresse()
        {
            Assert.That(Lus().Take(3), Is.EqualTo(new[] { "Paramètres", "Théo", "theo@gmail.com" }));
            Retour();
            _relais.Reponse = new SessionOuverte("jeton", 1, "compte", "Alex", null);
            _avecAdresse.SeConnecter();
            _pilote.Ouvrir("Alex");
            Assert.That(Lus().Take(3), Is.EqualTo(new[] { "Paramètres", "Alex", "" }));
        }

        [Test]
        public void Pendant_la_deconnexion_rien_ne_repond_et_un_seul_envoi_part()
        {
            _relais.Sortie = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Deconnexion);
            Assert.That((Le(Deconnexion).EnCours, Lignes.Any(ligne => ligne.Actif)), Is.EqualTo((true, false)));
            foreach (var ligne in Lignes.ToList())
                ligne.Appuyer();
            Retour();
            Assert.That((FeuilleOuverte, _relais.Deconnexions, _sorties.Count, _calques[Calque.Modale].childCount), Is.EqualTo((true, 1, 0, 0)));

            _relais.Sortie.SetResult(new Fait());
            Assert.That(_arrets, Is.EqualTo(new[] { ArretDuDemarrage.Connexion }));
            Assert.That((FeuilleOuverte, _avecAdresse.Adresse), Is.EqualTo((false, (string)null)));

            _pilote.Ouvrir("Alex");
            Assert.That((Le(Deconnexion).EnCours, Lignes.All(ligne => ligne.Actif)), Is.EqualTo((false, true)), "un autre joueur la rouvre");
            Retour();
            Assert.That(FeuilleOuverte, Is.False);
        }

        [Test]
        public void Une_deconnexion_ratee_se_dit_sous_sa_ligne_et_se_reessaie([Values] bool exception)
        {
            _relais.Sortie = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Deconnexion);
            if (exception)
            {
                LogAssert.Expect(LogType.Error, "déconnexion : InvalidOperationException");
                _relais.Sortie.SetException(new InvalidOperationException("jeton-secret"));
            }
            else
                _relais.Sortie.SetResult(new Echec("interne"));
            Assert.That((Messages().Last(), _annonces.Single(), _arrets.Count), Is.EqualTo((DeconnexionEchouee, DeconnexionEchouee, 0)));
            Assert.That(Lignes.All(ligne => ligne.Actif && !ligne.EnCours), Is.True);

            _relais.Sortie = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Deconnexion);
            Assert.That(Messages().Last(), Is.Empty, "effacé au nouvel envoi");
            _relais.Sortie.SetResult(new Fait());
            Assert.That(_arrets.Count, Is.EqualTo(1));
        }

        [Test]
        public void La_suppression_attend_le_mot_et_Annuler_laisse_la_feuille()
        {
            Toucher(Suppression);
            Assert.That(_calques.Q<Modale>().Query<Texte>().ToList().Select(texte => texte.text).Where(texte => texte.Length > 0),
                Is.EqualTo(new[] { "Supprimer ton compte\u00A0?", "Écris <b>supprimer</b> pour confirmer", Textes.Fr["supprimerAction"], Annuler }));
            Toucher(Textes.Fr["supprimerAction"]);
            Assert.That(_relais.Suppressions, Is.Zero);

            Mot.value = "supprimer";
            Toucher(Annuler);
            Assert.That(Lus().First(), Is.EqualTo("Paramètres"));
            Toucher(Suppression);
            Assert.That((Mot.value, _relais.Suppressions), Is.EqualTo(("", 0)));
        }

        [Test]
        public void Un_compte_supprime_ferme_la_boite_et_la_feuille()
        {
            Confirmer();
            Toucher(Textes.Fr["supprimerAction"]);
            Toucher(Annuler);
            Assert.That((_relais.Suppressions, Le(Annuler).Actif, _arrets.Count), Is.EqualTo((1, false, 0)), "pendant l'envoi, rien ne répond");

            _relais.Sortie.SetResult(new Fait());
            Assert.That(_arrets, Is.EqualTo(new[] { ArretDuDemarrage.CompteSupprime }));
            Assert.That((AssistiveSupport.activeHierarchy, _avecAdresse.Adresse), Is.EqualTo(((AccessibilityHierarchy)null, (string)null)));
        }

        // Une issue de chaque forme ; la table entière est à LectureDeLaSuppressionTests.
        [TestCase("PasDeReseau", "Pas de réseau.")]
        [TestCase("ErreurServeur", Injoignable)]
        [TestCase(null, Injoignable)]
        public void Une_suppression_ratee_se_dit_dans_la_boite_qui_reste_le_mot_garde(string code, string phrase)
        {
            Confirmer();
            if (code == null)
            {
                LogAssert.Expect(LogType.Error, "suppression du compte : InvalidOperationException");
                _relais.Sortie.SetException(new InvalidOperationException("jeton-secret"));
            }
            else
                _relais.Sortie.SetResult(new Echec(code));
            Assert.That((_calques.Q<Modale>().Echec, Mot.value, _annonces.Single(), _arrets.Count), Is.EqualTo((phrase, "supprimer", phrase, 0)));
            Assert.That((Le(Textes.Fr["supprimerAction"]).Actif, Le(Annuler).Actif, _avecAdresse.Adresse), Is.EqualTo((true, true, "theo@gmail.com")));
        }

        [Test]
        public void L_objet_de_l_e_mail_est_encode()
        {
            Assert.That(SortiesDAndroid.AdresseDuCourriel("arpendo.game@gmail.com", "Signaler un joueur & co"), Is.EqualTo("mailto:arpendo.game@gmail.com?subject=Signaler%20un%20joueur%20%26%20co"));
        }

        // La suppression envoyée, sans réponse encore.
        void Confirmer()
        {
            _relais.Sortie = new TaskCompletionSource<ReponseDuRelais>();
            Toucher(Suppression);
            Mot.value = "supprimer";
            Toucher(Textes.Fr["supprimerAction"]);
        }

        // Fermée, elle reste posée le temps de sa sortie, qui demande un rendu : c'est ce qui se lit qui le dit.
        static bool FeuilleOuverte => AssistiveSupport.activeHierarchy?.rootNodes.First().label == "Paramètres";

        TextField Mot => _calques.Q<Modale>().Q<TextField>();

        IEnumerable<Bouton> Lignes => _calques.Q<VueDesParametres>().Query<Bouton>().ToList();

        IEnumerable<string> Messages() => _calques.Q<VueDesParametres>().Query<LigneDeMessage>().ToList().Select(ligne => ligne.Message);

        Bouton Le(string libelle) => _calques.Query<Bouton>().Where(bouton => bouton.Libelle == libelle).First();

        void Toucher(string libelle) => Le(libelle).Appuyer();

        void Retour()
        {
            using var retour = NavigationCancelEvent.GetPooled();
            retour.target = _calques.Q<FeuilleModale>();
            _calques.SendEvent(retour);
        }

        static IEnumerable<string> Lus() => AssistiveSupport.activeHierarchy.rootNodes.Select(noeud => noeud.label);
    }
}
