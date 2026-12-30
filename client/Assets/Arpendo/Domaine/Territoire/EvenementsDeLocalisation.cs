using System;
using System.Collections.Generic;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Territoire
{
    /// <summary>
    /// Ce que dit <see cref="ILocationProvider"/>, une classe par événement, que l'on distingue par leur type.
    /// </summary>
    /// <remarks>
    /// Le texte de ces classes est leur seul nom, celui d'<see cref="object.ToString"/> : une position ou une
    /// tuile écrite au journal dirait où est le joueur.
    /// </remarks>
    public abstract class EvenementDeLocalisation
    {
        private protected EvenementDeLocalisation()
        {
        }
    }

    /// <summary>Une position du joueur, application au premier plan ou non.</summary>
    public sealed class PositionRecue : EvenementDeLocalisation
    {
        /// <summary>Une position.</summary>
        /// <param name="instantMs">Son instant.</param>
        /// <param name="point">Ses coordonnées.</param>
        /// <param name="margeM">Sa marge d'erreur, en mètres.</param>
        /// <param name="tuile">Sa tuile.</param>
        /// <param name="immobile">Vrai si le joueur n'a pas bougé.</param>
        /// <param name="simulee">Vrai si le téléphone la dit simulée.</param>
        public PositionRecue(long instantMs, PointDeCarte point, double margeM, string tuile, bool immobile, bool simulee)
        {
            InstantMs = instantMs;
            Point = point;
            MargeM = margeM;
            Tuile = tuile;
            Immobile = immobile;
            Simulee = simulee;
        }

        /// <summary>Son instant, en millisecondes d'une horloge qui n'est pas l'heure : il ne sert qu'à
        /// rapprocher la position du lot qui la couvre.</summary>
        public long InstantMs { get; }

        /// <summary>Ses coordonnées, filtrées, celles que reçoit le serveur.</summary>
        public PointDeCarte Point { get; }

        /// <summary>Sa marge d'erreur, en mètres, celle du téléphone.</summary>
        public double MargeM { get; }

        /// <summary>Sa tuile, l'index H3 en hexadécimal, comme l'api l'écrit. Le serveur calcule la même.</summary>
        public string Tuile { get; }

        /// <summary>
        /// Vrai si le joueur n'a pas bougé : la position ne prend pas de tuile (cadrage §9.1), et ne va pas au
        /// serveur, sauf pour savoir si un réseau coupé est revenu.
        /// </summary>
        public bool Immobile { get; }

        /// <summary>Vrai si le téléphone dit la position simulée (cadrage §12.5).</summary>
        public bool Simulee { get; }
    }

    /// <summary>Une tuile prise par le joueur, dite par le serveur.</summary>
    public sealed class Capture
    {
        /// <summary>Une capture.</summary>
        /// <param name="tuile">La tuile prise.</param>
        /// <param name="heure">L'heure de la prise.</param>
        public Capture(string tuile, DateTimeOffset heure)
        {
            Tuile = tuile;
            Heure = heure;
        }

        /// <summary>La tuile prise, écrite comme <see cref="PositionRecue.Tuile"/>.</summary>
        public string Tuile { get; }

        /// <summary>L'heure de la prise, celle du serveur.</summary>
        public DateTimeOffset Heure { get; }
    }

    /// <summary>
    /// Le serveur a appliqué un lot de positions. Rien d'antérieur à <see cref="JusquaMs"/> n'attend plus : une
    /// tuile traversée d'ici là qui n'est dans les <see cref="Captures"/> d'aucun lot n'a pas été prise.
    /// </summary>
    public sealed class LotApplique : EvenementDeLocalisation
    {
        /// <summary>Un lot appliqué.</summary>
        /// <param name="jusquaMs">Le dernier instant couvert.</param>
        /// <param name="captures">Les tuiles prises.</param>
        /// <param name="tropRapide">Vrai si le joueur allait trop vite.</param>
        /// <param name="tuiles">Le nombre de tuiles du joueur.</param>
        /// <param name="score">Son score.</param>
        public LotApplique(long jusquaMs, IReadOnlyList<Capture> captures, bool tropRapide, int tuiles, int score)
        {
            JusquaMs = jusquaMs;
            Captures = captures;
            TropRapide = tropRapide;
            Tuiles = tuiles;
            Score = score;
        }

        /// <summary>Le dernier instant couvert, compris (<see cref="PositionRecue.InstantMs"/>).</summary>
        public long JusquaMs { get; }

        /// <summary>Les tuiles prises par ce lot, dans l'ordre ; vide s'il n'en a pris aucune.</summary>
        public IReadOnlyList<Capture> Captures { get; }

        /// <summary>Vrai si le joueur allait trop vite pour prendre une tuile (cadrage §4.3).</summary>
        public bool TropRapide { get; }

        /// <summary>Le nombre de tuiles du joueur après le lot.</summary>
        public int Tuiles { get; }

        /// <summary>Le score du joueur après le lot.</summary>
        public int Score { get; }
    }

    /// <summary>Le serveur a refusé un lot de positions : aucune de celles qu'il couvre n'a compté.</summary>
    public sealed class LotAbandonne : EvenementDeLocalisation
    {
        /// <summary>Un lot abandonné.</summary>
        /// <param name="jusquaMs">Le dernier instant couvert.</param>
        public LotAbandonne(long jusquaMs)
        {
            JusquaMs = jusquaMs;
        }

        /// <summary>Le dernier instant couvert, compris (<see cref="PositionRecue.InstantMs"/>).</summary>
        public long JusquaMs { get; }
    }

    /// <summary>L'état du réseau, vu des envois de positions (cadrage §10.1).</summary>
    public enum EtatDuReseau
    {
        /// <summary>Aucun échec constaté.</summary>
        Stable,

        /// <summary>Un échec constaté : les positions attendent, et comptent encore.</summary>
        Instable,

        /// <summary>Coupé depuis 5 min : les positions ne comptent plus, jusqu'au retour du réseau.</summary>
        Coupe,
    }

    /// <summary>L'état du réseau, au démarrage puis à chaque changement ; il peut se répéter.</summary>
    public sealed class EtatDesEnvois : EvenementDeLocalisation
    {
        /// <summary>Un état.</summary>
        /// <param name="etat">L'état du réseau.</param>
        /// <param name="cause">Ce qui l'explique, <c>null</c> s'il est stable.</param>
        public EtatDesEnvois(EtatDuReseau etat, IssueDEchange? cause)
        {
            Etat = etat;
            Cause = cause;
        }

        /// <summary>L'état du réseau.</summary>
        public EtatDuReseau Etat { get; }

        /// <summary>L'issue du dernier échec, qui sépare l'absence de réseau d'une panne du serveur (cadrage
        /// §10.3) ; <c>null</c> si le réseau est stable, et seulement alors.</summary>
        public IssueDEchange? Cause { get; }
    }

    /// <summary>Des positions sont perdues, à dire au joueur (cadrage §10.3) : l'événement revient jusqu'à
    /// <see cref="ILocationProvider.AccuserLaPerte"/>, d'un lancement à l'autre compris.</summary>
    public sealed class PositionsPerdues : EvenementDeLocalisation
    {
    }

    /// <summary>Pourquoi la localisation s'arrête d'elle-même.</summary>
    public enum RaisonDArret
    {
        /// <summary>La partie est finie.</summary>
        Fin,

        /// <summary>Plus de session : perdue, ou fermée par le joueur.</summary>
        Session,

        /// <summary>Le serveur refuse cette version : la partie, elle, continue.</summary>
        MiseAJour,

        /// <summary>L'autorisation de localisation manque : la partie, elle, continue.</summary>
        Autorisation,
    }

    /// <summary>La localisation s'est arrêtée d'elle-même.</summary>
    public sealed class LocalisationArretee : EvenementDeLocalisation
    {
        /// <summary>Un arrêt.</summary>
        /// <param name="raison">Sa raison.</param>
        public LocalisationArretee(RaisonDArret raison)
        {
            Raison = raison;
        }

        /// <summary>La raison de l'arrêt.</summary>
        public RaisonDArret Raison { get; }
    }
}
