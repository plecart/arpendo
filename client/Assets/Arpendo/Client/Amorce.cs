using System;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Partie;
using Arpendo.Domaine.Reseau;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client
{
    /// <summary>
    /// La seule racine de composition (ADR client-02, décision 4.2) : elle construit le graphe en
    /// code au démarrage de <c>Jeu.unity</c>, sans <c>UnityEvent</c> câblé dans l'inspecteur. Elle
    /// lance la séquence de démarrage ; le joueur en partie, elle affiche l'écran Jeu (<see cref="EcranJeu"/>), qui lui
    /// rend la main quand la session est perdue. Dans l'éditeur, l'écran Jeu et sa carte s'ouvrent tout de suite.
    /// </summary>
    public sealed class Amorce : MonoBehaviour
    {
        // Place de la République, zoom 16 : la vue de l'essai 3
        // (documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md, phase A, « Rues à une position
        // fixe »), aux coordonnées de l'essai 1 (COMPTE-RENDU.md, point 1). Issue #156, décision 10 ;
        // la position du joueur la remplacera avec son issue. L'inclinaison, 30° depuis la verticale
        // (étude 03, §1), est retenue sur le téléphone, bâti en place, le 26 décembre 2026 : le relief se
        // lit, et un bâtiment masque moins de rue que sous un angle rasant.
        static readonly PointDeCarte PointDeDepart = new PointDeCarte(48.86745, 2.36350);
        const double ZoomDeDepart = 16;

        /// <summary>L'inclinaison de la caméra du jeu, en degrés depuis l'horizontale.</summary>
        public const double Inclinaison = 60;

        Calques _calques;
        PiloteDeLAccueil _accueil;
        EcranJeu _ecranJeu;

        /// <summary>La caméra de la carte, avant même son ouverture : qui connaît la position du joueur y écrit
        /// <see cref="CameraDeCarte.PointSuivi"/>.</summary>
        public CameraDeCarte CameraDeLaCarte { get; } =
            new CameraDeCarte(PointDeDepart, ZoomDeDepart, Inclinaison, () => Apparence.Duree(Mouvement.CameraMs));

        void Start()
        {
            _calques = new Calques();
            GetComponent<UIDocument>().rootVisualElement.Add(_calques);
            FondDeLaCamera.Suivre(_calques, Camera.main);
            FondDeCarte.Suivre(_calques);
            TeintesDesTuiles.Suivre(_calques);
            // Hors d'Android, dans l'éditeur, il n'y a ni Pont ni configuration. Sur Android, l'application
            // refuse de démarrer sans la sienne (cadrage §14.1) : ni écran ni carte.
            if (Application.platform == RuntimePlatform.Android)
                Demarrer(Configuration.Lire() ?? throw new InvalidOperationException("La build n'a pas écrit sa configuration : l'application ne démarre pas sans elle (cadrage §14.1)."));
            else
            {
                // Sans Pont, rien ne vibre.
                _ecranJeu = EcranJeu.Creer(_calques, Textes.Fr, CameraDeLaCarte, vibrer: () => { });
                _ecranJeu.Entrer(PartieDeDemonstration());
                _ecranJeu.OuvrirLaCarte(acces: null);
            }
        }

        void OnApplicationPause(bool enPause)
        {
            // Sur Android seulement ; celui des deux qui n'est pas affiché l'ignore.
            if (enPause || _accueil == null)
                return;
            _accueil.RevenirAuPremierPlan();
            _ecranJeu.RevenirAuPremierPlan();
        }

        void Demarrer(Configuration configuration)
        {
            var android = new RelaisAndroid(configuration);
            var relais = new RelaisAvecAdresse(android);
            var reprises = new Reprises(Task.Delay);
            var client = new ClientHttp(new TransportUnity(), reprises, android.NumeroDeBuild());
            var authentifie = new ClientAuthentifie(relais, client, configuration.RacineApi);
            var compte = new ClientDuCompte(authentifie);
            var partie = new ClientDeLaPartie(authentifie);
            PartieActive enCours = null;
            var sequence = SequenceDeDemarrage.DuJeu(client, configuration.RacineApi, relais, compte, partie, reprises, trouvee => enCours = trouvee);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, configuration, relais);
            var pseudo = new PiloteDuPseudo(Textes.Fr, compte);
            _ecranJeu = EcranJeu.Creer(_calques, Textes.Fr, CameraDeLaCarte, android.Vibrer);
            _ecranJeu.Relier(authentifie, partie, reprises);
            _accueil = new PiloteDeLAccueil(_calques, Textes.Fr, configuration, partie);
            var pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, client, connexion, pseudo, _accueil);
            var parametres = new PiloteDesParametres(_calques, Textes.Fr, configuration, relais);
            _accueil.ParametresDemandes += parametres.Ouvrir;
            _accueil.SequenceAReprendre += parametres.Fermer;
            parametres.SessionQuittee += pilote.Montrer;
            pilote.Termine += () => _ecranJeu.Entrer(enCours);
            _ecranJeu.SequenceAReprendre += pilote.Derouler;
            pilote.Derouler();
        }

        // Celle de l'éditeur, qui n'a ni compte ni serveur : l'exemple de la spec UX §7.1, « 2 j 04 h ».
        static PartieActive PartieDeDemonstration() =>
            new PartieActive("demonstration", "", DateTimeOffset.UtcNow.AddHours(52.5), DureeDePartie.Preselection.VerrouSecondes, colorId: 7, "plein");
    }
}
