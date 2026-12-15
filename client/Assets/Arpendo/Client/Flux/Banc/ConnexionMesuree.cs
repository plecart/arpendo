using System;
using System.Diagnostics;

namespace Arpendo.Client.Flux.Banc
{
    /// <summary>
    /// Le décorateur de mesure d'une <see cref="IConnexionSse"/> : il signale au banc chaque
    /// ouverture et le premier octet de chacune, date le dernier octet reçu, et chronomètre le rappel
    /// <c>recu</c> en aval — parseur et distribution des événements —, que le banc répartit sur les
    /// événements reçus pendant l'appel : le coût par événement du seuil « Coût » de l'ADR client-05.
    /// </summary>
    sealed class ConnexionMesuree : IConnexionSse
    {
        readonly IConnexionSse connexion;
        readonly BancDuFlux banc;
        readonly Stopwatch chrono = new Stopwatch();

        public ConnexionMesuree(IConnexionSse connexion, BancDuFlux banc)
        {
            this.connexion = connexion;
            this.banc = banc;
        }

        /// <summary>Le dernier octet reçu, ou l'ouverture s'il n'y en a pas, en ms.</summary>
        public double DernierOctetMs { get; private set; }

        public void Ouvrir(string url, string jeton, string dernierId, Action<byte[], int> recu, Action<long> fermee)
        {
            var connectee = false;
            DernierOctetMs = BancDuFlux.MaintenantMs;
            banc.Ecrire("ouverture");
            connexion.Ouvrir(url, jeton, dernierId, (octets, longueur) =>
            {
                DernierOctetMs = BancDuFlux.MaintenantMs;
                if (!connectee)
                {
                    connectee = true;
                    banc.Connecter();
                }

                chrono.Restart();
                recu(octets, longueur);
                chrono.Stop();
                banc.Repartir(chrono.Elapsed.TotalMilliseconds);
            }, fermee);
        }

        public void Fermer() => connexion.Fermer();
    }
}
