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
    /// lance la séquence de démarrage ; le joueur en partie, elle pose le cadre de l'écran Jeu, puis lance le pilote
    /// du jeton de carte : au premier jeton, elle choisit la carte, l'affiche sur la vue de départ, y met le
    /// personnage, pose son habillage et règle le rythme du rendu. Dans l'éditeur, le cadre et la carte s'ouvrent tout de suite.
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

        // Rien dans l'éditeur, qui n'a pas de Pont.
        Action _vibrer = () => { };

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
            TeintesDesTuiles.Suivre(_calques);
            // Hors d'Android, dans l'éditeur, il n'y a ni Pont ni configuration. Sur Android, l'application
            // refuse de démarrer sans la sienne (cadrage §14.1) : ni écran ni carte.
            if (Application.platform == RuntimePlatform.Android)
                Demarrer(Configuration.Lire() ?? throw new InvalidOperationException("La build n'a pas écrit sa configuration : l'application ne démarre pas sans elle (cadrage §14.1)."));
            else
            {
                var partie = PartieDeDemonstration();
                OuvrirLaCarte(EntrerEnPartie(partie), partie, acces: null);
            }
        }

        void OnApplicationPause(bool enPause)
        {
            if (!enPause)
                _accueil?.RevenirAuPremierPlan();
        }

        void Demarrer(Configuration configuration)
        {
            var android = new RelaisAndroid(configuration);
            _vibrer = android.Vibrer;
            var relais = new RelaisAvecAdresse(android);
            var reprises = new Reprises(Task.Delay);
            var client = new ClientHttp(new TransportUnity(), reprises, android.NumeroDeBuild());
            var compte = new ClientDuCompte(relais, client, configuration.RacineApi);
            var partie = new ClientDeLaPartie(relais, client, configuration.RacineApi);
            PartieActive enCours = null;
            var sequence = SequenceDeDemarrage.DuJeu(client, configuration.RacineApi, relais, compte, partie, reprises, trouvee => enCours = trouvee);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, configuration, relais);
            var pseudo = new PiloteDuPseudo(Textes.Fr, compte);
            _accueil = new PiloteDeLAccueil(_calques, Textes.Fr, configuration, partie);
            var pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, client, connexion, pseudo, _accueil);
            pilote.Termine += () => AttendreLeJeton(EntrerEnPartie(enCours), enCours, new ClientDuJetonDeCarte(relais, client, configuration.RacineApi), reprises);
            pilote.Derouler();
        }

        // L'écran Jeu sans sa carte : son cadre ne dépend que de la participation.
        HabillageDeLaCarte EntrerEnPartie(PartieActive partie)
        {
            var (haut, bas) = (new CadreDuHaut(Textes.Fr), new CadreDuBas());
            haut.Afficher(partie);
            _calques[Calque.Cadre].Add(haut);
            _calques[Calque.Cadre].Add(bas);
            return new HabillageDeLaCarte(_calques, Textes.Fr, haut, bas);
        }

        // Celle de l'éditeur, qui n'a ni compte ni serveur : l'exemple de la spec UX §7.1, « 2 j 04 h ».
        static PartieActive PartieDeDemonstration() =>
            new PartieActive("demonstration", "", DateTimeOffset.UtcNow.AddHours(52.5), DureeDePartie.Preselection.VerrouSecondes, colorId: 7, "plein");

        // D'ici au premier jeton, le cadre entoure le fond uni de la caméra, et le bandeau dit pourquoi.
        void AttendreLeJeton(HabillageDeLaCarte habillage, PartieActive partie, ClientDuJetonDeCarte client, Reprises reprises)
        {
            var jeton = new JetonDeCarte(client.Demander);
            var acces = new AccesAuxTuiles(jeton, () => DateTimeOffset.UtcNow);
            gameObject.AddComponent<PiloteDuJetonDeCarte>().Piloter(jeton, acces, reprises, habillage.Signaler, () => OuvrirLaCarte(habillage, partie, acces));
        }

        void OuvrirLaCarte(HabillageDeLaCarte habillage, PartieActive partie, AccesAuxTuiles acces)
        {
            Carte = Cartes.Choisir(Cartes.Fabrique);
            Carte.Afficher(CameraDeLaCarte, acces, _vibrer);
            Personnage.Creer(CameraDeLaCarte).Teindre(partie.ColorId);
            habillage.Ouvrir(CameraDeLaCarte, Carte.Logo);
            gameObject.AddComponent<RythmeDuRendu>().Suivre(_calques, CameraDeLaCarte);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            StartCoroutine(TerritoireDeDemonstration.Rejouer(Carte));
#endif
        }
    }
}
