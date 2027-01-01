using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Rendu.Tests;
using Arpendo.Domaine.Compte;
using NUnit.Framework;

namespace Arpendo.Client.Tests.Compte
{
    /// <summary>
    /// L'adresse du compte Google (ADR backend-11, « Décision », point 2 ; story 31), gardée à la
    /// connexion et effacée à la déconnexion et à la suppression, sur un faux relais. Elle vit dans
    /// les <c>PlayerPrefs</c> de l'éditeur le temps d'un test : chaque test finit par une
    /// déconnexion faite, qui l'efface.
    /// </summary>
    public class RelaisAvecAdresseTests
    {
        const string Adresse = "joueur@example.com";

        // NUnit garde une instance par classe de tests : chaque test reçoit son faux.
        FauxRelais faux;
        RelaisAvecAdresse relais;

        [SetUp]
        public void Connecter()
        {
            faux = new FauxRelais { Reponse = new SessionOuverte("jeton-a", 1, "compte-1", null, Adresse) };
            relais = new RelaisAvecAdresse(faux);
            Fini(relais.SeConnecter());
        }

        [TearDown]
        public void Effacer()
        {
            faux.Deconnexion = new Fait();
            Fini(relais.SeDeconnecter());
        }

        static ReponseDuRelais Fini(Task<ReponseDuRelais> appel)
        {
            Assert.That(appel.IsCompleted, Is.True);
            return appel.Result;
        }

        [Test]
        public void L_adresse_est_gardee_a_la_session_ouverte()
        {
            Assert.That(relais.Adresse, Is.EqualTo(Adresse));
            Assert.That(new RelaisAvecAdresse(faux).Adresse, Is.EqualTo(Adresse));
        }

        [Test]
        public void La_deconnexion_faite_efface_l_adresse()
        {
            faux.Reponse = new Fait();

            Fini(relais.SeDeconnecter());

            Assert.That(relais.Adresse, Is.Null);
        }

        [Test]
        public void La_suppression_faite_efface_l_adresse()
        {
            faux.Reponse = new Fait();

            Fini(relais.SupprimerCompte());

            Assert.That(relais.Adresse, Is.Null);
            Assert.That(faux.Deconnexions, Is.Zero);
        }

        // Ce qui reste de la session, l'adresse et l'état de Credential Manager quittent le téléphone (#191,
        // décisions 3 et 16). Les codes sont à LectureDeLaSuppression.SessionMorte, et à ses tests.
        [TestCase("session_inconnue", true)]
        [TestCase("session_inconnue", false)]
        [TestCase("session_remplacee", true)]
        public void Une_suppression_sur_une_session_morte_efface_l_adresse_et_deconnecte(string code, bool deconnexionFaite)
        {
            var echec = new Echec(code);
            faux.Reponse = echec;
            faux.Deconnexion = deconnexionFaite ? new Fait() : (ReponseDuRelais)new Echec("interne");

            Assert.That(Fini(relais.SupprimerCompte()), Is.SameAs(echec));
            Assert.That(relais.Adresse, Is.Null);
            Assert.That(faux.Deconnexions, Is.EqualTo(1));
        }

        [Test]
        public void Une_suppression_en_echec_garde_l_adresse_et_rend_l_echec()
        {
            var echec = new Echec("compte_banni");
            faux.Reponse = echec;

            Assert.That(Fini(relais.SupprimerCompte()), Is.SameAs(echec));
            Assert.That(relais.Adresse, Is.EqualTo(Adresse));
            Assert.That(faux.Deconnexions, Is.Zero);
        }

        [Test]
        public void Une_connexion_annulee_garde_l_adresse_precedente()
        {
            faux.Reponse = new Annule();

            Fini(relais.SeConnecter());

            Assert.That(relais.Adresse, Is.EqualTo(Adresse));
        }
    }
}
