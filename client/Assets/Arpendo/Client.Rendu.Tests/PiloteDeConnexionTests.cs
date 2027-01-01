using System.Collections;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>Le réseau, relu tant que l'écran Connexion est affiché (spec UX §4, « Hors ligne »).</summary>
    public class PiloteDeConnexionTests : TestsDeRendu
    {
        FauxRelais _relais;
        PiloteDeConnexion _pilote;
        bool _present;
        int _lectures;

        [SetUp]
        public void Poser()
        {
            _present = true;
            _relais = new FauxRelais();
            _pilote = new PiloteDeConnexion(Calques, Textes.Fr, new Configuration(), _relais, () =>
            {
                _lectures++;
                return _present;
            });
            Calques[Calque.Ecran].Add(_pilote.Ecran);
        }

        Bouton Connexion => _pilote.Ecran.Q<Bouton>(className: "bouton--google");

        string Message => _pilote.Ecran.Q(className: "ecran-de-marque__message").Q<Texte>().text;

        [UnityTest]
        public IEnumerator Le_reseau_se_relit_chaque_seconde_tant_que_l_ecran_est_affiche_et_son_absence_tait_la_session_perdue()
        {
            _pilote.Arriver(ArretDuDemarrage.ApresUnePerte(CauseDePerte.AutreTelephone));
            Assert.That(Connexion.Actif, Is.True);
            Assert.That(_pilote.Conditions.Keys, Is.EquivalentTo(new[] { ConditionDuBandeau.SessionPerdueAuDemarrage }));

            yield return Basculer(present: false);
            Assert.That(Connexion.Actif, Is.False);
            Assert.That(_pilote.Conditions.Keys, Is.EquivalentTo(new[] { ConditionDuBandeau.PasDeReseau }));

            yield return Basculer(present: true);
            Assert.That(Connexion.Actif, Is.True);
            Assert.That(_pilote.Conditions.Keys, Is.EquivalentTo(new[] { ConditionDuBandeau.SessionPerdueAuDemarrage }));

            _pilote.Ecran.RemoveFromHierarchy();
            _lectures = 0;
            yield return Basculer(present: false);
            Assert.That(_lectures, Is.Zero);
        }

        // Le bandeau « Pas de réseau » dit la cause : un message en dirait une autre.
        [UnityTest]
        public IEnumerator Hors_ligne_aucun_message_ne_reste_ni_ne_parait_ni_ne_revient_avec_le_reseau()
        {
            _relais.Reponse = new Echec("ErreurServeur");
            _pilote.Arriver(ArretDuDemarrage.Connexion);
            Connexion.Appuyer();
            Assert.That(Message, Is.EqualTo("Le serveur ne répond pas."));

            yield return Basculer(present: false);
            Assert.That(Message, Is.Empty);
            yield return Basculer(present: true);
            Assert.That(Message, Is.Empty);

            _relais.Connexion = new TaskCompletionSource<ReponseDuRelais>();
            Connexion.Appuyer();
            yield return Basculer(present: false);
            Assert.That(Connexion.EnCours, Is.True);
            _relais.Connexion.SetResult(new Echec("ErreurServeur"));
            Assert.That((Connexion.EnCours, Message), Is.EqualTo((false, "")));
            yield return Basculer(present: true);
            Assert.That(Message, Is.Empty);
        }

        // Ce n'est pas un échec de connexion : le bandeau dit le réseau sans le contredire (issue #191, décision 7).
        [UnityTest]
        public IEnumerator L_annonce_du_compte_supprime_reste_quand_le_reseau_change_et_part_au_geste()
        {
            _present = false;
            _pilote.Arriver(ArretDuDemarrage.CompteSupprime);
            Assert.That((Accroche, Message), Is.EqualTo(("Ton compte a été supprimé.", "")));
            yield return Basculer(present: true);
            Assert.That(Accroche, Is.EqualTo("Ton compte a été supprimé."));
            yield return Basculer(present: false);
            Assert.That(Accroche, Is.EqualTo("Ton compte a été supprimé."));
            yield return Basculer(present: true);

            _relais.Reponse = new Annule();
            Connexion.Appuyer();
            Assert.That(Accroche, Is.EqualTo("prends du terrain"));
        }

        string Accroche => _pilote.Ecran.Q(className: "ecran-de-marque__defilement").Q<Texte>().text;

        IEnumerator Basculer(bool present)
        {
            _present = present;
            yield return Attendre(1.2f);
        }
    }
}
