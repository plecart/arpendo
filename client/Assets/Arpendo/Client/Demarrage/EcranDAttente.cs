using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;
using UnityEngine.UIElements;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// L'écran d'attente du démarrage (spec UX §2.1), dans le calque <see cref="Calque.Ecran"/> : la page de la
    /// Connexion sans son bouton ni ses liens, sans indicateur de progression ; et, si le serveur ne répond pas,
    /// le message et « Réessayer ».
    /// </summary>
    public sealed class EcranDAttente : EcranDeMarque
    {
        readonly string _echec;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public EcranDAttente(IReadOnlyDictionary<string, string> textes) : base(textes, Bouton.DAction(textes["attenteActionReessayer"]))
        {
            _echec = textes["attenteServeurInjoignable"];
            ActionDeLaPage.clicked += () => ReessayerDemande?.Invoke();
            AfficherLEchec(false);
        }

        /// <summary>Le joueur a touché « Réessayer ». L'écran ne change pas de lui-même.</summary>
        public event Action ReessayerDemande;

        /// <summary>Montre l'échec, ou revient à l'attente.</summary>
        public void AfficherLEchec(bool echec)
        {
            AfficherLeMessage(echec ? _echec : null);
            ActionDeLaPage.style.display = echec ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
