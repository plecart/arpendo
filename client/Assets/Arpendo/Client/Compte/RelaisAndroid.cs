using System.Threading.Tasks;
using Arpendo.Client.Demarrage;
using Arpendo.Domaine.Compte;

namespace Arpendo.Client.Compte
{
    /// <summary>
    /// Le relais de la session sur le téléphone (ADR backend-11, « Décision », point 3), par la
    /// <see cref="FacadeDuPont"/>.
    /// </summary>
    /// <remarks>Mince, et sur Android seulement : la lecture des rappels est au domaine
    /// (<see cref="ReponseDuRelais.DuRappel"/>), et le reste se vérifie sur le téléphone.</remarks>
    public sealed class RelaisAndroid : IRelaisDeSession
    {
        readonly FacadeDuPont pont;
        readonly Configuration configuration;

        /// <summary>Un relais.</summary>
        /// <param name="pont">La façade du processus.</param>
        /// <param name="configuration">La racine de l'api et le client Web que la connexion passe à
        /// <c>Pont</c>.</param>
        public RelaisAndroid(FacadeDuPont pont, Configuration configuration)
        {
            this.pont = pont;
            this.configuration = configuration;
        }

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SeConnecter() =>
            pont.Demander(NomsDuPont.Methodes.SeConnecter, configuration.ClientWeb, configuration.RacineApi);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> JetonAcces(bool forcer) => pont.Demander(NomsDuPont.Methodes.JetonAcces, forcer);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SeDeconnecter() => pont.Demander(NomsDuPont.Methodes.SeDeconnecter);

        /// <inheritdoc/>
        public Task<ReponseDuRelais> SupprimerCompte() => pont.Demander(NomsDuPont.Methodes.SupprimerCompte);
    }
}
