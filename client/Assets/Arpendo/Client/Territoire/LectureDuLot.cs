using System;
using System.Linq;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Territoire;

namespace Arpendo.Client.Territoire
{
    /// <summary>La lecture de la réponse d'un lot de positions, <c>POST /v1/positions</c>
    /// (<c>api/README.md</c>, « Territoire »).</summary>
    public static class LectureDuLot
    {
        /// <summary>Lit une réponse. Ne lève sur aucun texte illisible.</summary>
        /// <param name="jusquaMs">Le dernier instant que couvre le lot.</param>
        /// <param name="reponse">Le corps JSON de la réponse.</param>
        /// <returns>Le lot appliqué ; <c>null</c> si le corps n'est pas un objet JSON, ou si un champ manque ou
        /// sort de ses valeurs.</returns>
        public static LotApplique Lire(long jusquaMs, string reponse)
        {
            var corps = ClientAuthentifie.LireLeCorps<Corps>(reponse);
            var captures = corps?.captures?.Select(capture => capture.Lire()).ToArray();
            return captures != null && !captures.Contains(null) && bool.TryParse(corps.trop_rapide, out var tropRapide) && corps.tuiles >= 0 && corps.score >= 0
                ? new LotApplique(jusquaMs, captures, tropRapide, corps.tuiles, corps.score)
                : null;
        }

        [Serializable]
        sealed class Corps
        {
            public CorpsDeCapture[] captures;

            // Un booléen JSON, lu en texte : une clé absente laisse null, là où un bool rendrait faux.
            public string trop_rapide;

            // Zéro est une réponse : une clé absente laisse -1.
            public int tuiles = -1;
            public int score = -1;
        }

        [Serializable]
        sealed class CorpsDeCapture
        {
            public string cell;
            public string captured_at;

            // La capture, ou null si un champ manque ou sort de ses valeurs.
            public Capture Lire() =>
                !string.IsNullOrEmpty(cell) && ClientAuthentifie.LireLaDate(captured_at) is { } heure ? new Capture(cell, heure) : null;
        }
    }
}
