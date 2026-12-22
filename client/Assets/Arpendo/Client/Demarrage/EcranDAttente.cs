using System;
using System.Collections.Generic;
using Arpendo.Client.Interface;

namespace Arpendo.Client.Demarrage
{
    /// <summary>
    /// L'écran d'attente du démarrage (spec UX §2.1), dans le calque <see cref="Calque.Ecran"/> : le bloc
    /// de marque et rien d'autre, sans indicateur de progression ; et, si le serveur ne répond pas, le
    /// message et « Réessayer ».
    /// </summary>
    public sealed class EcranDAttente : EcranDeMarque
    {
        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public EcranDAttente(IReadOnlyDictionary<string, string> textes)
            : this(textes, Bouton.DAction(textes["attenteActionReessayer"]))
        {
        }

        EcranDAttente(IReadOnlyDictionary<string, string> textes, Bouton reessayer)
            : base(textes, reessayer, new Texte(Texte.Corps, textes["attenteServeurInjoignable"]))
        {
            reessayer.clicked += () => ReessayerDemande?.Invoke();
            AfficherLEchec(false);
        }

        /// <summary>Le joueur a touché « Réessayer ». L'écran ne change pas de lui-même.</summary>
        public event Action ReessayerDemande;

        /// <summary>Montre l'échec, ou revient à l'attente ; le bloc de marque ne bouge pas.</summary>
        public void AfficherLEchec(bool echec) => MontrerLeDessous(echec);
    }
}
