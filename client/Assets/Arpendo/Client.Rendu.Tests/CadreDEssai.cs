using System;
using System.Collections.Generic;
using Arpendo.Client.Carte;
using Arpendo.Client.Interface;
using Arpendo.Client.Partie;
using Arpendo.Domaine.Partie;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>L'écran Jeu des tests : son cadre posé, celui d'une partie qui finit dans 2 jours et 4 heures.</summary>
    static class CadreDEssai
    {
        /// <summary>Une partie, à la couleur et au terme voulus.</summary>
        public static PartieActive Partie(DateTimeOffset fin, int colorId = 7) => new PartieActive("partie-1", "K7MP2Q", fin, 300, colorId, "plein");

        /// <summary>Pose les deux cadres, sans carte, et rend de quoi l'ouvrir.</summary>
        public static HabillageDeLaCarte Poser(Calques calques, IReadOnlyDictionary<string, string> textes)
        {
            var (haut, bas) = (new CadreDuHaut(textes), new CadreDuBas());
            haut.Afficher(Partie(DateTimeOffset.UtcNow.AddHours(52.5)));
            calques[Calque.Cadre].Add(haut);
            calques[Calque.Cadre].Add(bas);
            return new HabillageDeLaCarte(calques, textes, haut, bas);
        }
    }
}
