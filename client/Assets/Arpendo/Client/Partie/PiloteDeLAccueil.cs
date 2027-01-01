using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Mène les trois pages du parcours d'entrée en partie, l'Accueil, la couleur et « Lève la tête » (spec UX §5 à §6) :
    /// il donne à <see cref="EntreeEnPartie"/> les gestes et le retour au premier plan, affiche ses sorties, et met chaque
    /// page à la place de la précédente dans <see cref="Calque.Ecran"/>, d'un coup.
    /// </summary>
    /// <remarks>
    /// Hors de l'Accueil, la page garde le focus quand rien d'autre ne l'a, sans quoi elle n'entendrait pas le retour
    /// Android (<see cref="Calques.Offrir"/>).
    /// </remarks>
    public sealed class PiloteDeLAccueil
    {
        const int SecondeMs = 1000;

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly IPartieDuJoueur _partie;
        readonly Func<DateTimeOffset> _maintenant;
        readonly TimeZoneInfo _fuseau;
        readonly Action<string> _annoncer;
        readonly Func<string> _pressePapiers;
        readonly EcranDeLaCouleur _couleur;
        readonly EcranLeveLaTete _leveLaTete;
        readonly IReadOnlyDictionary<PageDEntree, (VisualElement Vue, AccessibilityHierarchy Hierarchie, Focusable Porteur)> _pages;
        EntreeEnPartie _entree;
        PageDEntree? _montree;
        string[] _echecsAffiches;
        string _pseudo;

        /// <param name="calques">La pile où les pages se posent.</param>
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
            (_calques, _textes, _partie) = (calques, textes, partie);
            _maintenant = maintenant ?? (() => DateTimeOffset.UtcNow);
            _fuseau = fuseau ?? TimeZoneInfo.Local;
            _annoncer = annoncer ?? Accessibilite.Annoncer;
            _pressePapiers = pressePapiers ?? (() => GUIUtility.systemCopyBuffer);
            Ecran = new EcranDAccueil(textes);
            Ecran.ParametresDemandes += SurLesParametres;
            Ecran.DureeChoisie += duree => _entree.ChoisirLaDuree(duree);
            Ecran.Champ.Frappe += SurLaFrappe;
            Ecran.Champ.CollerDemande += () => _entree.Coller(_pressePapiers());
            Ecran.RejoindreDemande += () => Suivre(_entree.Rejoindre());
            Ecran.CreerDemande += SurCreer;
            _couleur = new EcranDeLaCouleur(textes);
            _couleur.CouleurTouchee += colorId => _entree.ChoisirLaCouleur(colorId);
            _couleur.ReessayerDemande += () => Suivre(_entree.Reessayer());
            _couleur.SuiteDemandee += SurLaSuite;
            _leveLaTete = new EcranLeveLaTete(textes, configuration.AdresseDesCgu);
            _leveLaTete.JouerDemande += () => Suivre(_entree.Jouer());
            foreach (var page in new VisualElement[] { _couleur, _leveLaTete })
            {
                page.focusable = true;
                page.RegisterCallback<NavigationCancelEvent>(_ => Suivre(_entree.Revenir()));
            }
            _pages = new Dictionary<PageDEntree, (VisualElement, AccessibilityHierarchy, Focusable)>
            {
                [PageDEntree.Accueil] = (Ecran, Hierarchie(Ecran.AjouterA), null),
                [PageDEntree.Couleur] = (_couleur, Hierarchie(_couleur.AjouterA), _couleur),
                [PageDEntree.LeveLaTete] = (_leveLaTete, Hierarchie(_leveLaTete.AjouterA), _leveLaTete),
            };
            foreach (var (vue, _, _) in _pages.Values)
                DoubleAppui.Ignorer(vue);
            // Hors d'un panneau, le planificateur s'arrête.
            Ecran.schedule.Execute(ActualiserLaFin).Every(SecondeMs);
        }

        /// <summary>La séquence de démarrage est à reprendre (<see cref="EntreeEnPartie.SequenceAReprendre"/>) ; le
        /// clavier est fermé.</summary>
        public event Action SequenceAReprendre;

        /// <summary>Le joueur ouvre les Paramètres ; porte son pseudo. Le clavier est fermé.</summary>
        public event Action<string> ParametresDemandes;

        /// <summary>L'Accueil.</summary>
        public EcranDAccueil Ecran { get; }

        /// <summary>Affiche l'Accueil, à la place de ce que porte le calque : un champ vide et la durée
        /// présélectionnée.</summary>
        /// <param name="avertissementLu">Vrai si le joueur a lu l'avertissement « Lève la tête ».</param>
        /// <param name="pseudo">Le pseudo du joueur, pour les Paramètres.</param>
        public void Arriver(bool avertissementLu, string pseudo)
        {
            _pseudo = pseudo;
            _entree = new EntreeEnPartie(_partie, _textes, avertissementLu);
            _entree.Change += Afficher;
            _entree.SequenceAReprendre += Quitter;
            _echecsAffiches = Array.Empty<string>();
            _montree = null;
            Ecran.RevenirEnHaut();
            Afficher();
        }

        /// <summary>L'application sort de sa pause ; sans effet si aucune page n'est affichée. Le focus de
        /// l'application ne le dit pas : le clavier logiciel le prend aussi (ADR client-05, « Contexte »).</summary>
        public void RevenirAuPremierPlan()
        {
            if (EstAffiche)
                Suivre(_entree.RevenirAuPremierPlan());
        }

        bool EstAffiche => _montree is PageDEntree page && _pages[page].Vue.panel != null;

        // La page que l'action en cours ouvrira arriverait sous la feuille.
        void SurLesParametres()
        {
            if (_entree.ActionEnCours != ActionDeLAccueil.Aucune)
                return;
            Ecran.Champ.FermerLeClavier();
            DoigtsPoses.Annuler(Ecran);
            ParametresDemandes?.Invoke(_pseudo);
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

        // La réponse de la date de l'avertissement, que rien n'attend, peut arriver après que les Paramètres ont quitté
        // l'Accueil.
        void Quitter()
        {
            if (!EstAffiche)
                return;
            Ecran.Champ.FermerLeClavier();
            SequenceAReprendre?.Invoke();
        }

        void Afficher()
        {
            Ecran.Champ.Code = _entree.Code;
            // Inactif, un bouton n'apprend rien (spec UX §5) : seul un code incomplet désactive « Rejoindre ».
            Ecran.Afficher(_entree.Duree, _entree.MessageDeRejoindre, _entree.IconeDeRejoindre, _entree.Code.Length == CodeDePartie.Longueur,
                _entree.ActionEnCours, _entree.MessageDeCreer);
            ActualiserLaFin();
            var enEntree = _entree.ActionEnCours == ActionDeLAccueil.Entree;
            _couleur.Afficher(_entree.Grille, _entree.CouleursPrises, _entree.CouleurChoisie, _entree.MessageDeLaGrille,
                _entree.AvertissementAccepte, _entree.PeutContinuer || _entree.PeutJouer, enEntree, _entree.MessageDeJouer);
            _leveLaTete.Afficher(enEntree, _entree.MessageDeJouer);
            Montrer(_entree.Page);
            AnnoncerLesEchecs();
        }

        void Montrer(PageDEntree page)
        {
            if (page == _montree)
                return;
            _montree = page;
            if (page == PageDEntree.Couleur)
                _couleur.RevenirEnHaut();
            else if (page == PageDEntree.LeveLaTete)
                _leveLaTete.RevenirEnHaut();
            if (page != PageDEntree.Accueil)
                Ecran.Champ.FermerLeClavier();
            var (vue, hierarchie, porteur) = _pages[page];
            _calques[Calque.Ecran].Clear();
            _calques[Calque.Ecran].Add(vue);
            _calques.Offrir(Calque.Ecran, hierarchie, porteur);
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

        static AccessibilityHierarchy Hierarchie(Action<AccessibilityHierarchy> ajouter)
        {
            var hierarchie = new AccessibilityHierarchy();
            ajouter(hierarchie);
            return hierarchie;
        }

        static void Suivre(Task tache) => Journal.Suivre("entrée en partie", tache);
    }
}
