using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;

namespace Arpendo.Domaine.Tests.Carte
{
    /// <summary>Des tuiles autour de lieux publics, pour comparer nos calculs à la grille H3.</summary>
    static class LieuxDeTuiles
    {
        /// <summary>Paris, l'équateur au méridien d'origine, une tuile à cheval sur l'antiméridien, Sydney, un
        /// pentagone.</summary>
        public static readonly ulong[] Tous =
        {
            Index("8a1fb4662b17fff"), Index("8a754e64992ffff"), Index("8a9b5dc5596ffff"), Index("8abe0e35c097fff"), Index("8a0800000007fff"),
        };

        /// <summary>L'index que H3 écrit ainsi, en hexadécimal.</summary>
        public static ulong Index(string hexadecimal) => Convert.ToUInt64(hexadecimal, 16);

        /// <summary>Les tuiles à <paramref name="rayon"/> pas au plus d'une tuile, elle comprise.</summary>
        public static HashSet<ulong> Disque(ulong centre, int rayon)
        {
            var disque = new HashSet<ulong> { centre };
            for (var anneau = 0; anneau < rayon; anneau++)
                disque.UnionWith(disque.SelectMany(GrilleH3.Voisines).ToList());
            return disque;
        }
    }
}
