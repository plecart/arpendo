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
    /// Mène l'Accueil et la feuille du parcours (spec UX §5 à §6) : il donne à <see cref="EntreeEnPartie"/> les
    /// gestes et le retour au premier plan, et affiche ses sorties. Poser l'écran dans son calque est à qui le
    /// tient (<see cref="PiloteDuDemarrage"/>).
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
        readonly Func<string> _pressePapiers;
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
        /// <param name="pressePapiers">Le texte du presse-papiers ; par défaut, celui du système.</param>
        public PiloteDeLAccueil(Calques calques, IReadOnlyDictionary<string, string> textes, Configuration configuration, IPartieDuJoueur partie,
            Func<DateTimeOffset> maintenant = null, TimeZoneInfo fuseau = null, Action<string> annoncer = null, Func<string> pressePapiers = null)
        {
            (_calques, _textes, _adresseDesCgu, _partie) = (calques, textes, configuration.AdresseDesCgu, partie);
            _maintenant = maintenant ?? (() => DateTimeOffset.UtcNow);
            _fuseau = fuseau ?? TimeZoneInfo.Local;
            _annoncer = annoncer ?? Accessibilite.Annoncer;
            _pressePapiers = pressePapiers ?? (() => GUIUtility.systemCopyBuffer);
            Ecran = new EcranDAccueil(textes);
            Ecran.DureeChoisie += duree => _entree.ChoisirLaDuree(duree);
            Ecran.Champ.Frappe += SurLaFrappe;
            Ecran.Champ.CollerDemande += () => _entree.Coller(_pressePapiers());
            Ecran.RejoindreDemande += () => Suivre(_entree.Rejoindre());
            Ecran.CreerDemande += SurCreer;
            // Hors d'un panneau, le planificateur s'arrête.
            Ecran.schedule.Execute(ActualiserLaFin).Every(SecondeMs);
        }

        /// <summary>La séquence de démarrage est à reprendre (<see cref="EntreeEnPartie.SequenceAReprendre"/>) ; la
        /// feuille est retirée et le clavier, fermé.</summary>
        public event Action SequenceAReprendre;

        public EcranDAccueil Ecran { get; }

        /// <summary>Repart d'un champ vide et de la durée présélectionnée, l'écran dans son panneau.</summary>
        /// <param name="avertissementLu">Vrai si le joueur a lu l'avertissement « Lève la tête ».</param>
        public void Arriver(bool avertissementLu)
        {
            _entree = new EntreeEnPartie(_partie, _textes, avertissementLu);
            _entree.Change += Afficher;
            _entree.SequenceAReprendre += Quitter;
            _feuille = new FeuilleDuParcours(_textes, _adresseDesCgu);
            _feuille.CouleurTouchee += colorId => _entree.ChoisirLaCouleur(colorId);
            _feuille.ReessayerDemande += () => Suivre(_entree.Reessayer());
            _feuille.SuiteDemandee += SurLaSuite;
            _feuille.RetourDemande += () => Suivre(_entree.Revenir());
            _echecsAffiches = Array.Empty<string>();
            Ecran.RevenirEnHaut();
            Afficher();
        }

        /// <summary>L'application sort de sa pause ; sans effet si l'écran n'est pas affiché. Le focus de
        /// l'application ne le dit pas : le clavier logiciel le prend aussi (ADR client-05, « Contexte »).</summary>
        public void RevenirAuPremierPlan()
        {
            if (Ecran.panel != null)
                Suivre(_entree.RevenirAuPremierPlan());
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
            Ecran.Champ.FermerLeClavier();
            Suivre(_entree.Creer());
        }

        void SurLaSuite()
        {
            if (_entree.PeutContinuer)
                _entree.Suivant();
            else
                Suivre(_entree.Jouer());
        }

        void Quitter()
        {
            Ecran.Champ.FermerLeClavier();
            _feuille.Retirer();
            SequenceAReprendre?.Invoke();
        }

        void Afficher()
        {
            Ecran.Champ.Code = _entree.Code;
            // Inactif, un bouton n'apprend rien (spec UX §5) : seul un code incomplet désactive « Rejoindre ».
            Ecran.Afficher(_entree.Duree, _entree.MessageDeRejoindre, _entree.IconeDeRejoindre, _entree.CodeRefuse, _entree.Code.Length == CodeDePartie.Longueur,
                _entree.ActionEnCours, _entree.MessageDeCreer, _entree.IconeDeCreer);
            ActualiserLaFin();
            var enEntree = _entree.ActionEnCours == ActionDeLAccueil.Entree;
            if (_entree.Page == PageDEntree.Couleur)
                _feuille.AfficherLaCouleur(_entree.Grille, _entree.CouleursPrises, _entree.CouleurChoisie, _entree.MessageDeLaGrille,
                    _entree.AvertissementAccepte, _entree.PeutContinuer || _entree.PeutJouer, enEntree, _entree.MessageDeJouer);
            else if (_entree.Page == PageDEntree.LeveLaTete)
                _feuille.AfficherLeveLaTete(enEntree, _entree.MessageDeJouer);
            if (_entree.Page != PageDEntree.Accueil)
                Ecran.Champ.FermerLeClavier();
            _feuille.Montrer(_calques, _entree.Page, _entree.PeutRevenir);
            AnnoncerLesEchecs();
        }

        void ActualiserLaFin() => Ecran.Fin = LigneDeFin.Composer(_textes, _entree.Duree, _maintenant(), _fuseau);

        // Ceux qui viennent de paraître.
        void AnnoncerLesEchecs()
        {
            var echecs = new[] { _entree.MessageDeRejoindre, _entree.MessageDeCreer, _entree.MessageDeLaGrille, _entree.MessageDeJouer }
                .Where(message => message.Length > 0).ToArray();
            foreach (var echec in echecs.Except(_echecsAffiches))
                _annoncer(echec);
            _echecsAffiches = echecs;
        }

        static void Suivre(Task tache) => Journal.Suivre("entrée en partie", tache);
    }
}
