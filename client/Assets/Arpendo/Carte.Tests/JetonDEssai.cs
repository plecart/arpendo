using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Carte;

namespace Arpendo.Carte.Tests
{
    /// <summary>Un jeton factice et l'accès aux tuiles qu'il donne, à une heure que règle le test.</summary>
    sealed class JetonDEssai
    {
        static readonly TimeSpan Duree = TimeSpan.FromHours(1);

        readonly JetonDeCarte _jeton;
        DateTimeOffset _maintenant = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        string _suivant;

        /// <param name="jeton">Le jeton courant ; <c>null</c> pour aucun.</param>
        public JetonDEssai(string jeton = null)
        {
            _jeton = new JetonDeCarte(() => Task.FromResult(new ReponseDeJeton(_suivant, _maintenant + Duree)));
            Acces = new AccesAuxTuiles(_jeton, () => _maintenant);
            if (jeton != null)
                Donner(jeton);
        }

        public AccesAuxTuiles Acces { get; }

        /// <summary>Remplace le jeton courant.</summary>
        public void Donner(string jeton)
        {
            Expirer();
            _suivant = jeton;
            Avancer(TimeSpan.Zero);
        }

        /// <summary>Plus de jeton, sans refus de Mapbox.</summary>
        public void Expirer() => _maintenant += Duree;

        /// <summary>Le temps passe : un jeton refusé se redemande, et le serveur rend le même.</summary>
        public void Avancer(TimeSpan duree)
        {
            _jeton.Tic(_maintenant);
            _maintenant += duree;
            _jeton.Tic(_maintenant);
        }
    }
}
