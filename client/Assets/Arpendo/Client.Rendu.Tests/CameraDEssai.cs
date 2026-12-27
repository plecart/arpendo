using System;
using Arpendo.Domaine.Carte;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>La caméra des tests d'une carte, à l'inclinaison du jeu, et deux points à suivre.</summary>
    public static class CameraDEssai
    {
        /// <summary>Le point suivi au départ.</summary>
        public static readonly PointDeCarte Republique = new PointDeCarte(48.86745, 2.36350);

        /// <summary>Un point suivi un peu plus loin.</summary>
        public static readonly PointDeCarte Bastille = new PointDeCarte(48.85319, 2.36920);

        /// <summary>Une caméra neuve, sur <see cref="Republique"/>.</summary>
        /// <param name="zoom">Le zoom de départ, celui du jeu par défaut.</param>
        /// <param name="dureeDuRetourMs">La durée de ses retours ; <c>null</c> : d'un saut.</param>
        public static CameraDeCarte Creer(double zoom = 16, Func<int> dureeDuRetourMs = null) =>
            new CameraDeCarte(Republique, zoom, 60, dureeDuRetourMs ?? (() => 0));
    }
}
