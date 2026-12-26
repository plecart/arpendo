using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Tests.Reseau
{
    /// <summary>
    /// Une tentative HTTP dont chaque appel rend aussitôt la réponse que le test lui donne, et note la
    /// requête reçue. Par défaut, un 200 au corps <c>{}</c>, et une avance du téléphone inconnue.
    /// </summary>
    sealed class FausseTentative : ITentativeHttp
    {
        /// <summary>Le statut HTTP, ou 0 : aucun réseau.</summary>
        public int Statut { get; set; } = 200;

        public string Corps { get; set; } = "{}";

        public TimeSpan? AvanceDuTelephone { get; set; }

        public List<(string Url, IReadOnlyDictionary<string, string> Entetes)> Requetes { get; } =
            new List<(string, IReadOnlyDictionary<string, string>)>();

        /// <summary>Chaque envoi reçu, sa méthode puis son corps en texte : <c>PUT {"pseudo":"Alex"}</c>.</summary>
        public List<string> Envoyes { get; } = new List<string>();

        public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes) => Repondre(url, entetes);

        public Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes)
        {
            Envoyes.Add(methode + " " + Encoding.UTF8.GetString(corps));
            return Repondre(url, entetes);
        }

        Task<EchangeHttp> Repondre(string url, IReadOnlyDictionary<string, string> entetes)
        {
            Requetes.Add((url, entetes));
            var corps = Encoding.UTF8.GetBytes(Corps);
            return Task.FromResult(Statut == 0
                ? new EchangeHttp(ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: false, reseauPresent: false), null)
                : new EchangeHttp(ClassificationDesEchanges.ClasserLaReponse(Statut, null, corps), corps, AvanceDuTelephone));
        }
    }
}
