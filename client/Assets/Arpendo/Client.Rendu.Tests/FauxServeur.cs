using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un serveur TCP sur la boucle locale, d'une connexion par réponse donnée, l'une après l'autre : il lit la
    /// requête, le corps que dit <c>Content-Length</c> compris, puis écrit la réponse et ferme ; pour une réponse
    /// <c>null</c>, ou sans réponse, il garde la connexion ouverte jusqu'à sa fin. Ses attentes ne reviennent pas sur le fil d'Unity.
    /// </summary>
    public sealed class FauxServeur : IDisposable
    {
        readonly TcpListener ecoute = new TcpListener(IPAddress.Loopback, 0);
        readonly List<TcpClient> connexions = new List<TcpClient>();
        int recues;

        public FauxServeur(params string[] reponses)
        {
            ecoute.Start();
            Requete = Servir(reponses.Length == 0 ? null : reponses[0]);
            _ = ServirLaSuite(reponses);
        }

        public string Url => "http://127.0.0.1:" + ((IPEndPoint)ecoute.LocalEndpoint).Port + "/version";

        /// <summary>La première requête reçue, en-têtes et corps compris, une fois la réponse écrite.</summary>
        public Task<string> Requete { get; }

        /// <summary>Le nombre de requêtes reçues.</summary>
        public int Recues => Volatile.Read(ref recues);

        async Task ServirLaSuite(string[] reponses)
        {
            await Requete.ConfigureAwait(false);
            for (var rang = 1; rang < reponses.Length; rang++)
                await Servir(reponses[rang]).ConfigureAwait(false);
        }

        // null si le serveur est fermé avant la fin de la requête : une tentative qui ne l'a
        // jamais jointe, ou qui l'a quitté en route.
        async Task<string> Servir(string reponse)
        {
            try
            {
                return await Repondre(reponse).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is ObjectDisposedException || exception is SocketException || exception is IOException)
            {
                return null;
            }
        }

        async Task<string> Repondre(string reponse)
        {
            var connexion = await ecoute.AcceptTcpClientAsync().ConfigureAwait(false);
            lock (connexions)
                connexions.Add(connexion);
            var flux = connexion.GetStream();
            var requete = new StringBuilder();
            var tampon = new byte[1024];
            int lus;
            while (!Complete(requete.ToString()) && (lus = await flux.ReadAsync(tampon, 0, tampon.Length).ConfigureAwait(false)) > 0)
                requete.Append(Encoding.ASCII.GetString(tampon, 0, lus));
            Interlocked.Increment(ref recues);
            if (reponse != null)
            {
                var octets = Encoding.UTF8.GetBytes(reponse);
                await flux.WriteAsync(octets, 0, octets.Length).ConfigureAwait(false);
                connexion.Close();
            }
            return requete.ToString();
        }

        static bool Complete(string requete)
        {
            var finDesEnTetes = requete.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (finDesEnTetes < 0)
                return false;
            var longueur = Regex.Match(requete, @"^Content-Length: *(\d+)", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return !longueur.Success || requete.Length - (finDesEnTetes + 4) >= int.Parse(longueur.Groups[1].Value);
        }

        public void Dispose()
        {
            ecoute.Stop();
            lock (connexions)
                connexions.ForEach(connexion => connexion.Close());
        }
    }
}
