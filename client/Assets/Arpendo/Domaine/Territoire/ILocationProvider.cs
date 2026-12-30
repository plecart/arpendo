using System;

namespace Arpendo.Domaine.Territoire
{
    /// <summary>
    /// La localisation du joueur, la seule que connaît le code métier (cadrage §13.2, « Parade
    /// structurelle : l'interface <c>LocationProvider</c> ») : elle suit le joueur le temps d'une partie,
    /// application fermée comprise, envoie ses positions au serveur et dit ce qui se passe.
    /// </summary>
    /// <remarks>
    /// Une demande rend la main aussitôt et ne lève pas : son échec va au journal. Aucune n'a besoin de
    /// savoir où en est la précédente.
    /// </remarks>
    public interface ILocationProvider
    {
        /// <summary>
        /// Ce qui se passe, une classe par événement (<see cref="EvenementDeLocalisation"/>), dans l'ordre et sur
        /// le fil du jeu. S'abonner avant <see cref="Demarrer"/> : rien n'est gardé pour un abonné tardif.
        /// </summary>
        /// <remarks>
        /// <para>Au retour au premier plan, tout ce qui s'est passé pendant l'absence arrive d'un coup,
        /// plusieurs positions de suite comprises : seule la dernière dit où est le joueur.</para>
        /// <para><see cref="EtatDesEnvois"/> et <see cref="PositionsPerdues"/> peuvent se répéter à
        /// l'identique : les recevoir deux fois ne dit rien de nouveau.</para>
        /// </remarks>
        event Action<EvenementDeLocalisation> Recu;

        /// <summary>
        /// Suit le joueur dans une partie. Déjà fait pour cette partie, seule sa fin change ; une autre partie en
        /// cours laisse la place. Sans autorisation de localisation, ou la partie déjà finie, la localisation
        /// s'arrête aussitôt et le dit (<see cref="LocalisationArretee"/>).
        /// </summary>
        /// <param name="partieId">L'identifiant de la partie.</param>
        /// <param name="fin">Sa fin, à l'heure du serveur : la localisation s'y arrête d'elle-même.</param>
        void Demarrer(string partieId, DateTimeOffset fin);

        /// <summary>Cesse de suivre le joueur et oublie la partie, même si rien n'est en cours. Sans
        /// <see cref="LocalisationArretee"/>.</summary>
        void Arreter();

        /// <summary>« Réessayer » : envoie aussitôt les positions en attente, sauf si le serveur a demandé un
        /// délai. L'issue revient par <see cref="EtatDesEnvois"/>.</summary>
        void Reessayer();

        /// <summary>Le joueur a vu le message de <see cref="PositionsPerdues"/> : il ne revient plus pour ces
        /// positions-là.</summary>
        void AccuserLaPerte();
    }
}
