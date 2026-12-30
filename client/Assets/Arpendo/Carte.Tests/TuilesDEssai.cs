using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Carte;

namespace Arpendo.Carte.Tests
{
    /// <summary>Des tuiles de la place de la République, où la caméra d'essai regarde.</summary>
    static class TuilesDEssai
    {
        /// <summary>Au cœur de son paquet, voisines comprises.</summary>
        public const ulong Ici = 0x8a1fb4662b17fff;

        /// <summary>Le joueur de ces tests.</summary>
        public const int Moi = 7;

        /// <summary>Les tuiles possédées avant que je capture <see cref="Ici"/>, par cas.</summary>
        public static readonly Dictionary<string, EtatDeTuile[]> AvantLaCapture = new Dictionary<string, EtatDeTuile[]>
        {
            ["neutre"] = new EtatDeTuile[0],
            ["à prendre"] = new[] { EtatDeTuile.Possedee(GrilleH3.Voisines(Ici)[0], Moi) },
            ["à un autre"] = new[] { EtatDeTuile.Possedee(Ici, 3) },
            ["au cœur de mon territoire"] =
                GrilleH3.Voisines(Ici).Select(voisine => EtatDeTuile.Possedee(voisine, Moi)).Append(EtatDeTuile.Possedee(Ici, 3)).ToArray(),
        };

        /// <summary>Les noms de ces cas.</summary>
        public static IEnumerable<string> CasDeCapture => AvantLaCapture.Keys;
    }
}
