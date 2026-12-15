using UnityEngine;

namespace Arpendo.Client.Flux
{
    /// <summary>
    /// Le cycle de vie d'un <see cref="FluxSse"/> (ADR client-02, décision 4.2) : l'horloge à
    /// chaque image, et le seuil « Arrière-plan » de l'ADR client-05 — le flux fermé à la pause,
    /// rouvert à la reprise.
    /// </summary>
    public sealed class PiloteDuFlux : MonoBehaviour
    {
        FluxSse flux;

        /// <summary>Confie le flux à piloter, juste après l'ajout du composant.</summary>
        /// <param name="flux">Le flux, ouvert ou non.</param>
        public void Piloter(FluxSse flux) => this.flux = flux;

        void Update() => flux?.Tic(Time.realtimeSinceStartupAsDouble);

        void OnApplicationPause(bool enPause)
        {
            if (enPause)
                flux?.Fermer();
            else
                flux?.Ouvrir();
        }
    }
}
