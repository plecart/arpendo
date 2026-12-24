using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Interface;
using UnityEngine;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Mène l'écran du choix du pseudo (spec UX §4.1) : il donne à <see cref="ChoixDuPseudo"/> la saisie,
    /// les gestes, l'heure et le réseau, affiche ses sorties et ouvre sa boîte de confirmation. Poser
    /// l'écran dans son calque est à qui le tient (<see cref="PiloteDuDemarrage"/>).
    /// </summary>
    public sealed class PiloteDuPseudo
    {
        const int ImageMs = 16;

        readonly Calques _calques;
        readonly IReadOnlyDictionary<string, string> _textes;
        readonly ICompteDuJoueur _compte;
        readonly Func<bool> _reseauPresent;
        readonly Func<TimeSpan> _maintenant;
        readonly Action<string> _annoncer;
        ChoixDuPseudo _choix;
        Modale _boite;
        EtatDuChoix _etatAffiche;
        bool _horsLigne;

        /// <param name="calques">La pile où s'ouvre la boîte de confirmation.</param>
        /// <param name="textes">La table des textes.</param>
        /// <param name="compte">Le compte du joueur.</param>
        /// <param name="reseauPresent">Vrai si le téléphone a un réseau ; par défaut,
        /// <see cref="TransportUnity.ReseauPresent"/>.</param>
        /// <param name="maintenant">Une horloge qui ne recule pas ; par défaut, le temps écoulé depuis le
        /// lancement.</param>
        /// <param name="annoncer">Fait lire un verdict au lecteur d'écran ; par défaut,
        /// <see cref="Accessibilite.Annoncer"/>.</param>
        public PiloteDuPseudo(Calques calques, IReadOnlyDictionary<string, string> textes, ICompteDuJoueur compte,
            Func<bool> reseauPresent = null, Func<TimeSpan> maintenant = null, Action<string> annoncer = null)
        {
            (_calques, _textes, _compte) = (calques, textes, compte);
            _reseauPresent = reseauPresent ?? (() => TransportUnity.ReseauPresent);
            _maintenant = maintenant ?? (() => TimeSpan.FromSeconds(Time.realtimeSinceStartupAsDouble));
            _annoncer = annoncer ?? Accessibilite.Annoncer;
            Ecran = new EcranDuPseudo(textes);
            Ecran.Champ.Frappe += SurLaFrappe;
            Ecran.Champ.Validation += () => _choix.Valider();
            Ecran.ContinuerDemande += () => _choix.Continuer();
            Ecran.ReessayerDemande += () => Suivre(_choix.Reessayer());
            // Hors d'un panneau, le planificateur s'arrête.
            Ecran.schedule.Execute(Tic).Every(ImageMs);
        }

        /// <summary>La séquence de démarrage est à reprendre (<see cref="ChoixDuPseudo.SequenceAReprendre"/>).</summary>
        public event Action SequenceAReprendre;

        /// <summary><see cref="Conditions"/> a changé.</summary>
        public event Action ConditionsChangees;

        /// <summary>L'écran.</summary>
        public EcranDuPseudo Ecran { get; }

        /// <summary>
        /// La condition vraie du bandeau et son texte, ou rien : le réseau absent, boîte ouverte comprise. Il
        /// est lu ici, et non dans les reprises : hors ligne, l'écran ne lance aucune requête.
        /// </summary>
        public IReadOnlyDictionary<ConditionDuBandeau, string> Conditions
        {
            get
            {
                var conditions = new Dictionary<ConditionDuBandeau, string>();
                if (_horsLigne)
                    conditions.Add(ConditionDuBandeau.PasDeReseau, _textes["bandeauPasDeReseau"]);
                return conditions;
            }
        }

        /// <summary>Repart d'un champ vide et lui donne le focus, l'écran dans son panneau.</summary>
        public void Arriver()
        {
            _choix = new ChoixDuPseudo(_compte, _textes);
            _choix.Change += Afficher;
            _choix.SequenceAReprendre += Quitter;
            Afficher();
            Tic();
            Ecran.Champ.PrendreLeFocus();
        }

        /// <summary>Une image : le réseau, puis ce que l'heure rend dû. Le planificateur de l'écran l'appelle.</summary>
        public void Tic()
        {
            var reseauPresent = _reseauPresent();
            if (reseauPresent == _horsLigne)
            {
                _horsLigne = !reseauPresent;
                ConditionsChangees?.Invoke();
            }
            Suivre(_choix.Tic(_maintenant(), reseauPresent));
        }

        // Un champ retiré de son panneau avec le focus n'est pas prévenu qu'il le perd (sources d'Unity
        // 6000.3, FocusController.IsLocalElement) : le clavier resterait ouvert sur l'écran suivant.
        void Quitter()
        {
            Ecran.Champ.Saisie.Blur();
            SequenceAReprendre?.Invoke();
        }

        void SurLaFrappe()
        {
            _choix.Saisir(Ecran.Champ.Valeur, _maintenant());
            // Pendant l'envoi, la frappe est ignorée : aucun Change ne la reprend.
            RemettreLeTexte();
        }

        void RemettreLeTexte()
        {
            if (Ecran.Champ.Valeur != _choix.Texte)
                Ecran.Champ.Valeur = _choix.Texte;
        }

        void Afficher()
        {
            RemettreLeTexte();
            Ecran.Afficher(_choix.Message, _choix.Icone, _choix.Etat == EtatDuChoix.Verification, _choix.PeutContinuer, _choix.PeutReessayer);
            SuivreLaBoite();
            if (_choix.Etat == _etatAffiche)
                return;
            _etatAffiche = _choix.Etat;
            if (_etatAffiche is EtatDuChoix.Disponible or EtatDuChoix.Refus or EtatDuChoix.ServeurInjoignable or EtatDuChoix.HorsLigne)
                _annoncer(_choix.Message);
        }

        void SuivreLaBoite()
        {
            if (_choix.Boite != BoiteDeConfirmation.Fermee)
            {
                _boite ??= OuvrirLaBoite();
                _boite.EnCours = _choix.Boite == BoiteDeConfirmation.Envoi;
            }
            else if (_boite != null)
            {
                _boite.Fermer();
                _boite = null;
                // À l'image suivante : si la séquence reprend, l'écran aura quitté son panneau, et le clavier
                // ne s'ouvrira pas pour rien.
                Ecran.schedule.Execute(Ecran.Champ.PrendreLeFocus);
            }
        }

        // Une boîte neuve par ouverture : son texte porte le pseudo.
        Modale OuvrirLaBoite()
        {
            var garder = Bouton.DAction(_textes["pseudoConfirmationAction"]);
            var modifier = Bouton.Secondaire(_textes["pseudoConfirmationAnnuler"]);
            garder.clicked += () => Suivre(_choix.Garder());
            modifier.clicked += () => _choix.Modifier();
            var boite = new Modale(_textes["pseudoConfirmationTitre"], string.Format(_textes["pseudoConfirmationCorps"], _choix.Texte), garder, modifier);
            boite.Ouvrir(_calques);
            return boite;
        }

        static async void Suivre(Task tache)
        {
            try
            {
                await tache;
            }
            catch (Exception exception)
            {
                Journal.Consigner("choix du pseudo", exception);
            }
        }
    }
}
