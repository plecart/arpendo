using System;
using System.Threading.Tasks;
using Arpendo.Client.Carte;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Client.Reseau;
using Arpendo.Client.Territoire;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using Arpendo.Domaine.Territoire;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client
{
    /// <summary>
    /// La seule racine de composition (ADR client-02, décision 4.2) : elle construit le graphe en
    /// code au démarrage de <c>Jeu.unity</c>, sans <c>UnityEvent</c> câblé dans l'inspecteur. Elle
    /// lance la séquence de démarrage, puis le pilote du jeton de carte : au premier jeton, elle choisit
    /// la carte, l'affiche sur la vue de départ, pose son habillage et règle le rythme du rendu. Elle passe à
    /// <see cref="LocalisationDeLaPartie"/> la partie trouvée, les arrêts de la séquence et les retours au
    /// premier plan. Dans l'éditeur, la carte s'ouvre tout de suite, sans localisation.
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
        const double Inclinaison = 60;

        Calques _calques;
        PiloteDeLAccueil _accueil;
        LocalisationDeLaPartie _localisation;

        /// <summary>La carte retenue, ou <c>null</c> tant qu'elle n'est pas ouverte.</summary>
        public ICarte Carte { get; private set; }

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
            // Hors d'Android, dans l'éditeur, il n'y a ni Pont ni configuration. Sur Android, l'application
            // refuse de démarrer sans la sienne (cadrage §14.1) : ni écran ni carte.
            if (Application.platform == RuntimePlatform.Android)
                Demarrer(Configuration.Lire() ?? throw new InvalidOperationException("La build n'a pas écrit sa configuration : l'application ne démarre pas sans elle (cadrage §14.1)."));
            else
                OuvrirLaCarte(new HabillageDeLaCarte(_calques, Textes.Fr), jetonCourant: null);
        }

        void OnApplicationPause(bool enPause)
        {
            if (enPause)
                return;
            _accueil?.RevenirAuPremierPlan();
            _localisation?.RevenirAuPremierPlan();
        }

        void Demarrer(Configuration configuration)
        {
            var pont = new FacadeDuPont();
            _localisation = new LocalisationDeLaPartie(new LocationProviderAndroid(pont));
            var relais = new RelaisAvecAdresse(new RelaisAndroid(pont, configuration));
            var reprises = new Reprises(Task.Delay);
            var client = new ClientHttp(new TransportUnity(), reprises, pont.NumeroDeBuild());
            var compte = new ClientDuCompte(relais, client, configuration.RacineApi);
            var partie = new ClientDeLaPartie(relais, client, configuration.RacineApi);
            var sequence = SequenceDeDemarrage.DuJeu(client, configuration.RacineApi, relais, compte, partie, reprises, _localisation.EntrerEnPartie);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, configuration, relais);
            var pseudo = new PiloteDuPseudo(_calques, Textes.Fr, compte);
            _accueil = new PiloteDeLAccueil(_calques, Textes.Fr, configuration, partie);
            var pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, client, connexion, pseudo, _accueil);
            pilote.Arrete += _localisation.Arriver;
            pilote.Termine += () => AttendreLeJeton(new ClientDuJetonDeCarte(relais, client, configuration.RacineApi), reprises);
            pilote.Derouler();
        }

        // D'ici au premier jeton, l'écran reste le fond uni de la caméra, et le bandeau dit pourquoi.
        void AttendreLeJeton(ClientDuJetonDeCarte client, Reprises reprises)
        {
            var jeton = new JetonDeCarte(client.Demander);
            var habillage = new HabillageDeLaCarte(_calques, Textes.Fr);
            gameObject.AddComponent<PiloteDuJetonDeCarte>().Piloter(
                jeton, reprises, habillage.Signaler, () => OuvrirLaCarte(habillage, () => jeton.Courant(DateTimeOffset.UtcNow)));
        }

        void OuvrirLaCarte(HabillageDeLaCarte habillage, Func<string> jetonCourant)
        {
            Carte = Cartes.Choisir(Cartes.Fabrique);
            Carte.Afficher(CameraDeLaCarte, jetonCourant);
            habillage.Ouvrir(CameraDeLaCarte, Carte.Logo);
            gameObject.AddComponent<RythmeDuRendu>().Suivre(_calques, CameraDeLaCarte);
        }
    }
}
