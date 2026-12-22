using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Interface;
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
    /// moment, même après la séquence.
    /// </summary>
    public sealed class PiloteDuDemarrage
    {
        static readonly IReadOnlyDictionary<ConditionDuBandeau, string> Aucune = new Dictionary<ConditionDuBandeau, string>();

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly SequenceDeDemarrage _sequence;
        readonly Reprises _reprises;
        readonly PiloteDeConnexion _connexion;
        readonly EcranDAttente _attente;
        // Aucune des conditions du démarrage n'a d'action.
        readonly VueDuBandeau _bandeau = new VueDuBandeau(new Dictionary<ActionDuBandeau, string>());
        readonly AccessibilityHierarchy _hierarchieDeLAttente;
        readonly AccessibilityHierarchy _hierarchieDeConnexion;
        bool _enCours;

        /// <param name="calques">La pile où les écrans se posent.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="sequence">La séquence de démarrage.</param>
        /// <param name="reprises">Les reprises du processus : le réseau absent s'y voit.</param>
        /// <param name="client">Le client HTTP du processus : la mise à jour requise s'y voit.</param>
        /// <param name="connexion">Ce qui mène l'écran Connexion.</param>
        public PiloteDuDemarrage(Calques calques, IReadOnlyDictionary<string, string> textes, SequenceDeDemarrage sequence, Reprises reprises, ClientHttp client, PiloteDeConnexion connexion)
        {
            (_calques, _textes, _sequence, _reprises, _connexion) = (calques, textes, sequence, reprises, connexion);
            _attente = new EcranDAttente(textes);
            _hierarchieDeLAttente = Hierarchie(_attente.AjouterA);
            _hierarchieDeConnexion = Hierarchie(connexion.Ecran.AjouterA);
            calques[Calque.Bandeau].Add(_bandeau);

            _attente.ReessayerDemande += Derouler;
            connexion.SessionOuverte += Derouler;
            connexion.MiseAJourRequise += Bloquer;
            connexion.ConditionsChangees += ActualiserLeBandeau;
            client.MiseAJourRequiseConstatee += Bloquer;
            reprises.ReseauAbsentChange += ActualiserLeBandeau;
        }

        /// <summary>La séquence est finie, ses écrans retirés.</summary>
        public event Action Termine;

        /// <summary>Déroule la séquence depuis sa première étape ; sans effet pendant un déroulé.</summary>
        public async void Derouler()
        {
            if (_enCours)
                return;
            _enCours = true;
            _attente.AfficherLEchec(false);
            Montrer(_attente, _hierarchieDeLAttente);
            var arret = await Arret();
            _enCours = false;
            switch (arret?.Ecran)
            {
                case null:
                    Finir();
                    break;
                case EcranDeDemarrage.MiseAJour:
                    Bloquer();
                    break;
                case EcranDeDemarrage.ServeurInjoignable:
                    _attente.AfficherLEchec(true);
                    break;
                case EcranDeDemarrage.Connexion:
                    Montrer(_connexion.Ecran, _hierarchieDeConnexion);
                    _connexion.Arriver(arret);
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

        void Montrer(VisualElement ecran, AccessibilityHierarchy hierarchie)
        {
            _calques[Calque.Ecran].Clear();
            _calques[Calque.Ecran].Add(ecran);
            _calques.Offrir(Calque.Ecran, hierarchie);
            ActualiserLeBandeau();
        }

        void ActualiserLeBandeau()
        {
            if (_connexion.Ecran.parent != null)
                _bandeau.Afficher(_connexion.Conditions);
            else if (_reprises.ReseauAbsent)
                _bandeau.Afficher(new Dictionary<ConditionDuBandeau, string> { [ConditionDuBandeau.PasDeReseau] = _textes["bandeauPasDeReseau"] });
            else
                _bandeau.Afficher(Aucune);
        }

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
