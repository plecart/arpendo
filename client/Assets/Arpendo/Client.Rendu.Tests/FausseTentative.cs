using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Arpendo.Domaine.Reseau;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Une tentative HTTP dont chaque appel rend aussitôt la réponse que le test lui donne, la même pour toutes
    /// les routes ou celle de sa route, et note la requête reçue. Par défaut, un 200 au corps <c>{}</c>, et une
    /// avance du téléphone inconnue.
    /// </summary>
    public sealed class FausseTentative : ITentativeHttp
    {
        /// <summary>Le statut d'une réponse perdue : la requête est partie, le délai est dépassé.</summary>
        public const int Perdue = -1;

        /// <summary>Le statut HTTP, 0 pour aucun réseau, ou <see cref="Perdue"/>.</summary>
        public int Statut { get; set; } = 200;

        public string Corps { get; set; } = "{}";

        /// <summary>Le statut et le corps d'une route, <c>GET /v1/partie</c>, à la place de <see cref="Statut"/> et de
        /// <see cref="Corps"/>.</summary>
        public Dictionary<string, (int Statut, string Corps)> Routes { get; } = new Dictionary<string, (int, string)>();

        /// <summary>Le statut et le corps de la prochaine requête, elle seule, qui les attend ; <c>null</c>, elle ne
        /// répond pas autrement que les autres.</summary>
        public TaskCompletionSource<(int Statut, string Corps)> EnRoute { get; set; }

        public TimeSpan? AvanceDuTelephone { get; set; }

        public List<(string Url, IReadOnlyDictionary<string, string> Entetes)> Requetes { get; } =
            new List<(string, IReadOnlyDictionary<string, string>)>();

        /// <summary>Chaque envoi reçu, sa méthode puis son corps en texte : <c>PUT {"pseudo":"Alex"}</c>.</summary>
        public List<string> Envoyes { get; } = new List<string>();

        public Task<EchangeHttp> Obtenir(string url, IReadOnlyDictionary<string, string> entetes, int delaiSecondes) => Repondre("GET", url, entetes);

        public Task<EchangeHttp> Envoyer(string methode, string url, IReadOnlyDictionary<string, string> entetes, byte[] corps, int delaiSecondes)
        {
            Envoyes.Add(methode + " " + Encoding.UTF8.GetString(corps));
            return Repondre(methode, url, entetes);
        }

        async Task<EchangeHttp> Repondre(string methode, string url, IReadOnlyDictionary<string, string> entetes)
        {
            Requetes.Add((url, entetes));
            var (statut, texte) = Routes.TryGetValue(methode + " " + new Uri(url).AbsolutePath, out var route) ? route : (Statut, Corps);
            if (EnRoute is { } attendue)
            {
                EnRoute = null;
                (statut, texte) = await attendue.Task;
            }
            var corps = Encoding.UTF8.GetBytes(texte);
            return statut <= 0
                ? new EchangeHttp(ClassificationDesEchanges.ClasserLaPanne(delaiDepasse: statut == Perdue, reseauPresent: statut == Perdue), null)
                : new EchangeHttp(ClassificationDesEchanges.ClasserLaReponse(statut, null, corps), corps, AvanceDuTelephone);
        }
    }
}
