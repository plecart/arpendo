using System;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Territoire;
using UnityEngine;

namespace Arpendo.Client.Territoire
{
    /// <summary>
    /// La localisation sur le téléphone (ADR client-06, « Décision », point 1) : le service de <c>:capture</c>, par
    /// la <see cref="FacadeDuPont"/>.
    /// </summary>
    /// <remarks>Mince, et sur Android seulement : la lecture des rappels est au domaine
    /// (<see cref="LectureDesRappels"/>), et le reste se vérifie sur le téléphone.</remarks>
    public sealed class LocationProviderAndroid : ILocationProvider
    {
        const string Contexte = "localisation";

        readonly FacadeDuPont pont;

        /// <summary>Une localisation, déjà abonnée à <c>:capture</c> : ce qui se passe sans abonné est
        /// perdu.</summary>
        /// <param name="pont">La façade du processus.</param>
        public LocationProviderAndroid(FacadeDuPont pont)
        {
            this.pont = pont;
            pont.AbonnerCapture(Recevoir);
        }

        /// <inheritdoc/>
        public event Action<EvenementDeLocalisation> Recu;

        /// <inheritdoc/>
        public void Demarrer(string partieId, DateTimeOffset fin) =>
            Demander(NomsDuPont.Methodes.DemarrerCapture, partieId, fin.ToUnixTimeMilliseconds());

        /// <inheritdoc/>
        public void Arreter() => Demander(NomsDuPont.Methodes.ArreterCapture);

        /// <inheritdoc/>
        public void Reessayer() => Demander(NomsDuPont.Methodes.ReessayerCapture);

        /// <inheritdoc/>
        public void AccuserLaPerte() => Demander(NomsDuPont.Methodes.AccuserPerte);

        void Recevoir(string rappel, object[] arguments)
        {
            var evenement = LectureDesRappels.Lire(rappel, arguments, LectureDuLot.Lire);
            if (evenement == null)
                Debug.LogWarning($"{Contexte} : {rappel} illisible, ignoré");
            else
                Recu?.Invoke(evenement);
        }

        void Demander(string methode, params object[] arguments) => Journal.Suivre(Contexte, Suivre(methode, arguments));

        async Task Suivre(string methode, object[] arguments)
        {
            var reponse = await pont.Demander(methode, arguments);
            if (!(reponse is Fait))
                Debug.LogWarning($"{Contexte} : {methode}, {reponse}");
        }
    }
}
