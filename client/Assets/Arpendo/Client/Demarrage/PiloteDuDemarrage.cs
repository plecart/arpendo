using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// Mène le démarrage (spec UX §2.1) : il déroule la séquence sous l'écran d'attente, montre l'écran de
    /// son arrêt et la reprend quand le joueur l'a levé. L'écran bloquant de la mise à jour s'ouvre à tout
    /// moment, même après la séquence, qui peut se relancer après sa fin : une session perdue en partie. Un
    /// arrêt qui ne vient pas d'elle se montre aussi ici (<see cref="Montrer(ArretDuDemarrage)"/>).
    /// </summary>
    public sealed class PiloteDuDemarrage
    {
        static readonly IReadOnlyDictionary<ConditionDuBandeau, string> Aucune = new Dictionary<ConditionDuBandeau, string>();

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly SequenceDeDemarrage _sequence;
        readonly Reprises _reprises;
        readonly PiloteDeConnexion _connexion;
        readonly PiloteDuPseudo _pseudo;
        readonly PiloteDeLAccueil _accueil;
        readonly EcranDAttente _attente;
        // Aucune des conditions du démarrage n'a d'action.
        readonly VueDuBandeau _bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
        readonly AccessibilityHierarchy _hierarchieDeLAttente;
        readonly AccessibilityHierarchy _hierarchieDeConnexion;
        readonly AccessibilityHierarchy _hierarchieDuPseudo;
        // Celles de l'écran affiché.
        Func<IReadOnlyDictionary<ConditionDuBandeau, string>> _conditions;
        bool _enCours;
        int _deroule;

        /// <param name="calques">La pile où les écrans se posent.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="sequence">La séquence de démarrage.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        /// <param name="client">Le client HTTP du processus : la mise à jour requise s'y voit.</param>
        /// <param name="connexion">Ce qui mène l'écran Connexion.</param>
        /// <param name="pseudo">Ce qui mène l'écran du choix du pseudo.</param>
        /// <param name="accueil">Ce qui mène les pages du parcours d'entrée en partie, et les pose.</param>
        public PiloteDuDemarrage(Calques calques, IReadOnlyDictionary<string, string> textes, SequenceDeDemarrage sequence, Reprises reprises, ClientHttp client,
            PiloteDeConnexion connexion, PiloteDuPseudo pseudo, PiloteDeLAccueil accueil)
        {
            (_calques, _textes, _sequence, _reprises, _connexion, _pseudo, _accueil) = (calques, textes, sequence, reprises, connexion, pseudo, accueil);
            _attente = new EcranDAttente(textes);
            _hierarchieDeLAttente = Hierarchie(_attente.AjouterA);
            _hierarchieDeConnexion = Hierarchie(connexion.Ecran.AjouterA);
            _hierarchieDuPseudo = Hierarchie(pseudo.Ecran.AjouterA);
            _conditions = ConditionsDeLAttente;

            _attente.ReessayerDemande += Derouler;
            connexion.SessionOuverte += Derouler;
            connexion.MiseAJourRequise += Bloquer;
            connexion.ConditionsChangees += ActualiserLeBandeau;
            pseudo.SequenceAReprendre += Derouler;
            pseudo.ConditionsChangees += ActualiserLeBandeau;
            accueil.SequenceAReprendre += Derouler;
            client.MiseAJourRequiseConstatee += Bloquer;
            reprises.ReseauAbsentChange += ActualiserLeBandeau;
        }

        /// <summary>La séquence est finie, ses écrans retirés. Se relève à chaque fin : <see cref="Derouler"/> peut la
        /// relancer après.</summary>
        public event Action Termine;

        /// <summary>Déroule la séquence depuis sa première étape ; sans effet pendant un déroulé.</summary>
        public async void Derouler()
        {
            if (_enCours)
                return;
            _enCours = true;
            var deroule = ++_deroule;
            _attente.AfficherLEchec(false);
            Montrer(_attente, _hierarchieDeLAttente, ConditionsDeLAttente);
            var arret = await Arret();
            if (deroule != _deroule)
                return;
            _enCours = false;
            if (arret == null)
                Finir();
            else
                Afficher(arret);
        }

        /// <summary>Montre l'écran où mènent les Paramètres, à la place de ce que porte le calque, sans redérouler la
        /// séquence ni passer par l'attente (issue #191, décision 6). Un déroulé en cours ne montrera rien.</summary>
        /// <param name="arret">L'arrêt.</param>
        public void Montrer(ArretDuDemarrage arret)
        {
            _deroule++;
            _enCours = false;
            Afficher(arret);
        }

        void Afficher(ArretDuDemarrage arret)
        {
            switch (arret.Ecran)
            {
                case EcranDeDemarrage.MiseAJour:
                    Bloquer();
                    break;
                case EcranDeDemarrage.ServeurInjoignable:
                    _attente.AfficherLEchec(true);
                    break;
                case EcranDeDemarrage.Connexion:
                    Montrer(_connexion.Ecran, _hierarchieDeConnexion, () => _connexion.Conditions);
                    _connexion.Arriver(arret);
                    break;
                case EcranDeDemarrage.ChoixDuPseudo:
                    Montrer(_pseudo.Ecran, _hierarchieDuPseudo, () => _pseudo.Conditions, _pseudo.Ecran.Titre);
                    _pseudo.Arriver();
                    break;
                case EcranDeDemarrage.Accueil:
                    // Un échec s'y dit près de l'action qui l'a eu, jamais dans un bandeau (spec UX §5).
                    Preparer(() => Aucune);
                    _accueil.Arriver(arret.AvertissementLu, arret.Pseudo);
                    break;
            }
        }

        async Task<ArretDuDemarrage> Arret()
        {
            try
            {
                return await _sequence.Derouler();
            }
            catch (Exception exception)
            {
                Journal.Consigner("démarrage", exception);
                return ArretDuDemarrage.ServeurInjoignable;
            }
        }

        void Montrer(VisualElement ecran, AccessibilityHierarchy hierarchie, Func<IReadOnlyDictionary<ConditionDuBandeau, string>> conditions, VisualElement titre = null)
        {
            _calques[Calque.Ecran].Clear();
            _calques[Calque.Ecran].Add(ecran);
            // La première fois, et quand la séquence se relance après sa fin.
            if (_bandeau.parent == null)
                _calques[Calque.Bandeau].Add(_bandeau);
            _calques.Offrir(Calque.Ecran, hierarchie);
            Preparer(conditions, titre);
        }

        // Le bandeau de l'écran affiché.
        void Preparer(Func<IReadOnlyDictionary<ConditionDuBandeau, string>> conditions, VisualElement titre = null)
        {
            _conditions = conditions;
            _bandeau.LigneAuDessus = titre;
            ActualiserLeBandeau();
        }

        void ActualiserLeBandeau() => _bandeau.Afficher(_conditions());

        // Sous l'attente, seules les reprises savent que le réseau manque.
        IReadOnlyDictionary<ConditionDuBandeau, string> ConditionsDeLAttente() => _reprises.ReseauAbsent
            ? new Dictionary<ConditionDuBandeau, string> { [ConditionDuBandeau.PasDeReseau] = _textes["bandeauPasDeReseau"] }
            : Aucune;

        void Finir()
        {
            _calques[Calque.Ecran].Clear();
            _bandeau.RemoveFromHierarchy();
            _calques.Offrir(Calque.Ecran, null);
            Termine?.Invoke();
        }

        // La 426 se constate une fois par le client, puis l'arrêt de la séquence la redit.
        void Bloquer()
        {
            if (_calques[Calque.Bloquant].childCount > 0)
                return;
            var ecran = new EcranDeMiseAJour(_textes);
            var hierarchie = new AccessibilityHierarchy();
            ecran.AjouterA(hierarchie);
            _calques[Calque.Bloquant].Add(ecran);
            _calques.Offrir(Calque.Bloquant, hierarchie);
        }

        // Le bandeau est au-dessus de l'écran : il se lit d'abord.
        AccessibilityHierarchy Hierarchie(Action<AccessibilityHierarchy> ajouterLEcran)
        {
            var hierarchie = new AccessibilityHierarchy();
            _bandeau.AjouterA(hierarchie);
            ajouterLEcran(hierarchie);
            return hierarchie;
        }
    }
}
