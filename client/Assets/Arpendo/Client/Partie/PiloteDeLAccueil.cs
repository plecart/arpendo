using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Mène l'Accueil et sa feuille (spec UX §5 à §6) : il donne à <see cref="EntreeEnPartie"/> les gestes et
    /// le retour au premier plan, et affiche ses sorties. Poser l'écran dans son calque est à qui le tient
    /// (<see cref="PiloteDuDemarrage"/>).
    /// </summary>
    public sealed class PiloteDeLAccueil
    {
        const int SecondeMs = 1000;

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly string _adresseDesCgu;
        readonly IPartieDuJoueur _partie;
        readonly Func<DateTimeOffset> _maintenant;
        readonly TimeZoneInfo _fuseau;
        readonly Action<string> _annoncer;
        EntreeEnPartie _entree;
        FeuilleDuParcours _feuille;
        string[] _echecsAffiches;

        /// <param name="calques">La pile où s'ouvre la feuille.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="configuration">La configuration de la build : l'adresse des CGU.</param>
        /// <param name="partie">La partie du joueur.</param>
        /// <param name="maintenant">L'instant présent ; par défaut, l'heure du téléphone.</param>
        /// <param name="fuseau">Le fuseau où la fin de la partie s'affiche ; par défaut, celui du
        /// téléphone au lancement.</param>
        /// <param name="annoncer">Fait lire un échec au lecteur d'écran ; par défaut,
        /// <see cref="Accessibilite.Annoncer"/>.</param>
        public PiloteDeLAccueil(Calques calques, IReadOnlyDictionary<string, string> textes, Configuration configuration, IPartieDuJoueur partie,
            Func<DateTimeOffset> maintenant = null, TimeZoneInfo fuseau = null, Action<string> annoncer = null)
        {
            (_calques, _textes, _adresseDesCgu, _partie) = (calques, textes, configuration.AdresseDesCgu, partie);
            _maintenant = maintenant ?? (() => DateTimeOffset.UtcNow);
            _fuseau = fuseau ?? TimeZoneInfo.Local;
            _annoncer = annoncer ?? Accessibilite.Annoncer;
            Ecran = new EcranDAccueil(textes);
            Ecran.DureeChoisie += duree => _entree.ChoisirLaDuree(duree);
            Ecran.Champ.Frappe += SurLaFrappe;
            Ecran.RejoindreDemande += () => Suivre(_entree.Rejoindre());
            Ecran.CreerDemande += SurCreer;
            // Hors d'un panneau, le planificateur s'arrête.
            Ecran.schedule.Execute(ActualiserLEncart).Every(SecondeMs);
            Ecran.RegisterCallback<AttachToPanelEvent>(_ => Application.focusChanged += SurLePremierPlan);
            Ecran.RegisterCallback<DetachFromPanelEvent>(_ => Application.focusChanged -= SurLePremierPlan);
        }

        /// <summary>La séquence de démarrage est à reprendre (<see cref="EntreeEnPartie.SequenceAReprendre"/>) ; la
        /// feuille est retirée et le clavier, fermé.</summary>
        public event Action SequenceAReprendre;

        /// <summary>L'écran.</summary>
        public EcranDAccueil Ecran { get; }

        /// <summary>Repart d'un champ vide et de la durée présélectionnée, l'écran dans son panneau.</summary>
        /// <param name="avertissementLu">Vrai si le joueur a lu l'avertissement « Joue prudemment ».</param>
        public void Arriver(bool avertissementLu)
        {
            _entree = new EntreeEnPartie(_partie, _textes, avertissementLu);
            _entree.Change += Afficher;
            _entree.SequenceAReprendre += Quitter;
            _feuille = new FeuilleDuParcours(_textes, _adresseDesCgu);
            _feuille.AvertissementCompris += () => Suivre(_entree.Comprendre());
            _feuille.CouleurTouchee += colorId => _entree.ChoisirLaCouleur(colorId);
            _feuille.ReessayerDemande += () => Suivre(_entree.Reessayer());
            _feuille.EntrerDemande += () => Suivre(_entree.Entrer());
            _feuille.FermetureDemandee += () => _entree.Fermer();
            _echecsAffiches = Array.Empty<string>();
            Ecran.RevenirEnHaut();
            Afficher();
        }

        /// <summary>L'application revient au premier plan ; <see cref="Application.focusChanged"/> l'appelle tant que
        /// l'écran est affiché.</summary>
        public void RevenirAuPremierPlan() => Suivre(_entree.RevenirAuPremierPlan());

        void SurLePremierPlan(bool auPremierPlan)
        {
            if (auPremierPlan)
                RevenirAuPremierPlan();
        }

        void SurLaFrappe()
        {
            _entree.Saisir(Ecran.Champ.Code);
            // Une frappe ignorée ne lève pas Change.
            Afficher();
        }

        // Le message de cette action est sous elle, loin du champ : le clavier le cacherait.
        void SurCreer()
        {
            FermerLeClavier();
            Suivre(_entree.Creer());
        }

        // Un champ retiré de son panneau avec le focus n'est pas prévenu qu'il le perd (sources d'Unity
        // 6000.3, FocusController.IsLocalElement) : le clavier resterait ouvert sur l'écran suivant.
        void Quitter()
        {
            FermerLeClavier();
            _feuille.Retirer();
            SequenceAReprendre?.Invoke();
        }

        void FermerLeClavier() => Ecran.Champ.Saisie.Blur();

        void Afficher()
        {
            Ecran.Champ.Code = _entree.Code;
            // Inactif, un bouton n'apprend rien (spec UX §5) : seul un code incomplet désactive « Rejoindre ».
            Ecran.Afficher(_entree.Duree, _entree.MessageDuCode, _entree.IconeDuCode, _entree.Code.Length == CodeDePartie.Longueur,
                _entree.ActionEnCours, _entree.MessageDeRejoindre, _entree.MessageDeCreer);
            ActualiserLEncart();
            if (_entree.Feuille == FeuilleDEntree.Couleur)
                _feuille.AfficherLaCouleur(_entree.Grille, _entree.CouleursPrises, _entree.CouleurChoisie, _entree.MessageDeLaGrille,
                    _entree.PeutEntrer, _entree.ActionEnCours == ActionDeLAccueil.Entree, _entree.MessageDEntrer);
            if (_entree.Feuille != FeuilleDEntree.Fermee)
                FermerLeClavier();
            _feuille.Montrer(_calques, _entree.Feuille, _entree.PeutFermer);
            AnnoncerLesEchecs();
        }

        void ActualiserLEncart() => Ecran.Encart = EncartDeLaDuree.Composer(_textes, _entree.Duree, _maintenant(), _fuseau);

        // Ceux qui viennent de paraître ; l'aide du champ vide n'en est pas un.
        void AnnoncerLesEchecs()
        {
            var echecs = new[] { _entree.Code.Length == 0 ? "" : _entree.MessageDuCode, _entree.MessageDeRejoindre, _entree.MessageDeCreer, _entree.MessageDeLaGrille, _entree.MessageDEntrer }
                .Where(message => message.Length > 0).ToArray();
            foreach (var echec in echecs.Except(_echecsAffiches))
                _annoncer(echec);
            _echecsAffiches = echecs;
        }

        static void Suivre(Task tache) => Journal.Suivre("entrée en partie", tache);
    }
}
