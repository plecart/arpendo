using System;
using Arpendo.Domaine.Carte;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Territoire
{
    /// <summary>
    /// La lecture des rappels de la capture (<see cref="NomsDuPont.RappelsDeCapture"/>), tels
    /// qu'<c>AndroidJavaProxy</c> les livre au C#, en événements d'<see cref="ILocationProvider"/>.
    /// </summary>
    public static class LectureDesRappels
    {
        /// <summary>Lit un rappel. Ne lève sur aucun argument illisible.</summary>
        /// <param name="rappel">Le nom de la méthode appelée.</param>
        /// <param name="arguments">Ses arguments, dans l'ordre de sa signature.</param>
        /// <param name="lireLeLot">Lit la réponse JSON d'un lot, du dernier instant qu'il couvre : le lot, ou
        /// <c>null</c> si elle ne se lit pas. Le domaine n'a pas de lecteur JSON.</param>
        /// <returns>
        /// L'événement ; <c>null</c>, à ignorer, si <paramref name="rappel"/> n'en est pas un, si ses arguments
        /// n'ont pas sa signature, ou si l'un d'eux est hors de ses valeurs : une coordonnée ou une marge qui
        /// n'est pas un nombre fini, une tuile vide, un nom inconnu d'état, d'issue ou de raison, un état dont
        /// l'issue manque ou est de trop.
        /// </returns>
        public static EvenementDeLocalisation Lire(string rappel, object[] arguments, Func<long, string, LotApplique> lireLeLot)
        {
            if (rappel == null || !NomsDuPont.RappelsDeCapture.Parametres.TryGetValue(rappel, out var signature) || !NomsDuPont.Convient(signature, arguments))
                return null;
            return rappel switch
            {
                NomsDuPont.RappelsDeCapture.Position => Position(arguments),
                NomsDuPont.RappelsDeCapture.LotApplique => arguments[1] is string reponse ? lireLeLot((long)arguments[0], reponse) : null,
                NomsDuPont.RappelsDeCapture.LotAbandonne => new LotAbandonne((long)arguments[0]),
                NomsDuPont.RappelsDeCapture.EtatReseau => Etat((string)arguments[0], (string)arguments[1]),
                NomsDuPont.RappelsDeCapture.Perte => new PositionsPerdues(),
                NomsDuPont.RappelsDeCapture.CaptureArretee => Arret((string)arguments[0]),
                _ => null,
            };
        }

        static PositionRecue Position(object[] arguments)
        {
            var (latitude, longitude, margeM, tuile) = ((double)arguments[1], (double)arguments[2], (double)arguments[3], (string)arguments[4]);
            return double.IsFinite(latitude) && double.IsFinite(longitude) && double.IsFinite(margeM) && !string.IsNullOrEmpty(tuile)
                ? new PositionRecue((long)arguments[0], new PointDeCarte(latitude, longitude), margeM, tuile, (bool)arguments[5], (bool)arguments[6])
                : null;
        }

        static EtatDesEnvois Etat(string nom, string issue)
        {
            if (nom == NomsDuPont.EtatsDuReseau.Stable)
                return issue == null ? new EtatDesEnvois(EtatDuReseau.Stable, null) : null;
            if (!(NomsDuPont.IssueNommee(issue) is IssueDEchange cause))
                return null;
            return nom switch
            {
                NomsDuPont.EtatsDuReseau.Instable => new EtatDesEnvois(EtatDuReseau.Instable, cause),
                NomsDuPont.EtatsDuReseau.Coupe => new EtatDesEnvois(EtatDuReseau.Coupe, cause),
                _ => null,
            };
        }

        static LocalisationArretee Arret(string nom) => nom switch
        {
            NomsDuPont.RaisonsDArret.Fin => new LocalisationArretee(RaisonDArret.Fin),
            NomsDuPont.RaisonsDArret.Session => new LocalisationArretee(RaisonDArret.Session),
            NomsDuPont.RaisonsDArret.MiseAJour => new LocalisationArretee(RaisonDArret.MiseAJour),
            NomsDuPont.RaisonsDArret.Autorisation => new LocalisationArretee(RaisonDArret.Autorisation),
            _ => null,
        };
    }
}
