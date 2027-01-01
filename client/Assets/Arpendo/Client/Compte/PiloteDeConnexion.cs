using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Mène l'écran Connexion (spec UX §4) : le geste du joueur, l'issue que le relais lui rend, et le
    /// réseau tant que l'écran est affiché. Le poser dans son calque est à qui le tient
    /// (<see cref="PiloteDuDemarrage"/>).
    /// </summary>
    public sealed class PiloteDeConnexion
    {
        const int LectureDuReseauMs = 1000;

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly IRelaisDeSession _relais;
        readonly Func<bool> _reseauPresent;
        readonly Modale _compteBanni;
        bool _enCours;
        bool _horsLigne;
        bool _echecDeReseau;
        string _sessionPerdue;
        string _annonce;

        /// <param name="calques">La pile où s'ouvre la modale du compte banni.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="configuration">La configuration de la build : les adresses des deux liens.</param>
        /// <param name="relais">Le relais de la session.</param>
        /// <param name="reseauPresent">Vrai si le téléphone a un réseau ; par défaut,
        /// <see cref="TransportUnity.ReseauPresent"/>.</param>
        public PiloteDeConnexion(Calques calques, IReadOnlyDictionary<string, string> textes, Configuration configuration, IRelaisDeSession relais, Func<bool> reseauPresent = null)
        {
            (_calques, _textes, _relais) = (calques, textes, relais);
            _reseauPresent = reseauPresent ?? (() => TransportUnity.ReseauPresent);
            Ecran = new EcranDeConnexion(textes, configuration.AdresseDeConfidentialite, configuration.AdresseDesCgu);
            Ecran.ConnexionDemandee += SeConnecter;
            // Unity ne signale pas un réseau qui change. Hors d'un panneau, l'écran ne le relit pas.
            Ecran.schedule.Execute(LireLeReseau).Every(LectureDuReseauMs);
            var fermer = Bouton.DAction(textes["compteBanniActionFermer"]);
            _compteBanni = new Modale(null, textes["compteBanniMessage"], fermer);
            fermer.clicked += _compteBanni.Fermer;
        }

        /// <summary>La session est ouverte.</summary>
        public event Action SessionOuverte;

        /// <summary>Le serveur refuse cette version.</summary>
        public event Action MiseAJourRequise;

        /// <summary><see cref="Conditions"/> a pu changer.</summary>
        public event Action ConditionsChangees;

        /// <summary>L'écran.</summary>
        public EcranDeConnexion Ecran { get; }

        /// <summary>
        /// La condition vraie du bandeau et son texte, ou rien (spec UX §2.4). Le réseau absent tait la
        /// session perdue, qui revient avec lui : elle est plus prioritaire et cacherait pourquoi le
        /// bouton est désactivé.
        /// </summary>
        public IReadOnlyDictionary<ConditionDuBandeau, string> Conditions
        {
            get
            {
                var conditions = new Dictionary<ConditionDuBandeau, string>();
                if (_horsLigne || _echecDeReseau)
                    conditions.Add(ConditionDuBandeau.PasDeReseau, _textes["bandeauPasDeReseau"]);
                else if (_sessionPerdue != null)
                    conditions.Add(ConditionDuBandeau.SessionPerdueAuDemarrage, _textes[_sessionPerdue]);
                return conditions;
            }
        }

        /// <summary>Remet l'écran à l'état où le mène l'arrêt de la séquence de démarrage.</summary>
        /// <param name="arret">Un arrêt sur <see cref="EcranDeDemarrage.Connexion"/>.</param>
        public void Arriver(ArretDuDemarrage arret)
        {
            _horsLigne = !_reseauPresent();
            Changer(sessionPerdue: arret.BandeauDeSessionPerdue, annonce: arret.MessageDeConnexion);
            if (arret.ModaleDuCompteBanni)
                _compteBanni.Ouvrir(_calques);
        }

        // Le bouton est désactivé tant que la connexion est en cours : il n'y en a qu'une à la fois.
        async void SeConnecter()
        {
            Changer(enCours: true);
            var issue = await Issue();
            Changer(
                echecDeReseau: issue == IssueDeConnexion.PasDeReseau,
                message: issue switch
                {
                    IssueDeConnexion.ServeurInjoignable => _textes["attenteServeurInjoignable"],
                    IssueDeConnexion.Echec => _textes["connexionEchec"],
                    _ => null,
                });
            switch (issue)
            {
                case IssueDeConnexion.Ouverte:
                    SessionOuverte?.Invoke();
                    break;
                case IssueDeConnexion.CompteBanni:
                    _compteBanni.Ouvrir(_calques);
                    break;
                case IssueDeConnexion.MiseAJourRequise:
                    MiseAJourRequise?.Invoke();
                    break;
            }
        }

        async Task<IssueDeConnexion> Issue()
        {
            try
            {
                return LectureDeLaConnexion.Lire(await _relais.SeConnecter());
            }
            catch (Exception exception)
            {
                Journal.Consigner("connexion", exception);
                return IssueDeConnexion.Echec;
            }
        }

        void LireLeReseau()
        {
            var horsLigne = !_reseauPresent();
            if (horsLigne == _horsLigne)
                return;
            _horsLigne = horsLigne;
            Changer(_enCours, sessionPerdue: _sessionPerdue, annonce: _annonce);
        }

        // Ce que le geste ou l'arrêt précédent a laissé s'efface, sauf ce qui est nommé. Hors ligne, aucun
        // avertissement : le bandeau dit la cause. L'annonce, qui n'est pas un échec, reste.
        void Changer(bool enCours = false, bool echecDeReseau = false, string message = null, string sessionPerdue = null, string annonce = null)
        {
            (_enCours, _echecDeReseau, _sessionPerdue, _annonce) = (enCours, echecDeReseau, sessionPerdue, annonce);
            Ecran.Afficher(_enCours, _horsLigne, _horsLigne ? null : message, _annonce == null ? null : _textes[_annonce]);
            ConditionsChangees?.Invoke();
        }
    }
}
