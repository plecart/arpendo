using System;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Compte;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Domaine.Tests.Compte
{
    /// <summary>Les issues authentifiées des tests, par le même chemin que le client.</summary>
    static class Issues
    {
        /// <summary>Celle d'une réponse du relais sans jeton d'accès.</summary>
        public static IssueAuthentifiee De(ReponseDuRelais sansJeton) => Echanger(sansJeton, null);

        /// <summary>
        /// Celle d'un échange classé ; pour <see cref="IssueDEchange.NonAuthentifie"/>, rendu deux fois,
        /// la session perdue. Une issue ajoutée à l'énumération lève ici.
        /// </summary>
        public static IssueAuthentifiee De(IssueDEchange issue)
        {
            var echange = issue switch
            {
                IssueDEchange.Succes => Reponse(200, "{}"),
                IssueDEchange.ReponseInvalide => Reponse(200, "illisible"),
                IssueDEchange.NonAuthentifie => Reponse(401, "{}"),
                IssueDEchange.Interdit => Reponse(403, "{}"),
                IssueDEchange.CompteBanni => Reponse(403, Corps("compte_banni")),
                IssueDEchange.MiseAJourRequise => Reponse(426, "{}"),
                IssueDEchange.TropDeRequetes => Reponse(429, "{}"),
                IssueDEchange.ErreurServeur => Reponse(500, "{}"),
                IssueDEchange.AutreStatut => Reponse(404, "{}"),
                IssueDEchange.DelaiDepasse => ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: true, reseauPresent: true),
                IssueDEchange.PasDeReseau => ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false),
                IssueDEchange.ServeurInjoignable => ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: true),
                _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Cette issue n'a pas d'échange ici."),
            };
            return Echanger(new Jeton("jeton", 1), echange);
        }

        /// <summary>Celle d'un refus du serveur, de statut et de code donnés.</summary>
        public static IssueAuthentifiee Refus(int statut, string code) => Echanger(new Jeton("jeton", 1), Reponse(statut, Corps(code)));

        static string Corps(string code) => @"{""detail"":{""code"":""" + code + @"""}}";

        static EchangeClasse Reponse(int statut, string corps) => ClassificationDesEchanges.ClasserLaReponse(statut, null, Encoding.UTF8.GetBytes(corps));

        // Le relais répond de même à la demande du jeton et à celle du jeton forcé.
        static IssueAuthentifiee Echanger(ReponseDuRelais relais, EchangeClasse echange) =>
            EchangeAuthentifie.Echanger(new FauxRelais(relais, relais), _ => Task.FromResult(echange)).Result;
    }
}
