using System;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Interface;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Demarrage;
using Arpendo.Domaine.Interface;
using Arpendo.Domaine.Reseau;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client
{
    /// <summary>
    /// La seule racine de composition (ADR client-02, décision 4.2) : elle construit le graphe en
    /// code au démarrage de <c>Jeu.unity</c>, sans <c>UnityEvent</c> câblé dans l'inspecteur. Elle
    /// lance la séquence de démarrage, puis choisit la carte et l'affiche sur la vue de départ ; dans
    /// une build de développement, elle monte alors par-dessus le banc de saisie.
    /// </summary>
    public sealed class Amorce : MonoBehaviour
    {
        // Place de la République, zoom 16, inclinaison 30° : la vue de l'essai 3
        // (documents/refonte/essais/COMPTE-RENDU-TELEPHONE.md, phase A, « Rues à une position
        // fixe »), aux coordonnées de l'essai 1 (COMPTE-RENDU.md, point 1). Issue #156, décision 10 ;
        // la position du joueur la remplacera avec son issue.
        static readonly VueDeCarte VueDeDepart = new VueDeCarte(48.86745, 2.36350, zoom: 16f, inclinaison: 30f);

        Calques _calques;

        /// <summary>La carte retenue, ou <c>null</c> avant la fin du démarrage.</summary>
        public ICarte Carte { get; private set; }

        void Start()
        {
            _calques = new Calques();
            GetComponent<UIDocument>().rootVisualElement.Add(_calques);
            // Hors d'Android, dans l'éditeur, il n'y a ni Pont ni configuration. Sur Android, l'application
            // refuse de démarrer sans la sienne (cadrage §14.1) : ni écran ni carte.
            if (Application.platform == RuntimePlatform.Android)
                Demarrer(Configuration.Lire() ?? throw new InvalidOperationException("La build n'a pas écrit sa configuration : l'application ne démarre pas sans elle (cadrage §14.1)."));
            else
                OuvrirLaCarte();
        }

        void Demarrer(Configuration configuration)
        {
            var android = new RelaisAndroid(configuration);
            var relais = new RelaisAvecAdresse(android);
            var reprises = new Reprises(Task.Delay);
            var client = new ClientHttp(new TransportUnity(), reprises, android.NumeroDeBuild());
            var sequence = SequenceDeDemarrage.DuJeu(client, configuration.RacineApi, relais, reprises);
            var connexion = new PiloteDeConnexion(_calques, Textes.Fr, configuration, relais);
            var pilote = new PiloteDuDemarrage(_calques, Textes.Fr, sequence, reprises, client, connexion);
            pilote.Termine += OuvrirLaCarte;
            pilote.Derouler();
        }

        void OuvrirLaCarte()
        {
            Carte = Cartes.Choisir(Cartes.Fabrique);
            Carte.Afficher(VueDeDepart);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            // Le banc de saisie de #158, dans les seules builds de développement : ni en release, ni
            // en Play Mode, quel que soit le réglage de build de l'éditeur. Sous la pile de calques :
            // l'écran de mise à jour passe par-dessus.
            _calques.parent.Insert(0, new Banc.BancDeSaisie(_calques));
#endif
        }
    }
}
